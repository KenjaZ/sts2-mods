using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using RelicTrade.Diagnostics;
using RelicTrade.UI;
using STS2RitsuLib.CardPiles.Nodes;

namespace RelicTrade.Integration;

/// <summary>
/// RitsuLib reads a mod top-bar button's hover tip from the vanilla <c>static_hover_tips</c>
/// table. Shipping that table would shadow the vanilla one and break every vanilla tooltip,
/// so instead we swap in our own <c>trade_ui</c> text once the button binds to the local player.
/// </summary>
internal static class TopBarTipPatch
{
    private static readonly FieldInfo? HoverTipField = typeof(NModCardPileButton)
        .GetField("_hoverTip", BindingFlags.Instance | BindingFlags.NonPublic);

    internal static void Install(Harmony harmony)
    {
        try
        {
            var target = AccessTools.Method(typeof(NModCardPileButton), "Initialize");
            if (target == null)
            {
                Entry.Logger.Info("TopBarTipPatch: NModCardPileButton.Initialize not found.");
                return;
            }

            var postfix = new HarmonyMethod(typeof(TopBarTipPatch)
                .GetMethod(nameof(Postfix), BindingFlags.Static | BindingFlags.NonPublic));
            harmony.Patch(target, postfix: postfix);
            Entry.Logger.Info("TopBarTipPatch installed.");
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TopBarTipPatch.Install", ex);
        }
    }

    private static void Postfix(NModCardPileButton __instance)
    {
        try
        {
            var definition = __instance.ActionDefinition;
            var id = TopBarStatus.ButtonId;
            if (definition == null || id == null) return;
            if (!string.Equals(definition.Id, id, StringComparison.OrdinalIgnoreCase)) return;

            var field = HoverTipField;
            if (field == null) return;

            var text = new LocString("trade_ui", "TRADE_TOPBAR_DESC");
            var icon = GD.Load<Texture2D>(TopBarStatus.IconPath);
            field.SetValue(__instance, new HoverTip(text, icon));
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TopBarTipPatch.Postfix", ex);
        }
    }
}
