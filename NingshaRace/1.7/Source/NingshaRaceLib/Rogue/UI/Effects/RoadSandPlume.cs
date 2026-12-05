using UnityEngine;

namespace NingshaRaceLib.Rogue
{
    //往昔之路点击与面板退场时的热风黄沙粒子绘层
    internal static partial class RoadSandPlume
    {
        internal const float ClickDuration = 0.54f;
        internal const float DepartureDuration = 0.78f;
        private const float TwoPi = Mathf.PI * 2f;

        private const int ClickStreakCount = 4;
        private const int ClickFineCount = 15;
        private const int ClickHeavyCount = 7;

        private const int MinDepartureCount = 48;
        private const int MaxDepartureCount = 96;

        private const uint StreakSalt = 101u;
        private const uint FineSalt = 307u;
        private const uint HeavySalt = 613u;

        private static readonly Color HeavyBronzeDeep = new Color(0.56f, 0.39f, 0.15f, 1f);
        private static readonly Color HeavyGoldMid = new Color(0.78f, 0.58f, 0.23f, 1f);
        private static readonly Color HeavyBrassGlint = new Color(0.86f, 0.68f, 0.31f, 1f);

        private static readonly Color FineGoldDeep = new Color(0.87f, 0.69f, 0.33f, 1f);
        private static readonly Color FineGoldBright = new Color(0.95f, 0.82f, 0.49f, 1f);
        private static readonly Color FineGoldMist = new Color(0.98f, 0.90f, 0.68f, 1f);

        private static readonly Color StreakWarm = new Color(0.90f, 0.76f, 0.49f, 1f);
        private static readonly Color StreakPale = new Color(0.95f, 0.86f, 0.65f, 1f);

        //记录被侧风剥起的边缘位置与风向。
        private struct EdgeAnchor
        {
            public Vector2 Origin;
            public Vector2 FlowDir;
            public Vector2 LiftDir;
            public float PeelDelay;
            public float CoherentPhase;
            public float LifeScale;
            public float GravityScale;
        }

        //绘制单次点击破封或面板侧风退场的黄沙轨迹
        internal static void Draw(RoadSandCanvas canvas, Rect area, bool departure, float t, uint seed)
        {
            float duration = departure ? DepartureDuration : ClickDuration;
            if (!(t > 0f && t < duration))
            {
                return;
            }

            float windAngle = -0.22f + HashRange(seed, 0u, 901u, -0.09f, 0.09f);
            Vector2 windDir = new Vector2(Mathf.Cos(windAngle), Mathf.Sin(windAngle));
            Vector2 windUp = new Vector2(windDir.y, -windDir.x);
            float basePhase = HashRange(seed, 0u, 902u, 0f, TwoPi);

            if (departure)
            {
                DrawDeparture(canvas, area, t, seed, windDir, windUp, basePhase);
            }
            else
            {
                DrawClick(canvas, area.center, t, seed, windAngle, windDir, windUp, basePhase);
            }
        }

