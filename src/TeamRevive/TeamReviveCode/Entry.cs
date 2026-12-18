using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib.Interop;
using TeamRevive.Downed;

namespace TeamRevive;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    public const string ModId = "TeamRevive";
    public const string DisplayName = "Team Revive";
    public const string Version = "0.1.2";

    public static Logger Logger { get; } = new(ModId, LogType.Generic);
    private static bool _jmcRegistered;

    public static void Initialize()
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();

            ModTypeDiscoveryHub.RegisterModAssembly(ModId, assembly);

            var harmony = new Harmony(ModId);
            harmony.PatchAll(assembly);

            DownedService.Initialize();
            HostSettingsSync.Initialize();
            TryRegisterJmcModLib(assembly);

            Logger.Info($"{ModId} {Version} initialized.");
        }
        catch (Exception ex)
        {
            Logger.Info($"{ModId} initialization failed: {ex}");
            throw;
        }
    }

    /// <summary>
    /// JmcModLib 是可选的：有它就注册设置页/持久化，没有就用默认值继续跑。
    /// 用反射调用，避免 DLL 依赖导致“缺 JmcModLib 直接加载失败”。
    /// </summary>
    internal static void TryRegisterJmcModLib(Assembly assembly)
    {
        if (_jmcRegistered) return;
        try
        {
            var type = FindJmcRegistryType();
            if (type == null)
            {
                Logger.Info("JmcModLib not found; settings fall back to defaults.");
                return;
            }

            var method = type.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m =>
                {
                    if (m.Name != "Register") return false;
                    var ps = m.GetParameters();
                    return ps.Length == 5
                           && ps[0].ParameterType == typeof(bool)
                           && ps[1].ParameterType == typeof(string)
                           && ps[4].ParameterType == typeof(Assembly);
                });

            if (method == null)
            {
                Logger.Info("JmcModLib Register(bool,string,string,string,Assembly) not found; settings fall back to defaults.");
                return;
            }

            // 必须用立即完成（false）；deferred=true 需要调用方再 Done()，
            // 否则 JmcModLib 只注册 mod，不会扫描 Config 特性/加载设置项。
            method.Invoke(null, new object[] { false, ModId, DisplayName, Version, assembly });
            _jmcRegistered = true;
            Logger.Info("JmcModLib settings registered.");
        }
        catch (Exception ex)
        {
            Logger.Info($"JmcModLib registration skipped: {ex.Message}");
        }
    }

    /// <summary>JmcModLib 可能被它自己的 Bootstrap 加载到别的上下文，Type.GetType 解析不到，需要遍历已加载程序集。</summary>
    private static Type? FindJmcRegistryType()
    {
        var type = Type.GetType("JmcModLib.Core.ModRegistry, JmcModLib");
        if (type != null) return type;

        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!string.Equals(asm.GetName().Name, "JmcModLib", StringComparison.OrdinalIgnoreCase)) continue;
            type = asm.GetType("JmcModLib.Core.ModRegistry");
            if (type != null) return type;
        }

        return null;
    }
}
