using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using TeamRevive.Downed;

namespace TeamRevive.Patches;

/// <summary>
/// 倒地目标不是“真正挨打”的目标：除 DownedPower 自己的扣条回调外，
/// 其他 Power 的受击反应（荆棘、火焰屏障、反射、钉刺等）全部跳过。
/// 这样救援攻击不会被当作正常受击来触发反伤；复活后自动恢复原版行为。
/// 注意：Relic 的受击反应都要求 UnblockedDamage &gt; 0，倒地目标不会满足。
/// </summary>
internal static class DownedReactionPrefix
{
    internal static bool Prefix(PowerModel power, ref Task __result)
    {
        if (power.Owner?.GetPower<DownedPower>()?.IsDowned != true) return true;
        __result = Task.CompletedTask;
        return false;
    }
}

[HarmonyPatch(typeof(ThornsPower), nameof(ThornsPower.BeforeDamageReceived))]
internal static class GuardThornsPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(AsleepPower), nameof(AsleepPower.AfterDamageReceived))]
internal static class GuardAsleepPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(CurlUpPower), nameof(CurlUpPower.AfterDamageReceived))]
internal static class GuardCurlUpPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(FlameBarrierPower), nameof(FlameBarrierPower.AfterDamageReceived))]
internal static class GuardFlameBarrierPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(FlutterPower), nameof(FlutterPower.AfterDamageReceived))]
internal static class GuardFlutterPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(HardenedShellPower), nameof(HardenedShellPower.AfterDamageReceived))]
internal static class GuardHardenedShellPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(ImpaledPower), nameof(ImpaledPower.AfterDamageReceived))]
internal static class GuardImpaledPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(InfernoPower), nameof(InfernoPower.AfterDamageReceived))]
internal static class GuardInfernoPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(PersonalHivePower), nameof(PersonalHivePower.AfterDamageReceived))]
internal static class GuardPersonalHivePower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(PlowPower), nameof(PlowPower.AfterDamageReceived))]
internal static class GuardPlowPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(ReflectPower), nameof(ReflectPower.AfterDamageReceived))]
internal static class GuardReflectPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(RupturePower), nameof(RupturePower.AfterDamageReceived))]
internal static class GuardRupturePower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(ShriekPower), nameof(ShriekPower.AfterDamageReceived))]
internal static class GuardShriekPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(SlipperyPower), nameof(SlipperyPower.AfterDamageReceived))]
internal static class GuardSlipperyPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(SlumberPower), nameof(SlumberPower.AfterDamageReceived))]
internal static class GuardSlumberPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}

[HarmonyPatch(typeof(TheGambitPower), nameof(TheGambitPower.AfterDamageReceived))]
internal static class GuardTheGambitPower
{
    private static bool Prefix(PowerModel __instance, ref Task __result) => DownedReactionPrefix.Prefix(__instance, ref __result);
}
