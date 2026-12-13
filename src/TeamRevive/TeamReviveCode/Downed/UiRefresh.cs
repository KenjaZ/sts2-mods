using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace TeamRevive.Downed;

/// <summary>
/// 倒地状态变化后主动刷新血条 UI（原版只在 HP/战斗状态变化时刷新）。
/// 同时刷新头顶状态显示和左上角多人 HUD 的 NHealthBar。
/// </summary>
internal static class UiRefresh
{
    private static readonly FieldInfo? StateDisplayField = AccessTools.Field(typeof(NCreature), "_stateDisplay");
    private static readonly MethodInfo? RefreshMethod =
        AccessTools.Method(typeof(NCreatureStateDisplay), "RefreshValues");
    private static readonly FieldInfo? HealthBarField =
        AccessTools.Field(typeof(NMultiplayerPlayerState), "_healthBar");
    private static readonly MethodInfo? RefreshMultiplayerStateMethod =
        AccessTools.Method(typeof(NMultiplayerPlayerState), "RefreshValues");
    private static readonly MethodInfo? UpdateHealthBarWidthMethod =
        AccessTools.Method(typeof(NMultiplayerPlayerState), "UpdateHealthBarWidth");

    public static void Refresh(Creature creature)
    {
        try
        {
            RefreshCreatureStateDisplay(creature);
            RefreshMultiplayerHud(creature);
        }
        catch (Exception ex)
        {
            Entry.Logger.Info($"[TeamRevive] ui refresh failed: {ex.Message}");
        }
    }

    private static void RefreshCreatureStateDisplay(Creature creature)
    {
        var node = NCombatRoom.Instance?.GetCreatureNode(creature);
        if (node == null) return;

        var display = StateDisplayField?.GetValue(node);
        RefreshMethod?.Invoke(display, null);
    }

    private static void RefreshMultiplayerHud(Creature creature)
    {
        var container = NRun.Instance?.GlobalUi?.MultiplayerPlayerContainer;
        if (container == null) return;

        for (int i = 0; i < container.GetChildCount(); i++)
        {
            if (container.GetChild(i) is not NMultiplayerPlayerState state) continue;
            if (state.Player?.Creature != creature) continue;

            // 原版 RefreshValues 的顺序是 UpdateHealthBarWidth → _healthBar.RefreshValues；
            // 必须走这个顺序，否则 HealthBarPatch 刚写入的复活条宽度会被宽度刷新覆盖。
            if (RefreshMultiplayerStateMethod != null)
            {
                RefreshMultiplayerStateMethod.Invoke(state, null);
            }
            else if (HealthBarField?.GetValue(state) is NHealthBar healthBar)
            {
                UpdateHealthBarWidthMethod?.Invoke(state, null);
                healthBar.RefreshValues();
            }
        }
    }
}
