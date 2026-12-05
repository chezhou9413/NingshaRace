using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace NingshaRaceLib.Rogue;

//保存现实中的深潜者，使身体在中心格停滞，并记录成功开局后的冷却。
public sealed class Building_RoadAltar : Building_Enterable
{
    private int readyAt;
    private RoadAltarExtension Settings => def.GetModExtension<RoadAltarExtension>();
    public bool Ready => GenTicks.TicksGame >= readyAt && HeldOriginal == null;
    public override Vector3 PawnDrawOffset => Vector3.zero;
    public Pawn HeldOriginal => innerContainer.OfType<Pawn>().FirstOrDefault();
    internal int WorkTicks => Settings.workTicks;
    internal bool HasPayout => innerContainer.Any(item => item is not Pawn);

    //标准进入建筑命令仍须通过祭坛作业，避免未经深度选择就让角色进入容器。
    public override AcceptanceReport CanAcceptPawn(Pawn pawn) => string.IsNullOrEmpty(Unavailable(pawn));

    //经原版进入建筑流程到达的角色同样须完成操纵作业。
    public override void TryAcceptPawn(Pawn pawn)
    {
        if (CanAcceptPawn(pawn))
            pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(RoadActorDefs.NingshaRoad_OperateAltar, this));
    }

    //只在本局正式接管后调用，打开选择窗口时不扣冷却。
    public void CommitCooldown() => readyAt = GenTicks.TicksGame + Settings.cooldownTicks;

    //祭坛旁放不下时转存原物，同一容器可以同时收纳深潜者和结算物资。
    internal bool StorePayout(Thing item)
    {
        return item is not Pawn && item is not Corpse && item.holdingOwner != null &&
            item.holdingOwner.TryTransferToContainer(item, innerContainer, canMergeWithExistingStacks: false);
    }

    //按实际剩余负重取回寄存物，不能携带的部分尝试落地，其余仍由祭坛保存。
    internal void CollectPayout(Pawn pawn)
    {
        int carried = 0, dropped = 0;
        foreach (var item in innerContainer.Where(item => item is not Pawn).ToList())
        {
            int canCarry = item.GetStatValue(StatDefOf.Mass) <= 0f ? item.stackCount :
                Math.Min(item.stackCount, Math.Max(0, MassUtility.CountToPickUpUntilOverEncumbered(pawn, item)));
            if (canCarry > 0)
                carried += innerContainer.TryTransferToContainer(item, pawn.inventory.innerContainer, canCarry, false);
            if (item.holdingOwner != innerContainer) continue;
            int remaining = item.stackCount;
            if (innerContainer.TryDrop(item, Position, Map, ThingPlaceMode.Near, out Thing _)) dropped += remaining;
        }
        int stored = innerContainer.Where(item => item is not Pawn).Sum(item => item.stackCount);
        Messages.Message($"取回寄存物资：携带 {carried} 件，放在祭坛旁 {dropped} 件，仍寄存 {stored} 件。", this,
            stored == 0 ? MessageTypeDefOf.TaskCompletion : MessageTypeDefOf.NeutralEvent, false);
    }

    //原人离开地图的工作与搬运系统；容器内仍保留同一个 Pawn。
    internal void HoldOriginal(Pawn original)
    {
        if (HeldOriginal != null || !original.Spawned || original.Map != Map || original.Position != Position)
            throw new InvalidOperationException("原小人必须站在空闲祭坛的中心。");
        original.DeSpawn();
        if (!innerContainer.TryAdd(original, false))
        {
            GenSpawn.Spawn(original, Position, Map);
            throw new InvalidOperationException("深潜祭坛无法收纳该角色。");
        }
    }

    //把同一名原人送回祭坛中心，恢复正常地图操作。
    internal void ReleaseOriginal()
    {
        var original = HeldOriginal;
        if (original == null) return;
        innerContainer.Remove(original);
        GenSpawn.Spawn(original, Position, Map);
    }

    //拒绝未解锁、冷却中、不能行动或已存在本局的开局请求。
    internal string Unavailable(Pawn pawn)
    {
        if (!Current.Game.GetComponent<RoadHistoryDiscovery>().Unlocked) return "尚未读完余烬集";
        if (GenTicks.TicksGame < readyAt) return "冷却剩余 " + (readyAt - GenTicks.TicksGame).ToStringTicksToPeriod();
        if (HeldOriginal != null || Current.Game.GetComponent<RoadGame>().Phase != RoadPhase.Idle) return "已有进行中的深潜";
        if (!pawn.IsFreeColonist || pawn.IsPrisoner || pawn.DevelopmentalStage.Baby()) return "仅可由能够行动的非婴儿殖民者操纵";
        if (pawn.Downed || pawn.InMentalState) return "角色当前无法操纵祭坛";
        if (pawn.health.hediffSet.HasHediff(RoadActorDefs.NingshaRoad_DiverSoul) ||
            pawn.health.hediffSet.HasHediff(RoadActorDefs.NingshaRoad_OriginalDiving)) return "角色已在深潜";
        return null;
    }

    //提供原版右键作业，并在入场条件未满足时显示原因。
    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn pawn)
    {
        foreach (var option in base.GetFloatMenuOptions(pawn)) yield return option;
        string reason = Unavailable(pawn);
        if (reason == null && !pawn.CanReserveAndReach(this, PathEndMode.OnCell, Danger.Deadly)) reason = "无法到达或祭坛已被占用";
        yield return new FloatMenuOption(reason == null ? "开启肉鸽（操纵祭坛）" : "开启肉鸽（" + reason + "）",
            reason == null ? () => OrderAltarJob(pawn, RoadActorDefs.NingshaRoad_OperateAltar) : null);
        if (!HasPayout || !pawn.IsFreeColonist || pawn.Downed || pawn.InMentalState || pawn.DevelopmentalStage.Baby()) yield break;
        bool reachable = pawn.CanReserveAndReach(this, PathEndMode.Touch, Danger.Deadly);
        yield return new FloatMenuOption(reachable ? "取回寄存物资" : "取回寄存物资（无法到达或祭坛已被占用）",
            reachable ? () => OrderAltarJob(pawn, RoadActorDefs.NingshaRoad_CollectPayout) : null);
    }

    //只给祭坛自己的两个有效指令添加触沙反馈。
    private void OrderAltarJob(Pawn pawn, JobDef job)
    {
        if (pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(job, this))) RoadSand.ClickAtPointer();
    }

    //拆除或移走祭坛前释放原人，使其始终能安全回到现实。
    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        if (HeldOriginal is { } original) RoadActors.MarkOriginal(original, false);
        base.DeSpawn(mode);
    }

    //保留现实角色本体及这座祭坛的独立冷却。
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref readyAt, "deepDiveReadyAt");
    }
}