        //绘制点击磨砂封印破开时的利落热风散沙
        private static void DrawClick(RoadSandCanvas canvas, Vector2 center, float t, uint seed, float windAngle, Vector2 windDir, Vector2 windUp, float basePhase)
        {
            //先绘柔色窄丝作为底层风痕，避免压灰前景颗粒
            for (int i = 0; i < ClickStreakCount; i++)
            {
                uint id = StreakSalt + (uint)i;
                float delay = HashRange(seed, id, 1u, 0.004f, 0.048f);
                float age = t - delay;
                float life = Mathf.Min(HashRange(seed, id, 2u, 0.30f, 0.44f), ClickDuration - delay);
                if (age <= 0f || age >= life)
                {
                    continue;
                }

                float shoulder = i == 0 ? -1.25f : (i == 1 ? -0.42f : (i == 2 ? 0.42f : 1.25f));
                float ringAngle = windAngle + shoulder + HashRange(seed, id, 3u, -0.22f, 0.22f);
                Vector2 radial = new Vector2(Mathf.Cos(ringAngle), Mathf.Sin(ringAngle));
                Vector2 origin = center + radial * HashRange(seed, id, 4u, 9f, 17f);

                float forwardSpeed = HashRange(seed, id, 5u, 155f, 265f);
                float outwardSpeed = HashRange(seed, id, 6u, 18f, 44f);
                Vector2 initVel = windDir * forwardSpeed + radial * outwardSpeed;

                float flowAccel = HashRange(seed, id, 7u, 340f, 540f);
                float liftAccel = HashRange(seed, id, 8u, 28f, 82f);
                float waveAmp = HashRange(seed, id, 9u, 4f, 10f);
                float waveFreq = HashRange(seed, id, 10u, 6.2f, 9.4f);
                float wavePhase = basePhase + shoulder * 0.7f + HashRange(seed, id, 11u, -0.35f, 0.35f);
                float baseLag = HashRange(seed, id, 12u, 0.10f, 0.15f);
                float baseWidth = HashRange(seed, id, 13u, 0.95f, 1.75f);
                float tone = Hash01(seed, id, 14u);
                float baseAlpha = HashRange(seed, id, 15u, 0.20f, 0.35f);

                EmitStreak(canvas, origin, initVel, 1.8f, windDir, flowAccel, windUp, liftAccel, waveAmp, waveFreq, wavePhase, age, life, baseLag, baseWidth, tone, baseAlpha);
            }

            //中层细金沙沿封印外环破口卷起并顺热风拉伸
            for (int i = 0; i < ClickFineCount; i++)
            {
                uint id = FineSalt + (uint)i;
                float delay = i < 3 ? HashRange(seed, id, 1u, 0f, 0.012f) : HashRange(seed, id, 1u, 0.004f, 0.052f);
                float age = t - delay;
                float life = Mathf.Min(HashRange(seed, id, 2u, 0.35f, 0.485f), ClickDuration - delay);
                if (age <= 0f || age >= life)
                {
                    continue;
                }

                float slot = (i + HashRange(seed, id, 3u, 0.12f, 0.88f)) / ClickFineCount;
                float relAngle = (slot - 0.5f) * TwoPi;
                relAngle -= 0.28f * Mathf.Sin(relAngle);
                float ringAngle = windAngle + relAngle;
                Vector2 radial = new Vector2(Mathf.Cos(ringAngle), Mathf.Sin(ringAngle));
                Vector2 origin = center + radial * HashRange(seed, id, 4u, 6.5f, 15.5f);

                float forwardSpeed = HashRange(seed, id, 5u, 95f, 205f);
                float outwardSpeed = HashRange(seed, id, 6u, 26f, 72f);
                Vector2 initVel = windDir * forwardSpeed + radial * outwardSpeed;

                float flowAccel = HashRange(seed, id, 7u, 280f, 480f);
                float liftAccel = HashRange(seed, id, 8u, 55f, 140f);
                float waveAmp = HashRange(seed, id, 9u, 5f, 13f);
                float waveFreq = HashRange(seed, id, 10u, 7.5f, 11.5f);
                float wavePhase = basePhase + relAngle * 0.65f + HashRange(seed, id, 11u, -0.45f, 0.45f);
                float baseRadius = HashRange(seed, id, 12u, 0.95f, 2.05f);
                float tone = Hash01(seed, id, 13u);
                float baseAlpha = HashRange(seed, id, 14u, 0.58f, 0.84f);

                EmitFineGrain(canvas, origin, initVel, 2.1f, windDir, flowAccel, windUp, liftAccel, waveAmp, waveFreq, wavePhase, age, life, baseRadius, tone, baseAlpha);
            }

            //前景暗金重颗粒从下沿与侧缘低抛坠落，补足点击质感
            for (int i = 0; i < ClickHeavyCount; i++)
            {
                uint id = HeavySalt + (uint)i;
                float delay = i < 2 ? 0f : HashRange(seed, id, 1u, 0f, 0.030f);
                float age = t - delay;
                float life = Mathf.Min(HashRange(seed, id, 2u, 0.29f, 0.40f), ClickDuration - delay);
                if (age <= 0f || age >= life)
                {
                    continue;
                }

                float slot = (i + HashRange(seed, id, 3u, 0.14f, 0.86f)) / ClickHeavyCount;
                float relAngle = Mathf.Lerp(-1.8f, 2.1f, slot);
                float ringAngle = windAngle + relAngle;
                Vector2 radial = new Vector2(Mathf.Cos(ringAngle), Mathf.Sin(ringAngle));
                Vector2 origin = center + radial * HashRange(seed, id, 4u, 5.5f, 13.5f);

                float forwardSpeed = HashRange(seed, id, 5u, 75f, 165f);
                float outwardSpeed = HashRange(seed, id, 6u, 22f, 52f);
                float hopY = HashRange(seed, id, 7u, -52f, 18f);
                Vector2 initVel = windDir * forwardSpeed + radial * outwardSpeed + new Vector2(0f, hopY);

                float windPush = HashRange(seed, id, 8u, 70f, 135f);
                float gravity = HashRange(seed, id, 9u, 310f, 430f);
                Vector2 accel = windDir * windPush + new Vector2(0f, gravity);
                float baseRadius = HashRange(seed, id, 10u, 2.1f, 3.6f);
                float tone = Hash01(seed, id, 11u);
                float baseAlpha = HashRange(seed, id, 12u, 0.78f, 0.93f);

                EmitHeavyGrain(canvas, origin, initVel, 2.6f, accel, age, life, baseRadius, tone, baseAlpha);
            }
        }
    }
}
