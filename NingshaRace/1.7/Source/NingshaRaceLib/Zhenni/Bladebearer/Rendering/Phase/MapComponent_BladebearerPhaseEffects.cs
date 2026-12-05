using System.Collections.Generic;
using NingshaRaceLib.Zhenni.VFX;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Zhenni.Bladebearer
{
    //地图持有瞬移与死亡的轮廓残影、空间裂隙、冲击环与高速碎晶，死亡和离图不截断表现。
    public sealed class MapComponent_BladebearerPhaseEffects : MapComponent
    {
        private readonly List<Effect> effects = new List<Effect>();
        private readonly MaterialPropertyBlock vfxBlock = new MaterialPropertyBlock();
        private ZhenniShardBurst shards;
        private int sequence;

        //同一地图的有限寿命效果统一绘制和回收。
        private sealed class Effect
        {
            internal List<BladebearerPhaseSnapshot.Layer> Layers;
            internal Vector3 Origin;
            internal float Started, Duration, Lifetime, Seed;
            internal bool Assemble, Death;
        }

        //由 RimWorld 为地图创建组件。
        public MapComponent_BladebearerPhaseEffects(Map map) : base(map) { }

        //离开位置或死亡后，把完整轮廓逐渐剥离成紫焰火屑并撕开空间裂隙。
        internal void Dissolve(CompBladebearerPhaseStep owner, Vector3 origin, float duration, bool death)
        {
            var layers = owner.Snapshot.Capture(origin);
            if (layers.Count == 0) return;
            effects.Add(new Effect
            {
                Layers = layers,
                Origin = origin,
                Started = Find.TickManager.TicksGame / 60f,
                Duration = duration,
                Lifetime = death ? 1.5f : 0.95f,
                Seed = (++sequence * 2.137f) % 97f,
                Death = death
            });
        }

        //以落点实际朝向的部件矩阵聚拢火屑，并伴随落点空间裂隙与扩张冲击环。
        internal void Aggregate(CompBladebearerPhaseStep owner, int started)
        {
            var layers = owner.Snapshot.Capture(owner.Snapshot.Origin);
            if (layers.Count == 0) return;
            effects.Add(new Effect
            {
                Layers = layers,
                Origin = owner.Snapshot.Origin,
                Started = started / 60f,
                Duration = owner.Props.arrivalTicks / 60f,
                Lifetime = 0.25f,
                Seed = (++sequence * 2.137f) % 97f,
                Assemble = true
            });
        }

        //游戏暂停时不推进，过期后释放快照引用；网格和材质由资源类共用。
        public override void MapComponentTick()
        {
            float now = Find.TickManager.TicksGame / 60f;
            for (int i = effects.Count - 1; i >= 0; i--)
                if (now - effects[i].Started > effects[i].Duration + effects[i].Lifetime) effects.RemoveAt(i);
        }

        //透明轮廓保留实体深度裁剪，叠绘空间裂隙、冲击环与旋涡碎晶。
        public override void MapComponentDraw()
        {
            if (map != Find.CurrentMap || effects.Count == 0) return;
            float now = Find.TickManager.TicksGame / 60f;
            shards ??= new ZhenniShardBurst();
            foreach (Effect effect in effects)
            {
                float age = now - effect.Started;
                IntVec3 cell = effect.Origin.ToIntVec3();
                if (cell.InBounds(map) && !cell.Fogged(map))
                {
                    ZhenniVfxChoreography.DrawPhaseRift(effect.Origin, effect.Assemble, effect.Death,
                        age, effect.Duration, effect.Seed, now, vfxBlock, immediate: false);
                    if (!effect.Assemble)
                    {
                        float burstDur = effect.Death ? 0.95f : 0.52f;
                        shards.DrawBurst(effect.Origin, 0f, 360f, effect.Death ? 32 : 18,
                            effect.Death ? 1.55f : 0.98f, age, burstDur, Mathf.RoundToInt(effect.Seed * 521f),
                            new Color(0.62f, 0.14f, 1f, 1f), new Color(0.55f, 0.86f, 1f, 1f), immediate: false);
                    }
                }

                foreach (BladebearerPhaseSnapshot.Layer layer in effect.Layers)
                {
                    var block = layer.Properties;
                    BladebearerShaderParameters.Apply(layer.Part, layer.Time + age * 0.35f, layer.Tint, block, null);
                    float dissolve = Mathf.Lerp(layer.Dissolve, 1, Mathf.Clamp01(age / effect.Duration));
                    if (!effect.Assemble && age < effect.Duration)
                    {
                        BladebearerShaderParameters.ApplyPhase(dissolve, block);
                        if (layer.Part.writeDepth) Graphics.DrawMesh(BladebearerResources.Mesh, layer.Matrix,
                            BladebearerResources.Material(layer.Part, true, false), 0, null, 0, block);
#if RW_1_7
                        BladebearerRimUnityBloom.Draw(BladebearerResources.Mesh, layer.Matrix,
                            BladebearerResources.PhaseColor, layer.Part.HasBloom, false, block);
#else
                        Graphics.DrawMesh(BladebearerResources.Mesh, layer.Matrix,
                            BladebearerResources.PhaseColor, 0, null, 0, block);
                        BladebearerBloomSources.Record(map, layer.Part, BladebearerResources.Mesh,
                            layer.Matrix, layer.Tint, layer.Time + age * 0.35f, dissolve);
#endif
                    }
                    if (effect.Assemble && age > effect.Duration) continue;
                    block.SetFloat("_PhaseAge", age); block.SetFloat("_PhaseDuration", effect.Duration);
                    block.SetFloat("_PhaseLifetime", effect.Lifetime); block.SetFloat("_PhaseAssemble", effect.Assemble ? 1 : 0);
                    block.SetFloat("_PhaseInitial", layer.Dissolve);
#if RW_1_7
                    BladebearerRimUnityBloom.Draw(BladebearerPhaseResources.Embers, layer.Matrix,
                        BladebearerPhaseResources.EmberMaterial, true, false, block);
#else
                    Graphics.DrawMesh(BladebearerPhaseResources.Embers, layer.Matrix,
                        BladebearerPhaseResources.EmberMaterial, 0, null, 0, block);
#endif
                }
            }
        }

        //地图卸载时不残留角色或动态网格引用。
        public override void MapRemoved()
        {
            effects.Clear();
            shards?.Dispose();
            shards = null;
        }
    }
}
