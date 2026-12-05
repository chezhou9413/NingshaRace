using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Zhenni.VFX;

//管理地图上独立的震尼一次性 3D 特效（近战命中爆发、弓口音爆、瞬移空间裂隙与跃迁残影）。
public sealed class MapComponent_ZhenniVfx : MapComponent
{
    private enum EffectKind { MeleeImpact, BowMuzzle, PhaseDash }

    private struct Entry
    {
        internal EffectKind Kind;
        internal Vector3 Origin;
        internal Vector3 Target;
        internal Quaternion Rotation;
        internal Color Color;
        internal float Started;
        internal float Duration;
        internal float Angle;
        internal float Seed;
        internal bool FlagA;
        internal bool FlagB;
    }

    private readonly List<Entry> entries = new(32);
    private readonly MaterialPropertyBlock block = new();
    private ZhenniShardBurst shards;
    private int sequence;

    public MapComponent_ZhenniVfx(Map map) : base(map) { }

    //近战招式命中目标时提交立体打击特效与碎晶喷射。
    internal void SpawnMeleeImpact(Vector3 position, float swingAngleDeg, Color color, bool heavy, bool thrust)
    {
        entries.Add(new Entry
        {
            Kind = EffectKind.MeleeImpact,
            Origin = position,
            Color = color,
            Started = Find.TickManager.TicksGame / 60f,
            Duration = heavy ? 0.68f : 0.44f,
            Angle = swingAngleDeg,
            Seed = (++sequence * 1.731f) % 97f,
            FlagA = heavy,
            FlagB = thrust
        });
    }

    //挽弓者离弦瞬间在弓口生成立体音爆锥与冲击环。
    internal void SpawnBowMuzzle(Vector3 position, Quaternion rotation, Color color, bool empowered)
    {
        entries.Add(new Entry
        {
            Kind = EffectKind.BowMuzzle,
            Origin = position,
            Rotation = rotation,
            Color = color,
            Started = Find.TickManager.TicksGame / 60f,
            Duration = empowered ? 0.40f : 0.26f,
            Seed = (++sequence * 2.173f) % 97f,
            FlagA = empowered
        });
    }

    //瞬移追敌时在起止位置间撕开短暂的虚空跃迁光束。
    internal void SpawnPhaseDash(Vector3 from, Vector3 to)
    {
        entries.Add(new Entry
        {
            Kind = EffectKind.PhaseDash,
            Origin = from,
            Target = to,
            Started = Find.TickManager.TicksGame / 60f,
            Duration = 0.30f,
            Seed = (++sequence * 3.119f) % 97f
        });
    }

    public override void MapComponentTick()
    {
        if (entries.Count == 0) return;
        float now = Find.TickManager.TicksGame / 60f;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            if (now - entries[i].Started >= entries[i].Duration)
                entries.RemoveAt(i);
        }
    }

    public override void MapComponentDraw()
    {
        if (map != Find.CurrentMap || entries.Count == 0) return;
        float now = Find.TickManager.TicksGame / 60f;
        shards ??= new ZhenniShardBurst();

        for (int i = 0; i < entries.Count; i++)
        {
            Entry e = entries[i];
            float age = now - e.Started;
            if (age < 0f || age >= e.Duration) continue;
            if (!Visible(e.Origin) && (e.Kind != EffectKind.PhaseDash || !Visible(e.Target))) continue;

            switch (e.Kind)
            {
                case EffectKind.MeleeImpact:
                    ZhenniVfxChoreography.DrawMeleeImpact(e.Origin, e.Angle, e.Color, e.FlagA, e.FlagB,
                        age, e.Duration, e.Seed, now, block, immediate: false, shards: shards);
                    break;
                case EffectKind.BowMuzzle:
                    ZhenniVfxChoreography.DrawBowMuzzleBlast(e.Origin, e.Rotation, e.Color, e.FlagA,
                        age, e.Duration, e.Seed, now, block, immediate: false);
                    break;
                case EffectKind.PhaseDash:
                    ZhenniVfxChoreography.DrawPhaseDash(e.Origin, e.Target, age, e.Duration,
                        e.Seed, now, block, immediate: false);
                    break;
            }
        }
    }

    private bool Visible(Vector3 pos)
    {
        IntVec3 cell = pos.ToIntVec3();
        return cell.InBounds(map) && !cell.Fogged(map);
    }

    public override void MapRemoved()
    {
        entries.Clear();
        shards?.Dispose();
        shards = null;
    }
}
