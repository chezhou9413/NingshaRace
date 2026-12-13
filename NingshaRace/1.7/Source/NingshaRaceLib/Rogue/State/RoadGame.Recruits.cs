using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//保存队员的招募来源，已死队员只在明确配置通关复苏时保留。
public sealed partial class RoadGame
{
    private Dictionary<string, string> recruitOrigins = new();
    private List<Pawn> previewPawns = new();

    //配置了专用立绘时，不让角色画像覆盖立绘。
    internal bool ShowPortrait(string id) => candidates.Find(x => x.defName == id)?.portraitPath.NullOrEmpty() == true;

    //候选只生成一次，招募后沿用同一角色，避免画像与实际装备不符。
    internal Pawn PreviewPawn(string id)
    {
        int index = candidates.FindIndex(x => x.defName == id);
        return index >= 0 && index < previewPawns.Count ? previewPawns[index] : null;
    }

    //候选随队伍容器存档，未录用者离开招募页时释放。
    private void PreparePreviews()
    {
        try
        {
            foreach (var candidate in candidates)
            {
                var pawn = RoadActors.CreateEcho(candidate.pawnKind);
                previewPawns.Add(pawn);
                if (!reserve.TryAdd(pawn, false)) throw new System.InvalidOperationException(RoadText.Get("Ningsha_Recruit_Recruits_01"));
            }
        }
        catch
        {
            ClearPreviews();
            throw;
        }
    }

    //已录用的角色由正式队伍接管。
    private void ClearPreviews()
    {
        foreach (var pawn in previewPawns)
            if (!roster.Contains(pawn)) RoadActors.DisposePawn(pawn);
        previewPawns.Clear();
    }

    //同一种族的不同候选按招募身份区分。
    internal RoadRecruitDef RecruitFor(Pawn pawn) => recruitOrigins.TryGetValue(pawn.ThingID, out var record)
        ? DefDatabase<RoadRecruitDef>.GetNamedSilentFail(record.Split('|')[0]) : null;

    //供档案页和队伍栏显示。
    internal string RecruitLabel(Pawn pawn)
    {
        var def = RecruitFor(pawn);
        if (def == null) return null;
        string state = pawn.Dead ? (" " + RoadText.Get("Ningsha_Recruit_Recruits_02")) : "";
        return def.tier + " · " + RoadText.Get(recruitOrigins[pawn.ThingID].Split('|')[1]) + state;
    }

    //清场后原位复苏原角色，缺失尸体时在入口附近重新集结。
    private void ReviveEchoes()
    {
        foreach (var pawn in roster.Skip(1).Where(p => p.Dead).ToArray())
        {
            if (RecruitFor(pawn)?.reviveOnClear == true &&
                ResurrectionUtility.TryResurrect(pawn, new ResurrectionParams { dontSpawn = true, noLord = true }))
            {
                if (Find.WorldPawns.Contains(pawn)) Find.WorldPawns.RemovePawn(pawn);
                if (pawn.holdingOwner != reserve && !reserve.TryAddOrTransfer(pawn, false))
                    throw new System.InvalidOperationException("无法收回复苏残影：" + pawn.LabelShort);
                RoadActors.RestoreCondition(pawn);
                continue;
            }
            roster.Remove(pawn);
            RoadActors.DisposePawn(pawn);
        }
    }
}
