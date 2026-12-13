using System;
using System.IO;

namespace TeamRevive.Diagnostics;

/// <summary>
/// 独立的战斗诊断日志：只记录 TeamRevive 自己的关键事件，方便联机测试后回看。
/// 不参与玩法，不改变任何状态；任何写入异常都静默忽略。
/// 文件位置：%APPDATA%\SlayTheSpire2\teamrevive\combat_yyyyMMdd_HHmmss.log
/// </summary>
internal static class CombatLog
{
    private static Godot.FileAccess? _file;
    private static string? _path;
    private static bool _failed;
    private static readonly object _gate = new();

    public static string LogPath => _path ?? "(not opened)";

    private static bool EnsureOpen()
    {
        if (_file != null) return true;
        if (_failed) return false;

        try
        {
            Godot.DirAccess.MakeDirRecursiveAbsolute("user://teamrevive");
            _path = $"user://teamrevive/combat_{DateTime.Now:yyyyMMdd_HHmmss}.log";
            _file = Godot.FileAccess.Open(_path, Godot.FileAccess.ModeFlags.Write);
            if (_file == null)
            {
                _failed = true;
                return false;
            }

            _file.StoreLine($"# TeamRevive combat log, started {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            _file.Flush();
            Entry.Logger.Info($"[TeamRevive] combat log -> {Godot.ProjectSettings.GlobalizePath(_path)}");
            return true;
        }
        catch (Exception ex)
        {
            _failed = true;
            Entry.Logger.Info($"[TeamRevive] combat log disabled: {ex.Message}");
            return false;
        }
    }

    public static void Write(string line)
    {
        try
        {
            if (!EnsureOpen() || _file == null) return;
            _file.StoreLine($"{DateTime.Now:HH:mm:ss.fff} {line}");
            _file.Flush();
        }
        catch
        {
            // 日志失败绝不影响玩法
        }
    }

    public static void CombatStart(int playerCount, string players)
        => Write($"combat_start players={playerCount} [{players}]");

    public static void CombatEnd()
        => Write("combat_end");

    public static void Downed(ulong netId, int bar, int downs)
        => Write($"downed netId={netId} bar={bar}/{bar} downs={downs}");

    public static void Drain(ulong netId, int amount, int cur, int max, int playerCount, string card)
        => Write($"drain netId={netId} amount={amount} bar={cur}/{max} n={playerCount} card={card}");

    public static void Preview(ulong netId, decimal amount, int scaled, int playerCount, string card)
        => Write($"preview netId={netId} amount={amount} scaled={scaled} n={playerCount} card={card}");

    public static void Revive(ulong netId, int hp, int revives)
        => Write($"revive netId={netId} hp={hp} revives={revives}");

    public static void ExtraTurn(ulong netId)
        => Write($"extra_turn netId={netId}");

    public static void CardBlocked(ulong netId, string card, string pile)
        => Write($"card_blocked netId={netId} card={card} pile={pile}");

    public static void RealDeath(ulong netId, string reason)
        => Write($"real_death netId={netId} reason={reason}");
}
