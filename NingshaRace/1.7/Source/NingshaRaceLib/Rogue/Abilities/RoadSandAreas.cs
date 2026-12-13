using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;

namespace NingshaRaceLib.Rogue;

//流沙区域按地图保存，在离开覆盖范围时结算一次离场伤害。
public sealed class RoadSandAreas : MapComponent
{
    private HashSet<Fire> containedFires = new();

    //只标记本次吐息实际点燃的火，保留地图原有火势。
    internal void Ignite(IntVec3 cell, Pawn caster, float size, bool allowSpread)
    {
        if (cell.ContainsStaticFire(map) || !FireUtility.TryStartFireIn(cell, map, size, caster) || allowSpread) return;
        var fire = cell.GetFirstThing(map, ThingDefOf.Fire) as Fire;
        if (fire != null) containedFires.Add(fire);
    }

    //蔓延请求只校验本地图的火。
    internal bool Contained(Fire fire) => containedFires.Contains(fire);

    private List<RoadSandPatch> zones = new();
    private Dictionary<Pawn, AbilityDef> inside = new(), next = new();
    private List<Pawn> savedPawns;
    private List<AbilityDef> savedArts;
    //未施放时不遍历地图。
    public RoadSandAreas(Map map) : base(map) { }

    //记录施放来源，允许多本技能书各自定义不同流沙范围。
    internal void Add(IntVec3 cell, AbilityDef ability, CompProperties_RoadArt data)
    {
        zones.Add(new RoadSandPatch { center = cell, expires = Find.TickManager.TicksGame + data.durationTicks, ability = ability, data = data });
        MapComponentTick();
    }

    //重叠时沿用先进入的有效区域。切换区域不触发离场伤害。
    public override void MapComponentTick()
    {
        if (containedFires.Count > 0 && Find.TickManager.TicksGame % 250 == 0)
            containedFires.RemoveWhere(f => f == null || !f.Spawned);
        if (zones.Count == 0 && inside.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        next.Clear();
        foreach (var zone in zones)
        {
            if (zone.expires <= now) continue;
            foreach (var cell in zone.Bounds.ClipInsideMap(map))
                foreach (var thing in cell.GetThingList(map))
                    if (thing is Pawn p && !p.Dead && (!p.Flying || zone.data.affectFlying)) next.TryAdd(p, zone.ability);
        }
        foreach (var pair in inside)
        {
            var pawn = pair.Key;
            if (pawn == null || pair.Value == null || next.GetValueOrDefault(pawn) == pair.Value) continue;
            var data = RoadSandPatch.Settings(pair.Value);
            if (data == null) continue;
            var slow = pawn.health.hediffSet.GetFirstHediffOfDef(data.effect);
            if (slow != null) pawn.health.RemoveHediff(slow);
            if (data.damage <= 0 || pawn.Map != map || pawn.Dead || next.ContainsKey(pawn)) continue;
            if (!zones.Any(z => z.ability == pair.Value && z.expires <= now && z.Bounds.Contains(pawn.Position)))
                pawn.TakeDamage(new DamageInfo(data.damageDef, data.damage));
        }
        foreach (var pair in next)
            if (inside.GetValueOrDefault(pair.Key) != pair.Value)
                Hediff_RoadEffect.Give(pair.Key, RoadSandPatch.Settings(pair.Value).effect);
        (inside, next) = (next, inside);
        zones.RemoveAll(z => z.expires <= now);
    }

    //在读档后继续使用原有到期刻。
    public override void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) containedFires.RemoveWhere(f => !f.Spawned);
        Scribe_Collections.Look(ref containedFires, "roadContainedFires", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) containedFires ??= new();
        Scribe_Collections.Look(ref zones, "roadSand", LookMode.Deep);
        Scribe_Collections.Look(ref inside, "roadInside", LookMode.Reference, LookMode.Def, ref savedPawns, ref savedArts);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            zones ??= new();
            inside ??= new();
            zones.RemoveAll(z => z.data == null);
        }
    }
}

//场地的最小持久化数据。
public sealed class RoadSandPatch : IExposable
{
    public IntVec3 center;
    public int expires;
    public AbilityDef ability;
    internal CompProperties_RoadArt data;
    internal CellRect Bounds => CellRect.CenteredOn(center, (int)data.radius);

    //仅在读档或进出区域时解析定义，区域内逐刻判定直接读已绑定的属性。
    internal static CompProperties_RoadArt Settings(AbilityDef skill) =>
        skill.comps.OfType<CompProperties_RoadArt>().FirstOrDefault(c => c.art == RoadArtKind.Quicksand);

    //读入技能后立即绑定配置，避免地图先于子对象完成读档。
    public void ExposeData()
    {
        Scribe_Values.Look(ref center, "center");
        Scribe_Values.Look(ref expires, "expires");
        Scribe_Defs.Look(ref ability, "ability");
        if (Scribe.mode == LoadSaveMode.LoadingVars && ability != null) data = Settings(ability);
    }
}
