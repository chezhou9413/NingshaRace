using System;
using RimWorld;
using Verse;
using Verse.Sound;

namespace NingshaRaceLib.Rogue;

//四个声音分别对应翻页、骰子落定、取得奖励与灵魂重塑。
internal enum RoadCue { Turn, Impact, Claim, Revive }

//以界面声音播放，不随战场摄像机距离或模拟暂停而衰减。
[DefOf]
internal static class RoadAudio
{
    public static SoundDef NingshaRoad_UITurn, NingshaRoad_UIImpact, NingshaRoad_UIClaim, NingshaRoad_UIRevive;

    //遵循原版 DefOf 的初始化顺序。
    static RoadAudio() => DefOfHelper.EnsureInitializedInCtor(typeof(RoadAudio));

    //由实际交互或单次动画标记触发。
    internal static void Play(RoadCue cue)
    {
        SoundDef sound = cue switch
        {
            RoadCue.Turn => NingshaRoad_UITurn,
            RoadCue.Impact => NingshaRoad_UIImpact,
            RoadCue.Claim => NingshaRoad_UIClaim,
            RoadCue.Revive => NingshaRoad_UIRevive,
            _ => throw new ArgumentOutOfRangeException(nameof(cue))
        };
        sound.PlayOneShotOnCamera();
    }
}
