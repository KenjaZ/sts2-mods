using System.Reflection;
using System.Text;
using MegaCrit.Sts2.Core.Entities.Players;
using TeamRevive.Downed;

namespace TeamRevive.Testing;

/// <summary>
/// 可选对接 TestPilot（sts2-mcp 的 Sts2Bridge）。全程反射，不引用 Sts2Bridge.dll：
/// 测试期 bridge 在就登记状态，正常游玩 bridge 不在就静默跳过。
/// </summary>
internal static class TestPilotLink
{
    private static bool _registered;

    public static void TryRegister()
    {
        if (_registered) return;

        try
        {
            var api = FindApiType();
            if (api == null) return;

            var method = api.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m =>
                {
                    if (m.Name != "RegisterState") return false;
                    var ps = m.GetParameters();
                    return ps.Length == 2
                           && ps[0].ParameterType == typeof(string)
                           && ps[1].ParameterType == typeof(Func<string>);
                });

            if (method == null) return;

            method.Invoke(null, new object[] { Entry.ModId, new Func<string>(Describe) });
            _registered = true;
            Entry.Logger.Info("[TeamRevive] TestPilot state registered.");
        }
        catch (Exception ex)
        {
            Entry.Logger.Info($"[TeamRevive] TestPilot link skipped: {ex.Message}");
        }
    }

    private static Type? FindApiType()
    {
        var direct = Type.GetType("TestPilot.Api, Sts2Bridge");
        if (direct != null) return direct;

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var name = assembly.GetName().Name;
            if (name == null || !name.Contains("Sts2Bridge", StringComparison.OrdinalIgnoreCase)) continue;

            var type = assembly.GetType("TestPilot.Api");
            if (type != null) return type;
        }

        return null;
    }

    /// <summary>给 TestPilot 的只读状态：每名玩家的 HP / 倒地 / 复活条 / 次数。</summary>
    private static string Describe()
    {
        try
        {
            var state = DownedService.CurrentCombat;
            if (state == null) return "{\"combat\":false}";

            var sb = new StringBuilder();
            sb.Append("{\"combat\":true,\"playerCount\":").Append(state.Players.Count).Append(",\"players\":[");

            for (int i = 0; i < state.Players.Count; i++)
            {
                var player = state.Players[i];
                if (i > 0) sb.Append(',');
                AppendPlayer(sb, player);
            }

            sb.Append("]}");
            return sb.ToString();
        }
        catch (Exception ex)
        {
            return "{\"combat\":false,\"error\":\"" + ex.GetType().Name + "\"}";
        }
    }

    private static void AppendPlayer(StringBuilder sb, Player player)
    {
        var creature = player.Creature;
        var power = creature?.GetPower<DownedPower>();

        sb.Append("{\"netId\":").Append(player.NetId);
        sb.Append(",\"hp\":").Append(creature?.CurrentHp ?? 0);
        sb.Append(",\"maxHp\":").Append(creature?.MaxHp ?? 0);

        if (power == null)
        {
            sb.Append(",\"downed\":false,\"barCur\":0,\"barMax\":0,\"downs\":0,\"revives\":0}");
            return;
        }

        sb.Append(",\"downed\":").Append(power.IsDowned ? "true" : "false");
        sb.Append(",\"barCur\":").Append(power.BarCurrent);
        sb.Append(",\"barMax\":").Append(power.BarMax);
        sb.Append(",\"downs\":").Append(power.DownsThisCombat);
        sb.Append(",\"revives\":").Append(power.RevivesThisCombat);
        sb.Append('}');
    }
}
