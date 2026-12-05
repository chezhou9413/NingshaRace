using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//通过定义名绑定局内实物，所有收支都落在同一份背包上。
[DefOf]
public static class RoadItems
{
    public static ThingDef NingshaRoad_Soul, NingshaRoad_Ash, NingshaRoad_Reason, NingshaRoad_Echo, NingshaRoad_RecruitScroll;
    public static HediffDef NingshaRoad_Studied;
    public static ThingDef Soul => NingshaRoad_Soul;
    public static ThingDef Ash => NingshaRoad_Ash;
    public static ThingDef Reason => NingshaRoad_Reason;
    public static ThingDef Echo => NingshaRoad_Echo;
    public static ThingDef Scroll => NingshaRoad_RecruitScroll;

    //遵循原版定义初始化顺序。
    static RoadItems() => DefOfHelper.EnsureInitializedInCtor(typeof(RoadItems));
}
