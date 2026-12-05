using UnityEngine;

namespace NingshaRaceLib.Rogue
{
    //按热风、阻尼和重力求出每一粒沙的轨迹。
    internal static partial class RoadSandPlume
    {
        //绘制单道柔色窄风丝，按时间滞后采样曲线首尾自然成段
        private static void EmitStreak(RoadSandCanvas canvas, Vector2 origin, Vector2 initVel, float drag, Vector2 flowDir, float flowAccel, Vector2 liftDir, float liftAccel, float waveAmp, float waveFreq, float wavePhase, float age, float life, float baseLag, float baseWidth, float tone, float baseAlpha)
        {
            float u = age / life;
            float fadeIn = SmoothStep01(u / 0.18f);
            float fadeOut = 1f - SmoothStep01((u - 0.30f) / 0.70f);
            float alpha = baseAlpha * fadeIn * fadeOut;
            if (alpha <= 0.004f)
            {
                return;
            }

            float tailTaper = 1f - 0.38f * SmoothStep01((u - 0.62f) / 0.38f);
            float tailAge = Mathf.Max(0f, age - baseLag * tailTaper);

            EvaluateCurlMotion(origin, initVel, drag, flowDir, flowAccel, liftDir, liftAccel, waveAmp, waveFreq, wavePhase, age, out Vector2 head, out Vector2 _);
            EvaluateCurlMotion(origin, initVel, drag, flowDir, flowAccel, liftDir, liftAccel, waveAmp, waveFreq, wavePhase, tailAge, out Vector2 tail, out Vector2 _);
            if ((head - tail).sqrMagnitude < 0.25f)
            {
                return;
            }

            float width = baseWidth * (0.52f + 0.48f * Mathf.Sin(u * Mathf.PI));
            Color tint = Color.Lerp(StreakWarm, StreakPale, tone);
            tint.a = alpha;
            canvas.Streak(tail, head, width, tint);
        }

        //绘制单粒受热风涡流卷起的细金沙
        private static void EmitFineGrain(RoadSandCanvas canvas, Vector2 origin, Vector2 initVel, float drag, Vector2 flowDir, float flowAccel, Vector2 liftDir, float liftAccel, float waveAmp, float waveFreq, float wavePhase, float age, float life, float baseRadius, float tone, float baseAlpha)
        {
            float u = age / life;
            float fadeIn = SmoothStep01(age / 0.024f);
            float fadeOut = 1f - SmoothStep01((u - 0.38f) / 0.62f);
            float alpha = baseAlpha * fadeIn * fadeOut;
            if (alpha <= 0.004f)
            {
                return;
            }

            EvaluateCurlMotion(origin, initVel, drag, flowDir, flowAccel, liftDir, liftAccel, waveAmp, waveFreq, wavePhase, age, out Vector2 pos, out Vector2 vel);
            float speed = vel.magnitude;
            float radius = baseRadius * Mathf.Lerp(1.04f, 0.42f, u * u);
            float stretch = 1.24f + Mathf.Clamp01(speed / 260f) * 1.46f;
            float angle = speed > 0.01f ? Mathf.Atan2(vel.y, vel.x) : Mathf.Atan2(flowDir.y, flowDir.x);

            Color baseTint = Color.Lerp(FineGoldDeep, FineGoldBright, tone);
            Color tint = Color.Lerp(baseTint, FineGoldMist, u * 0.26f);
            tint.a = alpha;
            canvas.Grain(pos, radius, stretch, angle, tint);
        }

        //绘制单粒低抛坠落的暗金重颗粒
        private static void EmitHeavyGrain(RoadSandCanvas canvas, Vector2 origin, Vector2 initVel, float drag, Vector2 accel, float age, float life, float baseRadius, float tone, float baseAlpha)
        {
            float u = age / life;
            float fadeIn = SmoothStep01(age / 0.018f);
            float fadeOut = 1f - SmoothStep01((u - 0.50f) / 0.50f);
            float alpha = baseAlpha * fadeIn * fadeOut;
            if (alpha <= 0.004f)
            {
                return;
            }

            EvaluateBallisticMotion(origin, initVel, drag, accel, age, out Vector2 pos, out Vector2 vel);
            float speed = vel.magnitude;
            float radius = baseRadius * Mathf.Lerp(1.0f, 0.56f, u * u);
            float stretch = 1.06f + Mathf.Clamp01(speed / 340f) * 0.50f;
            float angle = speed > 0.01f ? Mathf.Atan2(vel.y, vel.x) : 0f;

            Color tint = tone > 0.80f
                ? Color.Lerp(HeavyGoldMid, HeavyBrassGlint, (tone - 0.80f) * 5f)
                : Color.Lerp(HeavyBronzeDeep, HeavyGoldMid, tone * 1.25f);
            tint.a = alpha;
            canvas.Grain(pos, radius, stretch, angle, tint);
        }

