using MegaCrit.Sts2.Core.Entities.Creatures;

namespace TeamRevive.Downed;

/// <summary>
/// 判断伤害来源是不是“来救倒地队友的玩家侧单位”：
/// 玩家本人，或该玩家拥有的宠物（Osty / Byrdpip 等）。
/// </summary>
internal static class RescueSource
{
    public static bool IsRescuingDealer(Creature? dealer, Creature target)
    {
        if (dealer == null) return false;

        if (dealer.IsPlayer) return dealer != target;

        var petOwner = dealer.PetOwner;
        var ownerCreature = petOwner?.Creature;
        return ownerCreature != null && ownerCreature != target && ownerCreature.IsPlayer;
    }
}
