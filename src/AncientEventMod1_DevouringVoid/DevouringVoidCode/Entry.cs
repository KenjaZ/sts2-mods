using System.Reflection;
using DevouringVoidMod.Models.Ancients;
using DevouringVoidMod.Models.Cards;
using DevouringVoidMod.Models.Enchantments;
using DevouringVoidMod.Models.Events;
using DevouringVoidMod.Models.Powers;
using DevouringVoidMod.Models.Relics;
using DevouringVoidMod.Integration;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.RelicPools;
using STS2RitsuLib;
using STS2RitsuLib.Content;
using STS2RitsuLib.Interop;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    public const string ModId = "DevouringVoid";

    public static Logger Logger { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();

        ModTypeDiscoveryHub.RegisterModAssembly(ModId, assembly);
        RitsuLibFramework.EnsureGodotScriptsRegistered(assembly, Logger);

        ModContentPackBuilder.For(ModId)
            .Enchantment<Devour>()
            .Card<StatusCardPool, ParasiticUmbilical>(ModelPublicEntryOptions.FromFullPublicEntry("PARASITIC_UMBILICAL"))
            .Card<TokenCardPool, DeathRay>(ModelPublicEntryOptions.FromFullPublicEntry("DEATH_RAY"))
            .Card<QuestCardPool, UnknownBrand>(ModelPublicEntryOptions.FromFullPublicEntry("UNKNOWN_BRAND"))
            .Card<EventCardPool, DevouringBrand>(ModelPublicEntryOptions.FromFullPublicEntry("DEVOURING_BRAND"))
            .Card<CurseCardPool, Illusion>(ModelPublicEntryOptions.FromFullPublicEntry("ILLUSION"))
            .Power<DevouringBrandPower>()
            .Relic<EventRelicPool, DevouringTentacle>(ModelPublicEntryOptions.FromFullPublicEntry("DEVOURING_TENTACLE"))
            .Relic<EventRelicPool, CrawlingUmbilical>(ModelPublicEntryOptions.FromFullPublicEntry("CRAWLING_UMBILICAL"))
            .Relic<EventRelicPool, ElderAfterbirth>(ModelPublicEntryOptions.FromFullPublicEntry("ELDER_AFTERBIRTH"))
            .Relic<EventRelicPool, AberrantConstruct>(ModelPublicEntryOptions.FromFullPublicEntry("ABERRANT_CONSTRUCT"))
            .Relic<EventRelicPool, AccretionEnergy>(ModelPublicEntryOptions.FromFullPublicEntry("ACCRETION_ENERGY"))
            .Relic<EventRelicPool, SupergravityCore>(ModelPublicEntryOptions.FromFullPublicEntry("SUPERGRAVITY_CORE"))
            .Relic<EventRelicPool, MysteryDebris>(ModelPublicEntryOptions.FromFullPublicEntry("MYSTERY_DEBRIS"))
            .Relic<EventRelicPool, MaddeningEcho>(ModelPublicEntryOptions.FromFullPublicEntry("MADDENING_ECHO"))
            .Relic<EventRelicPool, BlindSeed>(ModelPublicEntryOptions.FromFullPublicEntry("BLIND_SEED"))
            .Relic<EventRelicPool, CursedArtifact>(ModelPublicEntryOptions.FromFullPublicEntry("CURSED_ARTIFACT"))
            .ActEvent<Overgrowth, MadCultist>()
            .ActEvent<Hive, ArchaeologicalRuins>()
            .ActAncient<Glory, DevouringVoid>()
            .Apply();

        // Act3 强制开关：RitsuLib 设置页 + 主机权威 Sidecar 同步。
        DevouringVoidSettings.RegisterSettingsPage();
        ForceAncientHostSync.Initialize();

        // 阶段 3：盲目之种的攻击无视格挡 / 意图显示需要 Harmony 补丁（引擎没有对应 hook）。
        // 单条 patch 目标缺失时不让整个 Mod 初始化失败，只记日志。
        try
        {
            var harmony = new Harmony($"{ModId}.patches");
            harmony.PatchAll(assembly);
        }
        catch (Exception ex)
        {
            Logger.Error($"{ModId}: Harmony patches failed: {ex}");
        }

        Logger.Info($"{ModId} initialized.");
    }
}
