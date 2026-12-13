using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//原人、潜入者、祭坛和书籍在同一套定义间引用。
[DefOf]
public static class RoadActorDefs
{
    public static RoadRulesDef NingshaRoad_DefaultRules;
    public static MapGeneratorDef NingshaRoad_Battlefield;
    public static HediffDef NingshaRoad_DiverSoul;
    public static HediffDef NingshaRoad_OriginalDiving;
    public static HediffDef NingshaRoad_ReviveProtection;
    public static JobDef NingshaRoad_OperateAltar;
    public static JobDef NingshaRoad_CollectPayout;
    public static ResearchProjectDef NingshaRoad_IntoHistory;
    public static StatDef NingshaRoad_CanEnter;
    public static StatDef NingshaRoad_CanExport;
    public static StatDef NingshaRoad_ExportValue;

    //让原版在读取 DefOf 时检查初始化顺序。
    static RoadActorDefs() => DefOfHelper.EnsureInitializedInCtor(typeof(RoadActorDefs));
}
