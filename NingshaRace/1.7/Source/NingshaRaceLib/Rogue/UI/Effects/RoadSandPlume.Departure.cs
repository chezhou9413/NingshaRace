using UnityEngine;

namespace NingshaRaceLib.Rogue
{
    //沿旧面板的四边分配风丝、细沙和重沙。
    internal static partial class RoadSandPlume
    {
        //绘制面板退场时沿四边剥离的侧风边印沙幕
        private static void DrawDeparture(RoadSandCanvas canvas, Rect area, float t, uint seed, Vector2 windDir, Vector2 windUp, float basePhase)
        {
            //全屏边框在视口外没有画布，从贴边一侧向内让出一段风程。
            float inset = Mathf.Clamp(Mathf.Min(Verse.UI.screenWidth, Verse.UI.screenHeight) * 0.07f, 18f, 70f);
            float padX = Mathf.Min(inset, area.width * 0.18f), padY = Mathf.Min(inset, area.height * 0.18f);
            if (area.xMin <= 1f) area.xMin += padX;
            if (area.xMax >= Verse.UI.screenWidth - 1f) area.xMax -= padX;
            if (area.yMin <= 1f) area.yMin += padY;
            if (area.yMax >= Verse.UI.screenHeight - 1f) area.yMax -= padY;
            float width = Mathf.Max(area.width, 1f);
            float height = Mathf.Max(area.height, 1f);
            float perimeter = 2f * (width + height);

            int totalCount = Mathf.Clamp(Mathf.RoundToInt(perimeter * 0.044f), MinDepartureCount, MaxDepartureCount);
            int streakCount = Mathf.Clamp(Mathf.RoundToInt(totalCount * 0.18f), 8, 18);
            int heavyCount = Mathf.Clamp(Mathf.RoundToInt(totalCount * 0.22f), 10, 22);
            int fineCount = totalCount - streakCount - heavyCount;

            //按风向受风面分配四边密度，背风右侧最丰满，迎风左侧偏稀疏且避开中央
            float topWeight = width * 1.05f;
            float rightWeight = height * 1.35f;
            float bottomWeight = width * 1.00f;
            float leftWeight = height * 0.55f;
            float invWeight = 1f / (topWeight + rightWeight + bottomWeight + leftWeight);
            float topShare = topWeight * invWeight;
            float rightShare = rightWeight * invWeight;
            float bottomShare = bottomWeight * invWeight;
            float leftShare = leftWeight * invWeight;

            DrawDepartureStreakLayer(canvas, area, width, height, t, seed, windDir, windUp, basePhase, streakCount, topShare, rightShare, bottomShare, leftShare);
            DrawDepartureFineLayer(canvas, area, width, height, t, seed, windDir, windUp, basePhase, fineCount, topShare, rightShare, bottomShare, leftShare);
            DrawDepartureHeavyLayer(canvas, area, width, height, t, seed, windDir, windUp, basePhase, heavyCount, topShare, rightShare, bottomShare, leftShare);
        }

