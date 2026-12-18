using System.Collections.Generic;
using System.Linq;
using DevouringVoidMod.Models.Events;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Odds;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace DevouringVoidMod.Integration;

/// <summary>
/// 正式功能开关：本幕进入第二个「?」时，强制该 ? 解析成事件，并把本幕的模组事件
/// 作为这次事件返回。只改房间判定和事件选择，不改地图拓扑。
/// </summary>
internal static class SecondUnknownEventRule
{
    public static bool ShouldApply(RunState runState)
    {
        return DevouringVoidSettings.ShouldForceSecondUnknownEvent
            && runState.CurrentActIndex is 0 or 1
            && runState.CurrentMapPoint?.PointType == MapPointType.Unknown;
    }

    public static int CountPreviousUnknowns(RunState runState)
    {
        if (runState.MapPointHistory.Count <= runState.CurrentActIndex)
        {
            return -1;
        }

        return runState.MapPointHistory[runState.CurrentActIndex]
            .Count(entry => entry.MapPointType == MapPointType.Unknown);
    }

    public static EventModel? TargetFor(RunState runState)
    {
        return runState.CurrentActIndex switch
        {
            0 => ModelDb.Event<MadCultist>(),
            1 => ModelDb.Event<ArchaeologicalRuins>(),
            _ => null,
        };
    }

    public static bool TryGetSecondTarget(RunState runState, out EventModel? target)
    {
        target = null;
        if (!ShouldApply(runState) || CountPreviousUnknowns(runState) != 1)
        {
            return false;
        }

        target = TargetFor(runState);
        return target != null
            && target.IsAllowed(runState)
            && !runState.VisitedEventIds.Contains(target.Id);
    }

    public static void ReserveTargetForFirstEvent(RunState runState)
    {
        if (!ShouldApply(runState) || CountPreviousUnknowns(runState) != 0)
        {
            return;
        }

        EventModel? target = TargetFor(runState);
        if (target == null)
        {
            return;
        }

        // Keep the target event away from the first event slot so it cannot be
        // consumed before the second ?.  The second ? returns it directly.
        var rooms = runState.Act.GetRoomsDebug();
        if (rooms.events.Remove(target))
        {
            rooms.events.Add(target);
        }
    }
}

[HarmonyPatch(typeof(UnknownMapPointOdds), "Roll", new[]
{
    typeof(IEnumerable<RoomType>),
    typeof(IRunState),
})]
internal static class ForceSecondUnknownRoomTypePatch
{
    private static bool Prefix(IRunState runState, ref RoomType __result)
    {
        if (runState is not RunState state)
        {
            return true;
        }

        if (!SecondUnknownEventRule.TryGetSecondTarget(state, out _))
        {
            return true;
        }

        __result = RoomType.Event;
        return false;
    }
}

[HarmonyPatch(typeof(ActModel), "PullNextEvent", new[] { typeof(RunState) })]
internal static class ForceSecondUnknownEventPatch
{
    private static bool Prefix(ActModel __instance, RunState runState, ref EventModel __result)
    {
        if (!SecondUnknownEventRule.ShouldApply(runState))
        {
            return true;
        }

        // The first ? may itself resolve to an event. Reserve the target so it
        // cannot be consumed before the second ?.
        if (SecondUnknownEventRule.CountPreviousUnknowns(runState) == 0)
        {
            SecondUnknownEventRule.ReserveTargetForFirstEvent(runState);
            return true;
        }

        if (!SecondUnknownEventRule.TryGetSecondTarget(runState, out EventModel? target))
        {
            return true;
        }

        __result = target!;
        runState.AddVisitedEvent(target!);
        return false;
    }
}
