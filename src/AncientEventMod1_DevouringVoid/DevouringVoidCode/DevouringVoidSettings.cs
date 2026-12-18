using System;
using System.IO;
using Godot;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Utils.Persistence;

namespace DevouringVoidMod;

/// <summary>
/// 正式版功能开关。值通过 RitsuLib 的模组设置页修改，并持久化到
/// user://DevouringVoid/settings.txt（当前实现写用户数据目录，不按存档档案区分）。
/// </summary>
public static class DevouringVoidSettings
{
    private static bool? _forceAct3Ancient;
    private static bool? _forceSecondUnknownEvent;
    private static bool _hostSyncedForce;
    private static bool _hostSyncedForceSecondUnknown;
    private static bool _hostSyncFailed;

    private static string SettingsPath
    {
        get
        {
            string dir = Path.Combine(OS.GetUserDataDir(), "DevouringVoid");
            return Path.Combine(dir, "settings.txt");
        }
    }

    private static string SecondUnknownSettingsPath
    {
        get
        {
            string dir = Path.Combine(OS.GetUserDataDir(), "DevouringVoid");
            return Path.Combine(dir, "settings_second_unknown.txt");
        }
    }

    /// <summary>
    /// 强制第三层（ActIndex == 2）的先古房间固定为噬灭虚空。
    /// 只在开新局（RunManager.GenerateRooms）生成房间时生效；已有 run 不会追溯。
    /// </summary>
    public static bool ForceAct3Ancient
    {
        get
        {
            if (_forceAct3Ancient is null)
            {
                EnsureLoaded();
            }

            return _forceAct3Ancient ?? false;
        }
        set
        {
            _forceAct3Ancient = value;
            Save();
        }
    }

    /// <summary>多人生效值：主机采用本机设置，客户端只采用主机广播值。</summary>
    public static bool ShouldForceAct3Ancient
    {
        get
        {
            var netType = RunManager.Instance?.NetService?.Type;
            if (netType == NetGameType.Client)
            {
                return _hostSyncedForce;
            }

            if (netType == NetGameType.Host)
            {
                return ForceAct3Ancient && !_hostSyncFailed;
            }

            return ForceAct3Ancient;
        }
    }

    /// <summary>
    /// 本幕进入第二个「?」时，强制该房间解析为事件，并把对应事件池的
    /// MadCultist / ArchaeologicalRuins 作为该事件返回。不修改地图拓扑。
    /// </summary>
    public static bool ForceSecondUnknownEvent
    {
        get
        {
            if (_forceSecondUnknownEvent is null)
            {
                EnsureLoaded();
            }

            return _forceSecondUnknownEvent ?? false;
        }
        set
        {
            _forceSecondUnknownEvent = value;
            Save();
        }
    }

    /// <summary>多人生效值：主机采用开局时的本机值，客户端只采用主机广播值。</summary>
    public static bool ShouldForceSecondUnknownEvent
    {
        get
        {
            var netType = RunManager.Instance?.NetService?.Type;
            if (netType == NetGameType.Client)
            {
                return _hostSyncedForceSecondUnknown;
            }

            if (netType == NetGameType.Host)
            {
                return _hostSyncedForceSecondUnknown && !_hostSyncFailed;
            }

            return ForceSecondUnknownEvent;
        }
    }

    internal static bool HostSyncFailed => _hostSyncFailed;

    internal static void BeginHostRunSync()
    {
        _hostSyncFailed = false;
        _hostSyncedForceSecondUnknown = ForceSecondUnknownEvent;
    }

    internal static void MarkHostSyncFailed()
    {
        _hostSyncFailed = true;
    }

    internal static void ApplyHostForce(bool enabled, bool forceSecondUnknown)
    {
        _hostSyncedForce = enabled;
        _hostSyncedForceSecondUnknown = forceSecondUnknown;
    }

    internal static void ResetHostSync()
    {
        _hostSyncedForce = false;
        _hostSyncedForceSecondUnknown = false;
    }

    public static void RegisterSettingsPage()
    {
        try
        {
            // 让主机/客户端在各自进程启动时就把本地文件读入缓存；
            // 多人以主机启动时的值为准，客户端的本地开关只影响单人。
            EnsureLoaded();

            var binding = ModSettingsBindings.Callback(
                Entry.ModId,
                "force_act3_ancient",
                () => ForceAct3Ancient,
                value => ForceAct3Ancient = value,
                Save,
                SaveScope.Global);

            var secondBinding = ModSettingsBindings.Callback(
                Entry.ModId,
                "force_second_unknown_event",
                () => ForceSecondUnknownEvent,
                value => ForceSecondUnknownEvent = value,
                Save,
                SaveScope.Global);

            RitsuLibFramework.RegisterModSettings(Entry.ModId, page =>
            {
                page
                    .WithTitle(ModSettingsText.Literal("噬灭虚空 / Devouring Void"))
                    .WithModDisplayName(ModSettingsText.Literal("噬灭虚空 / Devouring Void"))
                    .WithDescription(ModSettingsText.Literal("正式版功能开关，默认关闭 / Official feature switches, off by default"))
                    .AddSection("features", section =>
                    {
                        section
                            .WithTitle(ModSettingsText.Literal("功能开关 / Features"))
                            .AddToggle(
                                "force_act3_ancient",
                                ModSettingsText.Literal("强制第三层出现噬灭虚空 / Force Devouring Void in Act III"),
                                binding,
                                ModSettingsText.Literal("仅对新开局生效；默认关闭；多人游戏以主机设置为准。 / Applies to new runs only; default off. In multiplayer, the host's setting wins."))
                            .AddToggle(
                                "force_second_unknown_event",
                                ModSettingsText.Literal("保证本幕第二个问号触发模组事件 / Force each act's second ? to trigger the mod event"),
                                secondBinding,
                                ModSettingsText.Literal("默认关闭；不改地图；第二个「?」强制为事件并触发本幕对应的模组事件。建议开局前设置，多人以主机为准。 / Off by default; does not change the map. Each act's second ? becomes an event and triggers that act's mod event. Set before starting a run; host-authoritative in multiplayer."));
                    });
            });
        }
        catch (Exception ex)
        {
            Entry.Logger.Error($"{Entry.ModId}: RegisterSettingsPage failed: {ex}");
        }
    }

    public static void Save()
    {
        try
        {
            string path = SettingsPath;
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(path, ForceAct3Ancient ? "true" : "false");
            string secondPath = SecondUnknownSettingsPath;
            string? secondDir = Path.GetDirectoryName(secondPath);
            if (!string.IsNullOrEmpty(secondDir))
            {
                Directory.CreateDirectory(secondDir);
            }

            File.WriteAllText(secondPath, ForceSecondUnknownEvent ? "true" : "false");
        }
        catch (Exception ex)
        {
            Entry.Logger.Error($"{Entry.ModId}: save settings failed: {ex}");
        }
    }

    private static void EnsureLoaded()
    {
        try
        {
            string path = SettingsPath;
            _forceAct3Ancient = File.Exists(path)
                && bool.TryParse(File.ReadAllText(path).Trim(), out bool value)
                && value;
            string secondPath = SecondUnknownSettingsPath;
            _forceSecondUnknownEvent = File.Exists(secondPath)
                && bool.TryParse(File.ReadAllText(secondPath).Trim(), out bool secondValue)
                && secondValue;
        }
        catch
        {
            _forceAct3Ancient = false;
            _forceSecondUnknownEvent = false;
        }
    }
}
