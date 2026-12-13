using System;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

public sealed partial class RoadGame
{
    //潜入者固定在首位，节点图上的调整保留至下一次出战。
    public void ReorderTeam(int from, int to)
    {
        if (phase != RoadPhase.Route || from <= 0 || to <= 0 || from >= roster.Count || to >= roster.Count || from == to) return;
        var pawn = roster[from];
        roster.RemoveAt(from);
        roster.Insert(to, pawn);
    }

    //按历史区的名额抽取候选，同一位置的空结果也保持稳定。
    public void OpenRecruit()
    {
        if (phase != RoadPhase.Route) return;
        if (roster.Count >= TeamLimit) { Reject(RoadText.Get("Ningsha_Run_Team_01")); return; }
        if (CountResource(RoadItems.Scroll) == 0) { Reject(RoadText.Get("Ningsha_Run_Team_02")); return; }
        var random = RollFor("recruit/" + recruitDraw);
        var catalog = region.recruits.Count == 0 ? DefDatabase<RoadRecruitDef>.AllDefsListForReading : region.recruits;
        int echo = Echo;
        var available = catalog.OrderBy(d => d.defName, StringComparer.Ordinal).Where(d => d.minLayer <= layer && d.minEcho <= echo &&
            d.weight > 0 && RoadRoll.Pass(random, d.chance)).ToList();
        if (available.Count == 0) { Reject(RoadText.Get("Ningsha_Run_Team_03")); return; }
        candidates.Clear();
        while (candidates.Count < region.recruitCandidates && available.Count > 0)
        {
            var pick = RoadRoll.Pick(random, available, d => d.weight);
            candidates.Add(pick);
            available.Remove(pick);
        }
        Go(RoadPhase.Recruit);
        if (phase != RoadPhase.Recruit) return;
        recruitDraw++;
        Spend(RoadItems.Scroll, 1);
    }

    //只接纳已展示且付得起的候选；取消保留蛇之理性。
    public void ChooseRecruit(string id)
    {
        if (phase != RoadPhase.Recruit) return;
        if (id != null)
        {
            var recruit = candidates.Find(x => x.defName == id);
            if (recruit == null || Reason < recruit.cost || roster.Count >= TeamLimit) return;
            var echo = PreviewPawn(id);
            try
            {
                ApplyStrategy(echo);
                if (!Spend(RoadItems.Reason, recruit.cost)) throw new InvalidOperationException(RoadText.Get("Ningsha_Run_Team_04"));
                roster.Add(echo);
                recruitOrigins[echo.ThingID] = recruit.defName + "|" + (recruitPrize == null ? "Ningsha_Run_Team_05" : "Ningsha_Run_Team_06");
                RecordGain(echo.def, 1);
            }
            catch (Exception error)
            {
                Log.Error("[往昔之路] 招募失败：" + error);
                Reject(error.Message);
                return;
            }
        }
        candidates.Clear();
        var prize = recruitPrize;
        var origin = recruitReturn;
        var ending = choiceEnding;
        recruitPrize = null;
        recruitReturn = RoadPhase.Idle;
        choiceEnding = null;
        if (prize == null) { Go(RoadPhase.Route); return; }
        if (id == null) Grant(RoadItems.Ash, prize.declineAsh);
        if (origin == RoadPhase.Reward) AfterNode();
        else if (origin == RoadPhase.Battle) CompleteNode();
        else FinishOption(ending);
    }

    //主动复苏不要求角色能接受工作指令，死亡由战斗刻统一处理。
    public bool CanUseSoul => phase == RoadPhase.Battle && Diver is { Dead: false } pawn &&
        pawn.MapHeld == levelMap && (pawn.Downed || pawn.stances?.stunner.StunTicksLeft > 0);

    //点击时重新判定，避免自动复苏后再消费一次。
    public void UseSoul()
    {
        if (!CanUseSoul || !RoadEncounter.IsRunning(this)) return;
        if (!TryUseSoul(Diver)) Reject(RoadText.Get("Ningsha_Run_Team_07"));
    }

    //自动与主动复苏共用同一次物资结算。
    private bool TryUseSoul(Pawn pawn)
    {
        if (Soul <= 0 || !RoadActors.Revive(pawn, levelMap, RoadActors.RevivalCell(pawn, levelMap))) return false;
        if (!Spend(RoadItems.Soul, 1)) throw new InvalidOperationException(RoadText.Get("Ningsha_Run_Team_08"));
        RoadVisuals.NotifyRevived(pawn);
        return true;
    }

    //每个战斗刻清理死亡残影，检查潜入者是否濒死。
    private void CheckParty()
    {
        for (int i = roster.Count - 1; i > 0; i--)
        {
            if (!roster[i].Dead) continue;
            var echo = roster[i];
            if (RecruitFor(echo)?.reviveOnClear == true)
            {
                if (echo.holdingOwner != reserve && echo.Corpse is not { Spawned: true })
                    RoadActors.KeepForExtraction(echo, reserve);
                continue;
            }
            roster.RemoveAt(i);
            RoadActors.DisposePawn(echo);
        }
        var pawn = Diver;
        if (pawn == null || !RoadActors.IsFatallyDown(pawn, Rules.fatalBleedTicks)) return;
        if (!TryHeart(pawn) && !TryUseSoul(pawn)) FailEncounter(RoadText.Get("Ningsha_Run_Team_09"));
    }

    //CL 关卡失败和本地死亡共用同一份带出选择。
    public void FailEncounter(string reason)
    {
        if (phase == RoadPhase.Battle) BeginExtraction(false, reason);
    }
}
