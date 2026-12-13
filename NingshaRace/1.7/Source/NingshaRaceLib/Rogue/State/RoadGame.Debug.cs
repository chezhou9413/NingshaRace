using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//控制台入口仅在开发者模式可用，异常脱出保留给普通玩家。
public sealed partial class RoadGame
{
    private bool revealAll;

    //不在战斗中替换原版系统菜单，避免打断正在执行的命令。
    internal void SystemOptions()
    {
        var actions = new List<FloatMenuOption> { new(RoadText.Get("Ningsha_Run_Debug_01"), RoadPresentation.OpenGameMenu) };
        if (phase is not (RoadPhase.Idle or RoadPhase.Summary or RoadPhase.Extraction))
            actions.Add(new FloatMenuOption(RoadText.Get("Ningsha_Run_Debug_02"), () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                RoadText.Get("Ningsha_Run_Debug_03"), () => RecoverRun(RoadText.Get("Ningsha_Run_Debug_04"))))));
        if (Prefs.DevMode) actions.Add(new FloatMenuOption(RoadText.Get("Ningsha_Run_Debug_05"), DebugRoad));
        Find.WindowStack.Add(new FloatMenu(actions));
    }

    //直接开局仍使用实际祭坛和选中的殖民者。
    [DebugAction("NingshaRace", "往昔之路调试", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void DebugRoad()
    {
        if (Prefs.DevMode) Current.Game.GetComponent<RoadGame>().ShowDebugMenu();
    }

    //调试操作也经过实际发奖和结算路径。
    private void ShowDebugMenu()
    {
        string stats = string.Format(RoadText.Get("Ningsha_Run_Debug_06"), openings, clears, lessons, trueEndings, falseEndings, ripples, looseness);
        var options = new List<FloatMenuOption>
        {
            new(RoadText.Get("Ningsha_Run_Debug_07"), () => { Log.Message($"{RoadText.Get("Ningsha_Run_Debug_08")} {stats}，阶段 {phase}，历史区 {region?.defName}，层 {layer}，节点 {currentId} → {selectedId}，队伍 {roster.Count}，种子 {seed}，关卡 {instanceId}"); Messages.Message(stats, MessageTypeDefOf.NeutralEvent, false); }),
            new(RoadText.Get("Ningsha_Run_Debug_09"), () => ripples++), new(RoadText.Get("Ningsha_Run_Debug_10"), () => ripples = Math.Max(0, ripples - 1)),
            new(RoadText.Get("Ningsha_Run_Debug_11"), () => looseness = Math.Min(region?.maxLooseness ?? int.MaxValue, looseness + 1)),
            new(RoadText.Get("Ningsha_Run_Debug_12"), () => looseness = Math.Max(0, looseness - 1)),
            new(RoadText.Get("Ningsha_Editor_Shop"), () => Find.WindowStack.Add(new Dialog_RoadShopEditor())),
            new(RoadText.Get("Ningsha_Run_Debug_13"), () => Find.WindowStack.Add(new Dialog_RoadRecruitEditor()))
        };
        if (phase == RoadPhase.Idle)
        {
            options.Add(new FloatMenuOption(RoadText.Get("Ningsha_Run_Debug_14"), DebugStart));
            options.Add(new FloatMenuOption(RoadText.Get("Ningsha_Run_Debug_15"), () => Find.WindowStack.Add(
                Dialog_MessageBox.CreateConfirmation(RoadText.Get("Ningsha_Run_Debug_16"), ResetProgress, true))));
        }
        else if (phase == RoadPhase.Route)
        {
            options.Add(new FloatMenuOption(RoadText.Get("Ningsha_Run_Debug_17"), () =>
            {
                revealAll = true;
                foreach (var stop in stops) stop.hidden = false;
                nodeCache = null;
            }));
            foreach (var def in new[] { RoadItems.Soul, RoadItems.Ash, RoadItems.Reason, RoadItems.Echo, RoadItems.Scroll })
                options.Add(new FloatMenuOption((RoadText.Get("Ningsha_Run_Debug_18") + " ") + def.label, () => Grant(def, def.stackLimit)));
            foreach (var def in AvailableRelics()) options.Add(new FloatMenuOption((RoadText.Get("Ningsha_Run_Debug_18") + " ") + def.label, () => Grant(def, 1)));
            for (int i = 1; i <= region.layers.Count; i++)
            {
                int target = i;
                if (i != layer) options.Add(new FloatMenuOption((RoadText.Get("Ningsha_Run_Debug_19") + " ") + region.layers[i - 1].label, () =>
                {
                    StartLayer(target);
                    visited.RemoveWhere(id => FindStop(id) != null);
                    blockedStops.RemoveWhere(id => FindStop(id) != null);
                }));
            }
            foreach (var ending in DefDatabase<RoadEndingDef>.AllDefsListForReading)
                options.Add(new FloatMenuOption((RoadText.Get("Ningsha_Run_Debug_20") + " ") + ending.label, () => FinishEnding(ending)));
        }
        if (phase is not (RoadPhase.Idle or RoadPhase.Summary))
            options.Add(new FloatMenuOption(RoadText.Get("Ningsha_Run_Debug_02"), () => RecoverRun(RoadText.Get("Ningsha_Run_Debug_21"))));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    //跳过等待动作，仍要求祭坛空闲，避免破坏其他局的收容关系。
    private void DebugStart()
    {
        if (Find.Selector.SingleSelectedThing is not Pawn { IsFreeColonist: true, Spawned: true, Downed: false } pawn)
        { Reject(RoadText.Get("Ningsha_Run_Debug_22")); return; }
        var source = pawn.Map.listerBuildings.AllBuildingsColonistOfClass<Building_RoadAltar>().FirstOrDefault(a => a.Ready);
        if (source == null) { Reject(RoadText.Get("Ningsha_Run_Debug_23")); return; }
        pawn.Position = source.Position;
        pawn.Notify_Teleported();
        Begin(pawn, source);
    }
}
