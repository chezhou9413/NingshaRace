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
        if (roster.Count >= TeamLimit) { Reject("队伍已满。"); return; }
        if (CountResource(RoadItems.Scroll) == 0) { Reject("需要一份残影召唤卷。"); return; }
        var random = RollFor("recruit/" + recruitDraw);
        var catalog = region.recruits.Count == 0 ? DefDatabase<RoadRecruitDef>.AllDefsListForReading : region.recruits;
        int echo = Echo;
        var available = catalog.OrderBy(d => d.defName, StringComparer.Ordinal).Where(d => d.minLayer <= layer && d.minEcho <= echo &&
            d.weight > 0 && RoadRoll.Pass(random, d.chance)).ToList();
        if (available.Count == 0) { Reject("此处未出现候选，召唤卷已保留。可在下一节点再试。"); return; }
        candidates.Clear();
        while (candidates.Count < region.recruitCandidates && available.Count > 0)
        {
            var pick = RoadRoll.Pick(random, available, d => d.weight);
            candidates.Add(pick);
            available.Remove(pick);
        }
        recruitDraw++;
        Spend(RoadItems.Scroll, 1);
        Go(RoadPhase.Recruit);
    }

    //只接纳已展示且付得起的候选；取消保留蛇之理性。
    public void ChooseRecruit(string id)
    {
        if (phase != RoadPhase.Recruit) return;
        if (id != null)
        {
            var recruit = candidates.Find(x => x.defName == id);
            if (recruit == null || Reason < recruit.cost || roster.Count >= TeamLimit) return;
            var echo = RoadActors.CreateEcho(recruit.pawnKind);
            try
            {
                ApplyStrategy(echo);
                if (!reserve.TryAdd(echo, false)) throw new InvalidOperationException("无法安置残影。");
                if (!Spend(RoadItems.Reason, recruit.cost)) throw new InvalidOperationException("蛇之理性不足。");
                roster.Add(echo);
            }
            catch (Exception error)
            {
                RoadActors.DisposePawn(echo);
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

    //在每个已完成的战斗刻处理死亡和复活，复活成功才扣魂。
    private void CheckParty()
    {
        for (int i = roster.Count - 1; i > 0; i--)
        {
            if (!roster[i].Dead) continue;
            var echo = roster[i];
            roster.RemoveAt(i);
            RoadActors.DisposePawn(echo);
        }
        var pawn = Diver;
        if (pawn == null || !RoadActors.IsFatallyDown(pawn)) return;
        var cell = RoadActors.RevivalCell(pawn, levelMap);
        if (Soul > 0 && RoadActors.Revive(pawn, levelMap, cell))
        {
            Spend(RoadItems.Soul, 1);
            RoadVisuals.NotifyRevived(pawn);
            return;
        }
        FailEncounter("潜入者死亡");
    }

    //CL 关卡失败和本地死亡共用同一份带出选择。
    public void FailEncounter(string reason)
    {
        if (phase == RoadPhase.Battle) BeginExtraction(false, reason);
    }
}
