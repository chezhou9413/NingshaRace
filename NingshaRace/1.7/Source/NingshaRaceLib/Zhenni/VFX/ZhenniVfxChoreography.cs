using UnityEngine;

namespace NingshaRaceLib.Zhenni.VFX;

//编排震尼全系列的商业级 3D 多层特效节奏（近战打击、弓口音爆、箭矢与强化大爆裂、瞬移裂隙）。
internal static class ZhenniVfxChoreography
{
    private static readonly Color AstralCyan = new(0.45f, 0.86f, 1.0f, 1f);
    private static readonly Color LavenderHot = new(0.86f, 0.54f, 1.0f, 1f);

    //近战命中爆发：十字顿挫闪光 + 立体冲击环 +（突刺音爆锥 / 重斧尖刺冠与虚空地裂）。
    internal static void DrawMeleeImpact(
        Vector3 position,
        float swingAngleDeg,
        Color primary,
        bool heavy,
        bool thrust,
        float age,
        float duration,
        float seed,
        float effectTime,
        MaterialPropertyBlock block,
        bool immediate,
        ZhenniShardBurst shards = null)
    {
        if (age < 0f || age >= duration) return;
        float t = age / duration;
        Color secondary = heavy || thrust ? AstralCyan : LavenderHot;
        float baseScale = heavy ? 1.55f : 0.96f;
        Quaternion orient = Quaternion.AngleAxis(swingAngleDeg, Vector3.up);

        //1. 顿挫十字斩痕闪光（前 0.22s 快速破出锐利 X 刃，之后迅速让位于墨烟与尖刺）。
        float flashDur = heavy ? 0.22f : 0.18f;
        if (age < flashDur)
        {
            float ft = age / flashDur;
            float pop = Mathf.Lerp(0.45f, 1.32f, EaseOutQuart(ft)) * baseScale;
            Matrix4x4 m = Matrix4x4.TRS(position + Vector3.up * 0.06f, orient, new Vector3(pop * 1.18f, 1f, pop * 0.95f));
            ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.CrossSlash, m, 0, primary, secondary,
                effectTime, ft, heavy ? 1.15f : 1.0f, 0.85f, seed, block, immediate);
        }