        //绘制面板退场底层柔色风丝
        private static void DrawDepartureStreakLayer(RoadSandCanvas canvas, Rect area, float width, float height, float t, uint seed, Vector2 windDir, Vector2 windUp, float basePhase, int count, float topShare, float rightShare, float bottomShare, float leftShare)
        {
            DistributeEdgeCounts(count, topShare, rightShare, bottomShare, leftShare, out int topN, out int rightN, out int bottomN, out int leftN);
            uint cursor = StreakSalt;

            for (int edge = 0; edge < 4; edge++)
            {
                int edgeCount = edge == 0 ? topN : (edge == 1 ? rightN : (edge == 2 ? bottomN : leftN));
                for (int slot = 0; slot < edgeCount; slot++)
                {
                    uint id = cursor++;
                    EdgeAnchor anchor = SampleEdgeAnchor(area, width, height, windDir, windUp, basePhase, edge, slot, edgeCount, seed, id);
                    float age = t - anchor.PeelDelay;
                    float life = Mathf.Min(HashRange(seed, id, 5u, 0.38f, 0.56f) * anchor.LifeScale, DepartureDuration - anchor.PeelDelay);
                    if (age <= 0f || age >= life)
                    {
                        continue;
                    }

                    float speed0 = HashRange(seed, id, 6u, 165f, 290f) * anchor.LifeScale;
                    float crossJitter = HashRange(seed, id, 7u, -16f, 22f);
                    Vector2 initVel = anchor.FlowDir * speed0 + anchor.LiftDir * crossJitter;

                    float flowAccel = HashRange(seed, id, 8u, 420f, 680f) * anchor.LifeScale;
                    float liftAccel = HashRange(seed, id, 9u, 32f, 92f);
                    float waveAmp = HashRange(seed, id, 10u, 5f, 14f);
                    float waveFreq = HashRange(seed, id, 11u, 5.2f, 8.2f);
                    float baseLag = HashRange(seed, id, 12u, 0.135f, 0.205f) * anchor.LifeScale;
                    float baseWidth = HashRange(seed, id, 13u, 1.05f, 2.05f);
                    float tone = Hash01(seed, id, 14u);
                    float baseAlpha = HashRange(seed, id, 15u, 0.18f, 0.34f);

                    EmitStreak(canvas, anchor.Origin, initVel, 1.45f, anchor.FlowDir, flowAccel, anchor.LiftDir, liftAccel, waveAmp, waveFreq, anchor.CoherentPhase, age, life, baseLag, baseWidth, tone, baseAlpha);
                }
            }
        }

        //绘制面板退场中层卷起细金沙
        private static void DrawDepartureFineLayer(RoadSandCanvas canvas, Rect area, float width, float height, float t, uint seed, Vector2 windDir, Vector2 windUp, float basePhase, int count, float topShare, float rightShare, float bottomShare, float leftShare)
        {
            DistributeEdgeCounts(count, topShare, rightShare, bottomShare, leftShare, out int topN, out int rightN, out int bottomN, out int leftN);
            uint cursor = FineSalt;

            for (int edge = 0; edge < 4; edge++)
            {
                int edgeCount = edge == 0 ? topN : (edge == 1 ? rightN : (edge == 2 ? bottomN : leftN));
                for (int slot = 0; slot < edgeCount; slot++)
                {
                    uint id = cursor++;
                    EdgeAnchor anchor = SampleEdgeAnchor(area, width, height, windDir, windUp, basePhase, edge, slot, edgeCount, seed, id);
                    float age = t - anchor.PeelDelay;
                    float life = Mathf.Min(HashRange(seed, id, 5u, 0.42f, 0.62f) * anchor.LifeScale, DepartureDuration - anchor.PeelDelay);
                    if (age <= 0f || age >= life)
                    {
                        continue;
                    }

                    float speed0 = HashRange(seed, id, 6u, 85f, 195f) * anchor.LifeScale;
                    float crossJitter = HashRange(seed, id, 7u, -20f, 28f);
                    Vector2 initVel = anchor.FlowDir * speed0 + anchor.LiftDir * crossJitter;

                    float flowAccel = HashRange(seed, id, 8u, 330f, 580f) * anchor.LifeScale;
                    float liftAccel = HashRange(seed, id, 9u, 45f, 135f);
                    float waveAmp = HashRange(seed, id, 10u, 7f, 18f);
                    float waveFreq = HashRange(seed, id, 11u, 5.5f, 9.0f);
                    float baseRadius = HashRange(seed, id, 12u, 1.0f, 2.2f);
                    float tone = Hash01(seed, id, 13u);
                    float baseAlpha = HashRange(seed, id, 14u, 0.56f, 0.84f);

                    EmitFineGrain(canvas, anchor.Origin, initVel, 1.75f, anchor.FlowDir, flowAccel, anchor.LiftDir, liftAccel, waveAmp, waveFreq, anchor.CoherentPhase, age, life, baseRadius, tone, baseAlpha);
                }
            }
        }

