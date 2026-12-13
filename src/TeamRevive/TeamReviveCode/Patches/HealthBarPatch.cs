using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.addons.mega_text;
using TeamRevive.Downed;

namespace TeamRevive.Patches;

/// <summary>
/// 倒地时把原版血条渲染成紫色复活条：颜色借用原版“无限血条”的紫色，数字换成 当前/上限。
/// </summary>
[HarmonyPatch(typeof(NHealthBar), nameof(NHealthBar.RefreshValues))]
internal static class HealthBarPatch
{
    private static readonly FieldInfo? CreatureField = AccessTools.Field(typeof(NHealthBar), "_creature");
    private static readonly FieldInfo? ForegroundField = AccessTools.Field(typeof(NHealthBar), "_hpForeground");
    private static readonly FieldInfo? LabelField = AccessTools.Field(typeof(NHealthBar), "_hpLabel");
    private static readonly FieldInfo? ExpectedMaxWidthField = AccessTools.Field(typeof(NHealthBar), "_expectedMaxFgWidth");
    private static readonly FieldInfo? PoisonField = AccessTools.Field(typeof(NHealthBar), "_poisonForeground");
    private static readonly FieldInfo? DoomField = AccessTools.Field(typeof(NHealthBar), "_doomForeground");

    private static readonly Color DownedBarColor = new("C5BBED");

    private static void Postfix(NHealthBar __instance)
    {
        try
        {
            if (CreatureField?.GetValue(__instance) is not Creature creature) return;

            var power = creature.GetPower<DownedPower>();
            if (power == null || !power.IsDowned) return;

            if (PoisonField?.GetValue(__instance) is Control poison) poison.Visible = false;
            if (DoomField?.GetValue(__instance) is Control doom) doom.Visible = false;

            if (ForegroundField?.GetValue(__instance) is Control foreground)
            {
                // 原版在没有可显示血量时会隐藏前景条，倒地态必须强制显示。
                foreground.Visible = true;
                foreground.SelfModulate = DownedBarColor;
                if (ExpectedMaxWidthField?.GetValue(__instance) is float maxWidth && maxWidth > 0f)
                {
                    float ratio = Math.Clamp((float)power.BarCurrent / Math.Max(1, power.BarMax), 0f, 1f);
                    foreground.OffsetRight = Math.Max(12f, maxWidth * ratio) - maxWidth;
                }
            }

            if (LabelField?.GetValue(__instance) is MegaLabel label)
            {
                label.SetTextAutoSize($"{power.BarCurrent}/{power.BarMax}");
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Info($"[TeamRevive] health bar patch failed: {ex.Message}");
        }
    }
}
