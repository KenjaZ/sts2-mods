using MegaCrit.Sts2.Core.Entities.Cards;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Enchantments;

/// <summary>噬灭 / Devour（阶段 1 · T07）：这张牌获得消耗与重放 1。</summary>
public sealed class Devour : ModEnchantmentTemplate
{
    public override EnchantmentAssetProfile AssetProfile => new(
        IconPath: "res://images/enchantments/devour.png");

    protected override void OnEnchant()
    {
        base.Card.AddKeyword(CardKeyword.Exhaust);
    }

    public override int EnchantPlayCount(int originalPlayCount)
    {
        return originalPlayCount + 1;
    }
}