        //绘制面板退场前景暗金重颗粒
        private static void DrawDepartureHeavyLayer(RoadSandCanvas canvas, Rect area, float width, float height, float t, uint seed, Vector2 windDir, Vector2 windUp, float basePhase, int count, float topShare, float rightShare, float bottomShare, float leftShare)
        {
            DistributeEdgeCounts(count, topShare, rightShare, bottomShare, leftShare, out int topN, out int rightN, out int bottomN, out int leftN);
            uint cursor = HeavySalt;

            for (int edge = 0; edge < 4; edge++)
            {
                int edgeCount = edge == 0 ? topN : (edge == 1 ? rightN : (edge == 2 ? bottomN : leftN));
                for (int slot = 0; slot < edgeCount; slot++)
                {
                    uint id = cursor++;
                    EdgeAnchor anchor = SampleEdgeAnchor(area, width, height, windDir, windUp, basePhase, edge, slot, edgeCount, seed, id);
                    float age = t - anchor.PeelDelay;
                    float life = Mathf.Min(HashRange(seed, id, 5u, 0.38f, 0.56f) * anchor.LifeScale, DepartureDuration - anchor.PeelDelay);
                    if (age <= 0f || age >= life)
                    {
                        continue;
                    }

                    float speed0 = HashRange(seed, id, 6u, 65f, 155f) * anchor.LifeScale;
                    //顶边重粒轻微上挑掠过上框，避免落入面板标题区域
                    float hopY = edge == 0 ? HashRange(seed, id, 7u, -92f, -52f) : HashRange(seed, id, 7u, -34f, 24f);
                    Vector2 initVel = anchor.FlowDir * speed0 + new Vector2(0f, hopY);

                    float windPush = HashRange(seed, id, 8u, 85f, 160f) * anchor.LifeScale;
                    float gravity = HashRange(seed, id, 9u, 300f, 420f) * anchor.GravityScale;
                    Vector2 accel = anchor.FlowDir * windPush + new Vector2(0f, gravity);
                    float baseRadius = HashRange(seed, id, 10u, 2.2f, 3.9f);
                    float tone = Hash01(seed, id, 11u);
                    float baseAlpha = HashRange(seed, id, 12u, 0.78f, 0.93f);

                    EmitHeavyGrain(canvas, anchor.Origin, initVel, 2.2f, accel, age, life, baseRadius, tone, baseAlpha);
                }
            }
        }

        //将单层粒子总数无损分摊至面板四边，确保总数严格守恒
        private static void DistributeEdgeCounts(int total, float topShare, float rightShare, float bottomShare, float leftShare, out int topN, out int rightN, out int bottomN, out int leftN)
        {
            topN = Mathf.FloorToInt(total * topShare);
            rightN = Mathf.FloorToInt(total * rightShare);
            bottomN = Mathf.FloorToInt(total * bottomShare);
            leftN = Mathf.FloorToInt(total * leftShare);

            int rem = total - (topN + rightN + bottomN + leftN);
            if (rem > 0)
            {
                rightN++;
                rem--;
            }
            if (rem > 0)
            {
                topN++;
                rem--;
            }
            if (rem > 0)
            {
                bottomN++;
                rem--;
            }
            if (rem > 0)
            {
                leftN++;
            }
        }