        //解析求值含阻尼、热风加速与环流卷曲的瞬时位置及切向速度
        private static void EvaluateCurlMotion(Vector2 origin, Vector2 initVel, float drag, Vector2 flowDir, float flowAccel, Vector2 liftDir, float liftAccel, float waveAmp, float waveFreq, float wavePhase, float age, out Vector2 pos, out Vector2 vel)
        {
            float expDrag = Mathf.Exp(-drag * age);
            float dragIntegral = (1f - expDrag) / drag;
            float halfAgeSq = 0.5f * age * age;

            float envExp = Mathf.Exp(-5.2f * age);
            float env = 1f - envExp;
            float envDeriv = 5.2f * envExp;

            float theta = wavePhase + waveFreq * age;
            float sinT = Mathf.Sin(theta);
            float cosT = Mathf.Cos(theta);
            float curlLat = waveAmp * sinT * env;
            float curlLatVel = waveAmp * (waveFreq * cosT * env + sinT * envDeriv);

            float lonFreq = waveFreq * 0.85f;
            float thetaLon = wavePhase * 0.7f + lonFreq * age;
            float sinLon = Mathf.Sin(thetaLon);
            float cosLon = Mathf.Cos(thetaLon);
            float lonAmp = waveAmp * 0.26f;
            float curlLon = lonAmp * cosLon * env;
            float curlLonVel = lonAmp * (-lonFreq * sinLon * env + cosLon * envDeriv);

            pos = origin
                + initVel * dragIntegral
                + flowDir * (flowAccel * halfAgeSq + curlLon)
                + liftDir * (liftAccel * halfAgeSq + curlLat);

            vel = initVel * expDrag
                + flowDir * (flowAccel * age + curlLonVel)
                + liftDir * (liftAccel * age + curlLatVel);
        }

        //解析求值含空气阻尼与重力风推的低抛弹道位置及速度
        private static void EvaluateBallisticMotion(Vector2 origin, Vector2 initVel, float drag, Vector2 accel, float age, out Vector2 pos, out Vector2 vel)
        {
            float expDrag = Mathf.Exp(-drag * age);
            float dragIntegral = (1f - expDrag) / drag;
            pos = origin + initVel * dragIntegral + accel * (0.5f * age * age);
            vel = initVel * expDrag + accel * age;
        }

        //将输入钳制到单位区间并做三次平滑过渡
        private static float SmoothStep01(float x)
        {
            float c = Mathf.Clamp01(x);
            return c * c * (3f - 2f * c);
        }

        //归一化二维向量，退化时返回指定兜底方向
        private static Vector2 NormalizeOrFallback(Vector2 v, Vector2 fallback)
        {
            float sqr = v.sqrMagnitude;
            if (sqr < 1e-6f)
            {
                return fallback;
            }
            return v / Mathf.Sqrt(sqr);
        }

        //32位无状态雪崩混洗
        private static uint Mix(uint x)
        {
            x ^= x >> 16;
            x *= 0x7FEB352Du;
            x ^= x >> 15;
            x *= 0x846CA68Bu;
            x ^= x >> 16;
            return x;
        }

        //组合种子、粒子序号与属性通道生成稳定哈希
        private static uint Hash(uint seed, uint index, uint channel)
        {
            uint h = seed ^ 0x9E3779B9u;
            h = Mix(h ^ (index * 0x85EBCA6Bu));
            h = Mix(h ^ (channel * 0xC2B2AE35u));
            return h;
        }

        //映射稳定哈希到 [0, 1) 均匀浮点
        private static float Hash01(uint seed, uint index, uint channel)
        {
            return (Hash(seed, index, channel) >> 8) * (1f / 16777216f);
        }

        //映射稳定哈希到指定浮点区间
        private static float HashRange(uint seed, uint index, uint channel, float min, float max)
        {
            return min + (max - min) * Hash01(seed, index, channel);
        }
    }
}
