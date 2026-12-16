using System.Collections.Generic;
using DevouringVoidMod.Models.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Ancients;

/// <summary>
/// 先古之民：噬灭虚空 / Devouring Void。
/// 只在第三层（Glory，ActIndex == 2）出现。
/// 阶段 0：选项抽取逻辑已按设计实现（三组各抽 1），遗物本身仍是空壳。
/// </summary>
public sealed class DevouringVoid : ModAncientEventTemplate
{
    public override bool IsValidForAct(ActModel act) => act.Index == 2;

    public override AncientEventPresentationAssetProfile AncientPresentationAssetProfile => new(
        MapIconPath: "res://images/packed/map/ancients/ancient_node_devouring_void.png",
        MapIconOutlinePath: "res://images/packed/map/ancients/ancient_node_devouring_void_outline.png",
        RunHistoryIconPath: "res://images/ui/run_history/devouring_void.png",
        RunHistoryIconOutlinePath: "res://images/ui/run_history/devouring_void_outline.png");

    public override EventAssetProfile AssetProfile => new(
        BackgroundScenePath: "res://scenes/events/background_scenes/devouring_void_background.tscn");

    public override IEnumerable<EventOption> AllPossibleOptions
    {
        get
        {
            // 九个遗物选项，供调试/控制台按名字强制选择。
            yield return CreateModRelicOption<DevouringTentacle>();
            yield return CreateModRelicOption<CrawlingUmbilical>();
            yield return CreateModRelicOption<ElderAfterbirth>();
            yield return CreateModRelicOption<AberrantConstruct>();
            yield return CreateModRelicOption<AccretionEnergy>();
            yield return CreateModRelicOption<SupergravityCore>();
            yield return CreateModRelicOption<MysteryDebris>();
            yield return CreateModRelicOption<MaddeningEcho>();
            yield return CreateModRelicOption<BlindSeed>();
        }
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        // 三组各抽一个：触须 / 天体 / 影响。
        return new[]
        {
            Pick(
                CreateModRelicOption<DevouringTentacle>(),
                CreateModRelicOption<CrawlingUmbilical>(),
                CreateModRelicOption<ElderAfterbirth>()),
            Pick(
                CreateModRelicOption<AberrantConstruct>(),
                CreateModRelicOption<AccretionEnergy>(),
                CreateModRelicOption<SupergravityCore>()),
            Pick(
                CreateModRelicOption<MysteryDebris>(),
                CreateModRelicOption<MaddeningEcho>(),
                CreateModRelicOption<BlindSeed>()),
        };
    }

    private EventOption Pick(params EventOption[] options) => Rng.NextItem(options)!;
}