        //按边索引采样边缘出生点、绕流风向与连贯涡流相位，确保沙粒避开面板中央文字
        private static EdgeAnchor SampleEdgeAnchor(Rect area, float width, float height, Vector2 windDir, Vector2 windUp, float basePhase, int edge, int slot, int slotCount, uint seed, uint streamId)
        {
            EdgeAnchor anchor = default(EdgeAnchor);
            float edgeT = (slot + HashRange(seed, streamId, 1u, 0.14f, 0.86f)) / slotCount;
            float bevel = HashRange(seed, streamId, 2u, -2.0f, 3.8f);

            if (edge == 0)
            {
                anchor.Origin = new Vector2(area.xMin + edgeT * width, area.yMin - bevel);
                anchor.FlowDir = windDir;
                anchor.LiftDir = windUp;
                anchor.LifeScale = Mathf.Lerp(0.88f, 1.04f, edgeT);
                anchor.GravityScale = Mathf.Lerp(0.46f, 0.86f, SmoothStep01((edgeT - 0.55f) / 0.45f));
            }
            else if (edge == 1)
            {
                anchor.Origin = new Vector2(area.xMax + bevel, area.yMin + edgeT * height);
                anchor.FlowDir = windDir;
                anchor.LiftDir = windUp;
                anchor.LifeScale = 1.05f;
                anchor.GravityScale = 1.0f;
            }
            else if (edge == 2)
            {
                anchor.Origin = new Vector2(area.xMin + edgeT * width, area.yMax + bevel);
                float corner = SmoothStep01((edgeT - 0.56f) / 0.44f);
                Vector2 sillDir = NormalizeOrFallback(new Vector2(windDir.x, 0.05f), Vector2.right);
                anchor.FlowDir = NormalizeOrFallback(Vector2.Lerp(sillDir, windDir, corner), windDir);
                anchor.LiftDir = Vector2.Lerp(new Vector2(0.08f, 0.14f), windUp, corner);
                anchor.LifeScale = Mathf.Lerp(0.86f, 1.02f, corner);
                anchor.GravityScale = 1.06f;
            }
            else
            {
                //迎风左侧向两角疏导并贴边绕流，防止沙带横穿面板中央内容
                float centered = edgeT * 2f - 1f;
                float sign = centered < 0f ? -1f : 1f;
                float biasedT = 0.5f + 0.48f * sign * Mathf.Sqrt(Mathf.Abs(centered));
                anchor.Origin = new Vector2(area.xMin - bevel, area.yMin + biasedT * height);

                bool upper = biasedT < 0.5f;
                float cornerProximity = upper ? (1f - biasedT * 2f) : ((biasedT - 0.5f) * 2f);
                if (upper)
                {
                    Vector2 rawFlow = new Vector2(Mathf.Lerp(-0.18f, 0.72f, cornerProximity), Mathf.Lerp(-0.98f, -0.69f, cornerProximity));
                    anchor.FlowDir = NormalizeOrFallback(rawFlow, new Vector2(0.2f, -0.98f));
                    anchor.LiftDir = new Vector2(-0.35f, -0.94f);
                    anchor.GravityScale = 0.42f;
                }
                else
                {
                    Vector2 rawFlow = new Vector2(Mathf.Lerp(-0.22f, 0.78f, cornerProximity), Mathf.Lerp(0.97f, 0.62f, cornerProximity));
                    anchor.FlowDir = NormalizeOrFallback(rawFlow, new Vector2(0.2f, 0.98f));
                    anchor.LiftDir = new Vector2(-0.30f, 0.95f);
                    anchor.GravityScale = 0.95f;
                }
                anchor.LifeScale = Mathf.Lerp(0.68f, 0.88f, cornerProximity);
            }

            float nx = Mathf.Clamp01((anchor.Origin.x - area.xMin) / width);
            float ny = Mathf.Clamp01((anchor.Origin.y - area.yMin) / height);
            anchor.PeelDelay = nx * 0.095f + (1f - ny) * 0.020f + HashRange(seed, streamId, 3u, 0f, 0.042f);
            anchor.CoherentPhase = basePhase + (anchor.Origin.x - area.xMin) * 0.016f + (anchor.Origin.y - area.yMin) * 0.024f + HashRange(seed, streamId, 4u, -0.52f, 0.52f);
            return anchor;
        }
    }
}