        //2. 突刺系：沿出刺轴向前喷射 3D 立体音爆锥壳。
        if (thrust && age < 0.34f)
        {
            float ct = age / 0.34f;
            float coneLen = Mathf.Lerp(0.55f, 1.45f, EaseOutCubic(ct));
            float coneRad = Mathf.Lerp(0.42f, 0.92f, EaseOutCubic(ct));
            Vector3 forward = orient * Vector3.forward;
            Matrix4x4 m = Matrix4x4.TRS(position + forward * (0.18f + ct * 0.36f) + Vector3.up * 0.04f,
                orient, new Vector3(coneRad, coneRad, coneLen));
            ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.MachCone, m, 5, primary, secondary,
                effectTime, ct, 1.05f, 0.9f, seed + 3.1f, block, immediate);
        }

        //3. 3D 倒角主冲击波环。
        float ringDur = heavy ? 0.48f : 0.34f;
        if (age < ringDur)
        {
            float rt = age / ringDur;
            float rScale = Mathf.Lerp(0.28f, heavy ? 1.82f : 1.08f, EaseOutCubic(rt));
            Quaternion spin = Quaternion.AngleAxis(seed * 57f + rt * 28f, Vector3.up);
            Matrix4x4 m = Matrix4x4.TRS(position + Vector3.up * 0.03f, spin, new Vector3(rScale, 1f, rScale));
            ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.ShockwaveRing, m, 1, primary, secondary,
                effectTime, rt, heavy ? 1.05f : 0.95f, 0.9f, seed + 1.3f, block, immediate);
        }

        //4. 重击专属（持斧者重劈 / 拥刀者重斩）：焦黑地裂铭文 + 冲破外环的 14 枚墨边尖刺冠 + 中心紫烟小穹顶。
        if (heavy)
        {
            float groundScale = 1.45f;
            Matrix4x4 gm = Matrix4x4.TRS(position + Vector3.up * 0.008f, Quaternion.AngleAxis(seed * 41f, Vector3.up),
                new Vector3(groundScale, 1f, groundScale));
            ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.GroundDisc, gm, 4, primary, secondary,
                effectTime, t, 0.95f, 0.8f, seed + 5.7f, block, immediate);

            if (age < 0.48f)
            {
                float dt = age / 0.48f;
                float ds = Mathf.Lerp(0.24f, 0.88f, EaseOutCubic(dt));
                Matrix4x4 dm = Matrix4x4.TRS(position + Vector3.up * 0.025f, Quaternion.AngleAxis(seed * 63f + dt * 24f, Vector3.up),
                    new Vector3(ds, ds * 0.5f, ds));
                ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.PlumeDome, dm, 3, primary, secondary,
                    effectTime, dt, 1.05f, 0.85f, seed + 9.4f, block, immediate);
            }

            if (age < 0.46f)
            {
                float st = age / 0.46f;
                float spScale = Mathf.Lerp(0.36f, 1.85f, EaseOutQuart(st));
                Matrix4x4 sm = Matrix4x4.TRS(position + Vector3.up * 0.048f, orient, new Vector3(spScale, spScale * 0.85f, spScale));
                ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.BlastSpikes, sm, 2, primary, secondary,
                    effectTime, st, 1.15f, 0.85f, seed + 2.4f, block, immediate);
            }
        }

        //5. 沿打击方向扇形爆发的高速菱形灵晶与火星。
        shards?.DrawBurst(
            position,
            swingAngleDeg,
            heavy ? 240f : thrust ? 85f : 150f,
            heavy ? 26 : 14,
            heavy ? 1.45f : 0.92f,
            age,
            duration * 0.95f,
            Mathf.RoundToInt(seed * 997f),
            primary,
            secondary,
            immediate);
    }

    //挽弓者放箭瞬间弓口音爆：立体音爆锥壳 + 弓口扩张冲击环 +（强化箭额外十字闪光与二段青紫锥）。
    internal static void DrawBowMuzzleBlast(
        Vector3 position,
        Quaternion rotation,
        Color primary,
        bool empowered,
        float age,
        float duration,
        float seed,
        float effectTime,
        MaterialPropertyBlock block,
        bool immediate)
    {
        if (age < 0f || age >= duration) return;
        float t = age / duration;
        Color secondary = empowered ? AstralCyan : LavenderHot;
        Vector3 forward = rotation * Vector3.forward;

        //主音爆锥。
        float cLen = Mathf.Lerp(0.35f, empowered ? 1.38f : 0.78f, EaseOutQuart(t));
        float cRad = Mathf.Lerp(0.24f, empowered ? 0.82f : 0.48f, EaseOutCubic(t));
        Matrix4x4 coneMat = Matrix4x4.TRS(position + forward * (0.14f + t * (empowered ? 0.56f : 0.28f)) + Vector3.up * 0.04f,
            rotation, new Vector3(cRad, cRad, cLen));
        ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.MachCone, coneMat, 5, primary, secondary,
            effectTime, t, empowered ? 1.08f : 0.92f, 0.85f, seed, block, immediate);

        //弓口垂直压环。
        float ringScale = Mathf.Lerp(0.18f, empowered ? 0.88f : 0.52f, EaseOutCubic(t));
        Matrix4x4 ringMat = Matrix4x4.TRS(position + forward * 0.06f + Vector3.up * 0.03f, rotation,
            new Vector3(ringScale, 1f, ringScale * 0.50f));
        ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.ShockwaveRing, ringMat, 1, secondary, primary,
            effectTime, t, empowered ? 0.98f : 0.85f, 0.75f, seed + 4.2f, block, immediate);

        if (empowered && age < 0.16f)
        {
            float ft = age / 0.16f;
            float fs = Mathf.Lerp(0.40f, 1.12f, EaseOutQuart(ft));
            Matrix4x4 flashMat = Matrix4x4.TRS(position + Vector3.up * 0.06f, rotation, new Vector3(fs, 1f, fs));
            ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.CrossSlash, flashMat, 0, primary, secondary,
                effectTime, ft, 1.05f, 0.8f, seed + 9.1f, block, immediate);
        }
    }

    //挽弓者命中与强化爆裂箭分层 3D 爆炸编排：严格控曝光、以墨紫烟壳+放射尖刺破形+锐利电脉打造高级质感。
    internal static void DrawBowImpact(
        Vector3 position,
        float radius,
        Color primary,
        bool empowered,
        float progress,
        float intensity,
        float distortion,
        float seed,
        float effectTime,
        MaterialPropertyBlock block,
        bool immediate)
    {
        float t = Mathf.Clamp01(progress);
        Color secondary = empowered ? AstralCyan : LavenderHot;

        //1. 底层地面焦黑虚空裂纹与冷峻震尼几何铭文环。
        if (empowered)
        {
            float gs = radius * 1.18f;
            Matrix4x4 gm = Matrix4x4.TRS(position + Vector3.up * 0.01f, Quaternion.AngleAxis(seed * 23f, Vector3.up),
                new Vector3(gs, 1f, gs));
            ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.GroundDisc, gm, 4, primary, secondary,
                effectTime, t, intensity * 0.95f, distortion, seed + 6.4f, block, immediate);
        }

        //2. 3D 浮雕体积感墨紫幽焰穹顶（厚重暗墨烟壳遮挡底光，裂隙喷涌青紫电浆，彻底消除白球过曝）。
        if (t > 0.03f)
        {
            float dt = (t - 0.03f) / 0.97f;
            float ds = radius * Mathf.Lerp(0.28f, empowered ? 0.94f : 0.74f, EaseOutCubic(dt));
            float dy = radius * (empowered ? 0.50f : 0.40f) * Mathf.Lerp(0.55f, 1.05f, EaseOutCubic(dt));
            Matrix4x4 dm = Matrix4x4.TRS(position + Vector3.up * 0.025f, Quaternion.AngleAxis(seed * 71f + dt * 22f, Vector3.up),
                new Vector3(ds, dy, ds));
            ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.PlumeDome, dm, 3, primary, secondary,
                effectTime, dt, intensity * (empowered ? 1.10f : 0.95f), distortion, seed + 7.9f, block, immediate);
        }

        //3. 主 3D 立体倒角高速冲击环（冲出穹顶外围形成层次错落）。
        float ringEnd = empowered ? 0.68f : 0.72f;
        if (t < ringEnd)
        {
            float rt = t / ringEnd;
            float rs = radius * Mathf.Lerp(0.28f, empowered ? 1.38f : 1.15f, EaseOutQuart(rt));
            Matrix4x4 rm = Matrix4x4.TRS(position + Vector3.up * 0.038f, Quaternion.AngleAxis(seed * 41f - rt * 35f, Vector3.up),
                new Vector3(rs, 1f, rs));
            ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.ShockwaveRing, rm, 1, empowered ? secondary : primary, empowered ? primary : secondary,
                effectTime, rt, intensity * (empowered ? 1.05f : 0.95f), distortion, seed + 4.7f, block, immediate);
        }

        //4. 14 枚 3D 立体放射尖刺冠（显著破出穹顶与冲击环轮廓，形成锐利二次元星爆剪影）。
        float spikeEnd = empowered ? 0.64f : 0.56f;
        if (t < spikeEnd)
        {
            float st = t / spikeEnd;
            float ss = radius * Mathf.Lerp(0.38f, empowered ? 1.48f : 1.18f, EaseOutQuart(st));
            Matrix4x4 sm = Matrix4x4.TRS(position + Vector3.up * 0.055f, Quaternion.AngleAxis(seed * 53f + st * 14f, Vector3.up),
                new Vector3(ss, ss * 0.82f, ss));
            ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.BlastSpikes, sm, 2, primary, secondary,
                effectTime, st, intensity * (empowered ? 1.18f : 1.02f), distortion, seed + 2.1f, block, immediate);
        }

        //5. 瞬发顿挫十字斩闪（仅前 20% 帧凌厉闪过，随后立即露出翻涌墨烟与尖刺）。
        float flashEnd = empowered ? 0.22f : 0.28f;
        if (t < flashEnd)
        {
            float ft = t / flashEnd;
            float fs = radius * Mathf.Lerp(0.55f, empowered ? 1.52f : 1.24f, EaseOutQuart(ft));
            Quaternion rot = Quaternion.AngleAxis(seed * 37f, Vector3.up);
            Matrix4x4 m = Matrix4x4.TRS(position + Vector3.up * 0.08f, rot, new Vector3(fs, 1f, fs));
            ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.CrossSlash, m, 0, primary, secondary,
                effectTime, ft, intensity * (empowered ? 1.18f : 1.02f), distortion, seed, block, immediate);
        }
    }

    //瞬移与死亡空间裂隙：底面铭文 -> 冲击环 -> 顶层漆黑虚空撕裂梭，确保裂口黑洞清晰可见。
    internal static void DrawPhaseRift(
        Vector3 position,
        bool assemble,
        bool death,
        float age,
        float duration,
        float seed,
        float effectTime,
        MaterialPropertyBlock block,
        bool immediate)
    {
        float life = death ? duration * 1.15f : Mathf.Max(duration * 1.45f, 0.42f);
        if (age < 0f || age >= life) return;
        float t = age / life;
        Color primary = new(0.62f, 0.14f, 1.0f, 1f);
        Color secondary = assemble ? AstralCyan : LavenderHot;

        //1. 地面冷峻震尼铭文闪现（最底层）。
        float runeScale = death ? 1.65f : 1.15f;
        Matrix4x4 runeMat = Matrix4x4.TRS(position + Vector3.up * 0.008f, Quaternion.AngleAxis(seed * 31f, Vector3.up),
            new Vector3(runeScale, 1f, runeScale));
        ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.GroundDisc, runeMat, 4, primary, secondary,
            effectTime, t, death ? 0.95f : 0.85f, 0.7f, seed + 5.1f, block, immediate);

        //2. 离场收缩吸积环 / 到达或死亡扩张冲击环。
        float ringScale = assemble || death
            ? Mathf.Lerp(0.28f, death ? 1.95f : 1.38f, EaseOutQuart(t))
            : Mathf.Lerp(1.32f, 0.22f, EaseOutCubic(t));
        Matrix4x4 ringMat = Matrix4x4.TRS(position + Vector3.up * 0.025f, Quaternion.AngleAxis(t * (assemble ? -65f : 75f) + seed * 40f, Vector3.up),
            new Vector3(ringScale, 1f, ringScale));
        ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.ShockwaveRing, ringMat, 1, primary, secondary,
            effectTime, t, death ? 1.05f : 0.95f, 0.85f, seed + 2.7f, block, immediate);

        //3. 3D 漆黑空间撕裂梭形裂口（位于最顶层，黑色虚空核压住所有底光）。
        float riftScale = death ? 1.42f : 1.15f;
        Matrix4x4 riftMat = Matrix4x4.TRS(position + Vector3.up * 0.065f, Quaternion.AngleAxis(assemble ? -14f : 14f, Vector3.up),
            new Vector3(riftScale * 0.92f, 1f, riftScale * 1.22f));
        ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.PhaseRift, riftMat, 6, primary, secondary,
            effectTime, t, death ? 1.15f : 1.05f, 0.9f, seed, block, immediate);
    }

    //瞬移两点之间的空间跃迁撕裂光束：瞬间划破两地空间并急速闭合。
    internal static void DrawPhaseDash(
        Vector3 from,
        Vector3 to,
        float age,
        float duration,
        float seed,
        float effectTime,
        MaterialPropertyBlock block,
        bool immediate)
    {
        if (age < 0f || age >= duration) return;
        Vector3 delta = to - from;
        delta.y = 0f;
        float dist = delta.magnitude;
        if (dist < 0.2f) return;

        float t = age / duration;
        Vector3 mid = (from + to) * 0.5f + Vector3.up * 0.055f;
        Quaternion rot = Quaternion.LookRotation(delta / dist, Vector3.up);
        float width = Mathf.Lerp(0.82f, 0.22f, EaseOutCubic(t));
        Matrix4x4 m = Matrix4x4.TRS(mid, rot, new Vector3(width, 1f, dist * 0.54f));
        Color primary = new(0.64f, 0.16f, 1.0f, 1f);
        ZhenniVfxResources.DrawImpact(ZhenniVfxMeshes.PhaseRift, m, 6, primary, AstralCyan,
            effectTime, t, 1.12f, 1.0f, seed, block, immediate);
    }

    internal static float EaseOutCubic(float t)
    {
        float inv = 1f - Mathf.Clamp01(t);
        return 1f - inv * inv * inv;
    }

    internal static float EaseOutQuart(float t)
    {
        float inv = 1f - Mathf.Clamp01(t);
        float inv2 = inv * inv;
        return 1f - inv2 * inv2;
    }
}
