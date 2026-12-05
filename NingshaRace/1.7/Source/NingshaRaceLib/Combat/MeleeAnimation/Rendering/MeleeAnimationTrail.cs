using System;
using System.Collections.Generic;
using NingshaRaceLib.Zhenni.VFX;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Combat.MeleeAnimation
{
    //根据真实刃段轨迹生成多层立体紫焰刀光、墨焰底衬、外延剑气与高速火屑。
    internal sealed class MeleeAnimationTrail : IDisposable
    {
        private Buffer world, previousWorld, preview;
        private readonly MeleeAnimationPlayback fading = new MeleeAnimationPlayback();

        //接下一招时保留上一招已经飞出的火屑，用两个缓冲交替复用。
        internal void PreserveTail(MeleeAnimationPlayback play)
        {
            if (!play.Active || world == null) return;
            fading.CopyVisualFrom(play);
            Buffer spare = previousWorld; previousWorld = world; world = spare;
        }

        //地图与相机预览各有一份网格，避免即时预览覆写已经提交的地图请求。
        internal void Draw(CompMeleeAnimation owner, PawnDrawParms parms, Matrix4x4 basis,
            Matrix4x4 blade, MeleeAnimationPlayback playback)
        {
            if (!playback.Active) return;
            if (!parms.DrawNow && previousWorld != null && fading.Move != null)
            {
                fading.Advance(Find.TickManager.TicksGame / 60f);
                if (fading.Active) previousWorld.Draw(owner, parms, previousWorld.Basis, previousWorld.Blade, fading);
            }
            Buffer buffer;
            if (parms.DrawNow) buffer = preview ?? (preview = new Buffer());
            else buffer = world ?? (world = new Buffer());
            buffer.Draw(owner, parms, basis, blade, playback);
        }

        //关闭编辑器只释放预览资源，地图上的动作仍正常完成。
        internal void DisposePreview() { preview?.Dispose(); preview = null; }

        //离图或销毁时释放这个 Pawn 拥有的全部网格。
        public void Dispose()
        { DisposePreview(); world?.Dispose(); previousWorld?.Dispose(); world = null; previousWorld = null; fading.Clear(); }

        //判断招式属于重劈（重斧/重斩）或突刺（连刺），供刀光外延与打击编排共用。
        internal static bool IsHeavyMove(MeleeAnimationMove move)
            => move.trailWidth >= 1.18f || move.id != null && (move.id.IndexOf("Cleave", StringComparison.OrdinalIgnoreCase) >= 0
                || move.id.IndexOf("Sweep", StringComparison.OrdinalIgnoreCase) >= 0
                || move.id.IndexOf("Chop", StringComparison.OrdinalIgnoreCase) >= 0);

        internal static bool IsThrustMove(MeleeAnimationMove move)
            => move.strikeCount > 1 || move.id != null && move.id.IndexOf("Thrust", StringComparison.OrdinalIgnoreCase) >= 0;

        //三层刀光与火屑共用动态网格，单次提交至 RimUnity Layer 28 线性 HDR 辉光层。
        private sealed class Buffer : IDisposable
        {
            private readonly Mesh mesh = new Mesh { name = "近战立体分层刀光", hideFlags = HideFlags.HideAndDontSave };
            private readonly List<Vector3> vertices = new List<Vector3>(1200);
            private readonly List<Vector2> uv = new List<Vector2>(1200);
            private readonly List<Color> colors = new List<Color>(1200);
            private readonly List<int> triangles = new List<int>(1800);
            private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
            private readonly MaterialPropertyBlock flashProperties = new MaterialPropertyBlock();
            private readonly MaterialPropertyBlock vfxBlock = new MaterialPropertyBlock();
            private ZhenniShardBurst previewShards;
            private Vector3 anchor;
            internal Matrix4x4 Basis, Blade;

            internal Buffer()
            {
                mesh.MarkDynamic();
            }

            //44 段高密度采样生成墨焰底衬、立体主月牙与外延剑气三层丝带，配合火屑与蓄力铭文闪光。
            internal void Draw(CompMeleeAnimation owner, PawnDrawParms parms, Matrix4x4 basis,
                Matrix4x4 blade, MeleeAnimationPlayback play)
            {
                vertices.Clear(); uv.Clear(); colors.Clear(); triangles.Clear();
                Basis = basis; Blade = blade;
                anchor = basis.GetColumn(3);
                MeleeAnimationMove move = play.Move;
                bool heavy = IsHeavyMove(move);
                const int samples = 44;

                //1. 深渊墨焰底衬弧（略宽、略沉于下层，UV.x 4..5，强反差压暗沙地）。
                AppendRibbonLayer(owner.RenderDefinition, basis, blade, play, samples,
                    innerScale: 1.18f, outerReach: heavy ? 1.24f : 1.14f, altitudeOffset: -0.008f,
                    uvOffset: 4f, intensityScale: 1.0f, alphaPower: 1.35f);

                //2. 主斩击立体能量月牙（刃尖微抬拱脊、略微超出钢刃，UV.x 2..3）。
                AppendRibbonLayer(owner.RenderDefinition, basis, blade, play, samples,
                    innerScale: 1.02f, outerReach: heavy ? 1.20f : 1.12f, altitudeOffset: 0.004f,
                    uvOffset: 2f, intensityScale: move.trailIntensity * (heavy ? 1.22f : 1.12f), alphaPower: 1.45f);

                //3. 外延剑气/斧气速度丝弧（延伸出刃尖的电弧与气浪，UV.x 6..7）。
                AppendRibbonLayer(owner.RenderDefinition, basis, blade, play, samples,
                    innerScale: 0.42f, outerReach: heavy ? 1.44f : 1.30f, altitudeOffset: 0.011f,
                    uvOffset: 6f, intensityScale: move.trailIntensity * (heavy ? 1.35f : 1.15f), alphaPower: 1.85f);

                Sparks(owner.RenderDefinition, basis, blade, play, heavy);
                Charge(owner, parms, basis, blade, play);

                if (vertices.Count > 0)
                {
                    mesh.Clear(); mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetColors(colors);
                    mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
                    Material material = MeleeAnimationResources.Apply(move, play.VisualTime * move.effectSpeed, parms.tint, properties, parms.DrawNow);
                    Matrix4x4 matrix = Matrix4x4.Translate(anchor);
                    MeleeAnimationResources.DrawBloom(mesh, matrix, material, parms.DrawNow, properties);
                    properties.Clear();
                }

                //编辑器预览在真实接触时刻同步回放 3D 命中打击爆发，便于逐帧校准打击感。
                if (parms.DrawNow) DrawPreviewImpacts(owner.RenderDefinition, parms, basis, blade, play, heavy);
            }

            //沿真实武器运动轨构造单层连续丝带；外刃略微抬升形成俯视 3D 弧拱。
            private void AppendRibbonLayer(
                MeleeAnimationDef def, Matrix4x4 basis, Matrix4x4 blade, MeleeAnimationPlayback play, int samples,
                float innerScale, float outerReach, float altitudeOffset, float uvOffset, float intensityScale, float alphaPower)
            {
                MeleeAnimationMove move = play.Move;
                for (int i = 0; i < samples; i++)
                {
                    float a = play.VisualTime - move.trailLifetime + move.trailLifetime * i / samples;
                    float b = play.VisualTime - move.trailLifetime + move.trailLifetime * (i + 1) / samples;
                    if (b <= 0f || a > play.Duration) continue;
                    a = Mathf.Max(0f, a);
                    Segment(def, basis, blade, play, a, innerScale, outerReach, altitudeOffset, alphaPower,
                        out Vector3 a0, out Vector3 a1, out float alphaA);
                    Segment(def, basis, blade, play, b, innerScale, outerReach, altitudeOffset, alphaPower,
                        out Vector3 b0, out Vector3 b1, out float alphaB);
                    if (alphaA <= 0.001f && alphaB <= 0.001f) continue;

                    Color ca = Color.white * intensityScale, cb = ca;
                    ca.a = alphaA; cb.a = alphaB;
                    float va = a / play.Duration, vb = b / play.Duration;
                    Quad(a0, a1, b1, b0,
                        new Vector2(uvOffset, va), new Vector2(uvOffset + 1f, va),
                        new Vector2(uvOffset + 1f, vb), new Vector2(uvOffset, vb), ca, cb);
                }
            }

            //蓄力预警：保留高辨识度星芒并叠加聚能震尼几何铭文环与 HDR Layer 28 辉光。
            private void Charge(CompMeleeAnimation owner, PawnDrawParms parms, Matrix4x4 basis,
                Matrix4x4 blade, MeleeAnimationPlayback play)
            {
                MeleeAnimationMove move = play.Move;
                if (move.chargeIntensity <= 0f || move.chargeFlash <= 0f) return;
                float time = play.VisualTime, ready = move.chargeReady * play.Duration;
                float flashDuration = Mathf.Min(0.40f, (move.contact - move.chargeReady) * play.Duration);
                if (time <= ready || time >= ready + flashDuration) return;
                float progress = (time - ready) / flashDuration;
                float flash = Mathf.SmoothStep(0f, 1f, progress / 0.12f)
                    * (1f - Mathf.SmoothStep(0f, 1f, (progress - 0.36f) / 0.64f));

                MeleeAnimationDef def = owner.RenderDefinition;
                Matrix4x4 weapon = MeleeAnimationTransform.Weapon(basis, play, def, blade, play.MotionTime) * blade;
                Vector3 root = weapon.MultiplyPoint3x4(MeleeAnimationTransform.Uv(def.bladeStart));
                Vector3 tip = weapon.MultiplyPoint3x4(MeleeAnimationTransform.Uv(def.bladeEnd));
                Vector3 focus = Vector3.Lerp(root, tip, 0.60f);
                float bladeLen = (tip - root).magnitude;

                //1. 向刃口急速收束的震尼几何铭文聚能环。
                float haloScale = bladeLen * move.chargeScale * Mathf.Lerp(1.65f, 0.52f, ZhenniVfxChoreography.EaseOutCubic(progress));
                Matrix4x4 haloMat = Matrix4x4.TRS(focus + Vector3.up * 0.02f, Quaternion.AngleAxis(-progress * 95f, Vector3.up),
                    new Vector3(haloScale, 1f, haloScale));
                ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.GroundDisc, haloMat, 4, move.color * parms.tint,
                    new Color(0.55f, 0.85f, 1f, 1f) * parms.tint, time, 1f - progress * 0.65f,
                    move.chargeIntensity * 1.45f * flash, 0.65f, play.Sequence * 3.7f, vfxBlock, parms.DrawNow);

                //2. 耀白尖芒主预警闪光（送入 Layer 28 线性 HDR Bloom）。
                float size = bladeLen * move.chargeScale * 2.85f * Mathf.Lerp(0.80f, 1.08f, flash);
                Color color = new Color(move.color.r / 0.59f, move.color.g / 0.12f, move.color.b, move.color.a) * parms.tint;
                float brightness = 1.25f + move.chargeFlash * 0.85f;
                color.r *= brightness; color.g *= brightness; color.b *= brightness;
                color.a *= flash * Mathf.Clamp01(move.chargeIntensity * move.chargeFlash * 0.88f);
                Material material = MeleeAnimationResources.Flash(color, flashProperties, parms.DrawNow);
                Matrix4x4 matrix = Matrix4x4.TRS(focus + Vector3.up * 0.04f, Quaternion.identity, new Vector3(size, 1f, size));
                MeleeAnimationResources.DrawBloom(MeshPool.plane10, matrix, material, parms.DrawNow, flashProperties);
                flashProperties.Clear();
            }

            //编辑器即时预览时在接触点回放 3D 命中打击与碎晶喷射。
            private void DrawPreviewImpacts(MeleeAnimationDef def, PawnDrawParms parms, Matrix4x4 basis,
                Matrix4x4 blade, MeleeAnimationPlayback play, bool heavy)
            {
                MeleeAnimationMove move = play.Move;
                bool thrust = IsThrustMove(move);
                float impactDur = heavy ? 0.68f : 0.44f;
                for (int strike = 0; strike < move.strikeCount; strike++)
                {
                    float contactTime = move.ContactAt(strike) * play.Duration;
                    float age = play.VisualTime - contactTime;
                    if (age < 0f || age >= impactDur) continue;

                    Segment(def, basis, blade, play, contactTime, 1f, 1.08f, 0f, 1f, out Vector3 root, out Vector3 tip, out _);
                    Segment(def, basis, blade, play, Mathf.Max(0f, contactTime - 0.015f), 1f, 1.08f, 0f, 1f, out _, out Vector3 prevTip, out _);
                    Vector3 vel = (tip - prevTip); vel.y = 0f;
                    float angle = vel.sqrMagnitude > 0.00001f ? Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg : play.AimAngle;
                    Vector3 hitPos = Vector3.Lerp(root, tip, 0.82f);
                    previewShards ??= new ZhenniShardBurst();
                    ZhenniVfxChoreography.DrawMeleeImpact(hitPos, angle, move.color * parms.tint, heavy, thrust,
                        age, impactDur, play.Sequence * 3.1f + strike * 7.3f, play.VisualTime, vfxBlock, immediate: true, shards: previewShards);
                }
            }

            //采样实际刀刃端点与外延气浪端点，并沿外刃赋予轻微立体拱起。
            private static void Segment(MeleeAnimationDef def, Matrix4x4 basis, Matrix4x4 blade,
                MeleeAnimationPlayback play, float visualTime, float innerScale, float outerReach, float altitudeOffset,
                float alphaPower, out Vector3 start, out Vector3 end, out float alpha)
            {
                float motion = Mathf.Clamp(visualTime, 0f, play.Duration);
                Matrix4x4 matrix = MeleeAnimationTransform.Weapon(basis, play, def, blade, motion) * blade;
                Vector3 tip = MeleeAnimationTransform.Uv(def.bladeEnd);
                Vector3 root = MeleeAnimationTransform.Uv(def.bladeStart);
                start = matrix.MultiplyPoint3x4(Vector3.LerpUnclamped(tip, root, play.Move.trailWidth * innerScale));
                end = matrix.MultiplyPoint3x4(Vector3.LerpUnclamped(root, tip, outerReach));
                start.y += altitudeOffset;
                end.y += altitudeOffset + 0.006f;
                float age = Mathf.Clamp01((play.VisualTime - visualTime) / play.Move.trailLifetime);
                alpha = play.Direction.Evaluate(motion / play.Duration).Trail * Mathf.Pow(1f - age, alphaPower);
            }

            //高速流星火屑从斩击刃尖甩离，重击与连刺加强爆发密度与拖尾速度感。
            private void Sparks(MeleeAnimationDef def, Matrix4x4 basis, Matrix4x4 blade, MeleeAnimationPlayback play, bool heavy)
            {
                MeleeAnimationMove move = play.Move;
                int total = Mathf.Max(move.sparks, heavy ? 24 : 18);
                for (int i = 0; i < total; i++)
                {
                    float seed = i * 2.399963f + play.Sequence * 1.731f;
                    int strike = i % move.strikeCount;
                    int count = (total - 1 - strike) / move.strikeCount + 1;
                    float contact = move.ContactAt(strike);
                    float before = move.strikeCount > 1 ? 0.025f : 0.11f, after = move.strikeCount > 1 ? 0.03f : 0.14f;
                    float birth = Mathf.Lerp(Mathf.Max(0f, contact - before), contact + after,
                        (i / move.strikeCount + 0.5f) / count) * play.Duration;
                    float age = play.VisualTime - birth;
                    if (age < 0f || age > move.sparkLifetime) continue;

                    Segment(def, basis, blade, play, birth, 1f, 1.1f, 0.015f, 1f, out Vector3 root, out Vector3 tip, out _);
                    Segment(def, basis, blade, play, Mathf.Max(0f, birth - 0.012f), 1f, 1.1f, 0.015f, 1f, out _, out Vector3 previous, out _);
                    Vector3 direction = tip - previous; direction.y = 0f;
                    if (direction.sqrMagnitude < 0.000001f) direction = tip - root;
                    direction.Normalize();
                    Vector3 side = new Vector3(-direction.z, 0f, direction.x);

                    float life = age / move.sparkLifetime;
                    float drag = age * (1f - 0.35f * life);
                    float speedMul = heavy ? 2.2f : 1.75f;
                    Vector3 center = Vector3.Lerp(root, tip, 0.45f + 0.65f * Mathf.Abs(Mathf.Sin(seed)))
                        + direction * (move.sparkSpeed * speedMul * drag * (0.65f + 0.65f * Mathf.Cos(seed)))
                        + side * ((Mathf.Sin(age * 14f * move.effectSpeed + seed) - Mathf.Sin(seed)) * move.sparkSpeed * drag * 0.42f)
                        + Vector3.forward * (age * age * 0.16f * move.effectSpeed)
                        + Vector3.up * 0.02f;

                    float size = move.sparkSize * (heavy ? 1.55f : 1.35f) * (0.7f + 0.75f * Mathf.Abs(Mathf.Sin(seed * 3f))) * (1f - life * 0.5f);
                    Vector3 tail = direction * (size * Mathf.Lerp(3.6f, 1.8f, life));
                    Vector3 width = side * (size * 0.62f);
                    Color c = Color.white * Mathf.Lerp(1.65f, 0.75f, life) * (0.85f + 0.65f * Mathf.Abs(Mathf.Sin(seed)));
                    c.a = Mathf.Clamp01(age / 0.028f) * Mathf.Pow(1f - life, 1.25f);
                    Quad(center - tail - width, center - tail + width, center + tail + width, center + tail - width,
                        new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), c, c);
                }
            }

            //写入独立四边形，多层刀光与火屑通过 UV.x 区间选择 Shader 着色分支。
            private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color first, Color last)
            {
                int n = vertices.Count;
                vertices.Add(a - anchor); vertices.Add(b - anchor); vertices.Add(c - anchor); vertices.Add(d - anchor);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                colors.Add(first); colors.Add(first); colors.Add(last); colors.Add(last);
                triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2);
                triangles.Add(n); triangles.Add(n + 2); triangles.Add(n + 3);
            }

            public void Dispose()
            {
                UnityEngine.Object.Destroy(mesh);
                previewShards?.Dispose();
                previewShards = null;
            }
        }
    }
}
