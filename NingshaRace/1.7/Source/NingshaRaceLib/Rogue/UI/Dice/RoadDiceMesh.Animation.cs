using UnityEngine;

namespace NingshaRaceLib.Rogue;

//十位与个位的位移、翻滚、压缩和灯光共用同一演出时钟。
internal static partial class RoadDiceMesh
{
    internal const float FirstImpact = 0.51f;
    internal const float SecondImpact = 0.76f;
    internal const float Reveal = 1.14f;

    //停稳时保留 12.6 度左右微倾，使相邻侧面与受光棱边可见
    private static readonly Quaternion TensRestTilt = Quaternion.Euler(-8.5f, 9.0f, 3.0f);
    private static readonly Quaternion UnitsRestTilt = Quaternion.Euler(-7.5f, -9.5f, -3.5f);

    //十位骰手K轨道：蓄势、抛出、多圈翻滚、0.51重落形变、小反弹、0.76轻触、惯性摇晃、1.14稳定
    private static readonly PoseKey[] TensTrack =
    {
        new PoseKey(0.000f, 0.110f, 0.340f, 0.080f, new Vector3(-725f, 510f, -265f), new Vector3(0.00f, 0.00f, 0.00f), 0.62f, EaseKind.Linear),
        new PoseKey(0.045f, 0.140f, 0.310f, 0.160f, new Vector3(-752f, 532f, -280f), new Vector3(0.68f, 0.68f, 0.68f), 0.72f, EaseKind.EaseOutQuad),
        new PoseKey(0.110f, 0.125f, 0.325f, 0.210f, new Vector3(-768f, 548f, -292f), new Vector3(0.94f, 0.90f, 0.94f), 0.78f, EaseKind.EaseInOutSine),
        new PoseKey(0.290f, 0.225f, 0.440f, 0.720f, new Vector3(-445f, 305f, -158f), new Vector3(0.97f, 1.04f, 0.97f), 0.86f, EaseKind.EaseOutQuad),
        new PoseKey(0.495f, 0.295f, 0.575f, 0.050f, new Vector3(-148f, 96f, -52f),   new Vector3(0.96f, 1.05f, 0.96f), 0.91f, EaseKind.EaseInQuad),
        new PoseKey(FirstImpact, 0.302f, 0.588f, 0.000f, new Vector3(-126f, 78f, -42f), new Vector3(1.10f, 0.85f, 1.10f), 0.96f, EaseKind.Linear),
        new PoseKey(0.550f, 0.308f, 0.598f, 0.090f, new Vector3(-96f, 58f, -31f),    new Vector3(0.95f, 1.06f, 0.95f), 0.95f, EaseKind.EaseOutQuad),
        new PoseKey(0.635f, 0.315f, 0.610f, 0.230f, new Vector3(-46f, 27f, -15f),    new Vector3(0.99f, 1.01f, 0.99f), 0.97f, EaseKind.EaseOutQuad),
        new PoseKey(SecondImpact, TensRestX, RestY, 0.000f, new Vector3(-13f, 8.5f, -5.0f), new Vector3(1.045f, 0.93f, 1.045f), 0.985f, EaseKind.EaseInQuad),
        new PoseKey(0.820f, TensRestX, RestY, 0.015f, new Vector3(-4.5f, 3.0f, -1.8f), new Vector3(0.99f, 1.015f, 0.99f), 0.990f, EaseKind.EaseOutQuad),
        new PoseKey(0.910f, TensRestX, RestY, 0.000f, new Vector3(6.8f, -4.2f, 2.8f),  new Vector3(1.00f, 1.00f, 1.00f), 0.995f, EaseKind.EaseInOutSine),
        new PoseKey(1.020f, TensRestX, RestY, 0.000f, new Vector3(-2.2f, 1.4f, -0.9f), new Vector3(1.00f, 1.00f, 1.00f), 1.000f, EaseKind.EaseInOutSine),
        new PoseKey(1.100f, TensRestX, RestY, 0.000f, new Vector3(0.4f, -0.25f, 0.15f), new Vector3(1.00f, 1.00f, 1.00f), 1.000f, EaseKind.EaseOutCubic),
        new PoseKey(Reveal, TensRestX, RestY, 0.000f, Vector3.zero, Vector3.one, 1.000f, EaseKind.EaseOutCubic)
    };

    //个位骰手K轨道：错位晚入场、高弧多圈翻滚、0.76重落形变、紧致小反弹、惯性摇晃、1.14稳定
    private static readonly PoseKey[] UnitsTrack =
    {
        new PoseKey(0.000f, 0.870f, 0.270f, 0.060f, new Vector3(810f, -590f, 320f),  new Vector3(0.00f, 0.00f, 0.00f), 0.60f, EaseKind.Linear),
        new PoseKey(0.075f, 0.860f, 0.260f, 0.080f, new Vector3(818f, -598f, 325f),  new Vector3(0.00f, 0.00f, 0.00f), 0.62f, EaseKind.Linear),
        new PoseKey(0.135f, 0.840f, 0.250f, 0.180f, new Vector3(842f, -616f, 338f),  new Vector3(0.76f, 0.76f, 0.76f), 0.73f, EaseKind.EaseOutQuad),
        new PoseKey(0.210f, 0.855f, 0.265f, 0.240f, new Vector3(856f, -630f, 348f),  new Vector3(0.94f, 0.90f, 0.94f), 0.79f, EaseKind.EaseInOutSine),
        new PoseKey(0.470f, 0.775f, 0.420f, 0.820f, new Vector3(475f, -342f, 182f),  new Vector3(0.97f, 1.04f, 0.97f), 0.87f, EaseKind.EaseOutQuad),
        new PoseKey(0.742f, 0.706f, 0.590f, 0.055f, new Vector3(118f, -74f, 40f),    new Vector3(0.96f, 1.05f, 0.96f), 0.93f, EaseKind.EaseInQuad),
        new PoseKey(SecondImpact, 0.698f, 0.602f, 0.000f, new Vector3(96f, -58f, 32f), new Vector3(1.105f, 0.845f, 1.105f), 0.97f, EaseKind.Linear),
        new PoseKey(0.795f, 0.692f, 0.610f, 0.075f, new Vector3(66f, -40f, 22f),     new Vector3(0.955f, 1.055f, 0.955f), 0.975f, EaseKind.EaseOutQuad),
        new PoseKey(0.860f, 0.685f, 0.616f, 0.160f, new Vector3(26f, -15f, 9f),      new Vector3(0.99f, 1.01f, 0.99f), 0.985f, EaseKind.EaseOutQuad),
        new PoseKey(0.935f, UnitsRestX, RestY, 0.000f, new Vector3(10.5f, -6.5f, 4.0f), new Vector3(1.04f, 0.94f, 1.04f), 0.992f, EaseKind.EaseInQuad),
        new PoseKey(1.015f, UnitsRestX, RestY, 0.000f, new Vector3(-5.8f, 3.6f, -2.4f), new Vector3(1.00f, 1.00f, 1.00f), 0.998f, EaseKind.EaseInOutSine),
        new PoseKey(1.085f, UnitsRestX, RestY, 0.000f, new Vector3(1.8f, -1.1f, 0.7f),  new Vector3(1.00f, 1.00f, 1.00f), 1.000f, EaseKind.EaseInOutSine),
        new PoseKey(Reveal, UnitsRestX, RestY, 0.000f, Vector3.zero, Vector3.one, 1.000f, EaseKind.EaseOutCubic)
    };

    //在手K关键帧轨道上按非弹性分节缓动插值姿态
    private static DiePose SampleTrack(PoseKey[] keys, float time)
    {
        int lastIndex = keys.Length - 1;
        if (time <= keys[0].Time)
        {
            return FromKey(keys[0]);
        }

        if (time >= keys[lastIndex].Time)
        {
            return FromKey(keys[lastIndex]);
        }

        for (int i = 0; i < lastIndex; i++)
        {
            PoseKey a = keys[i];
            PoseKey b = keys[i + 1];
            if (time <= b.Time)
            {
                float span = b.Time - a.Time;
                float raw = span > 1e-5f ? Mathf.Clamp01((time - a.Time) / span) : 1f;
                float w = ApplyEase(b.Ease, raw);
                return new DiePose(
                    Mathf.Lerp(a.NormX, b.NormX, w),
                    Mathf.Lerp(a.NormY, b.NormY, w),
                    Mathf.Lerp(a.Height, b.Height, w),
                    Vector3.Lerp(a.EulerOffset, b.EulerOffset, w),
                    Vector3.Lerp(a.Scale, b.Scale, w),
                    Mathf.Lerp(a.LightGain, b.LightGain, w));
            }
        }

        return FromKey(keys[lastIndex]);
    }

    //直接由单个关键帧构造当前姿态
    private static DiePose FromKey(PoseKey key)
    {
        return new DiePose(key.NormX, key.NormY, key.Height, key.EulerOffset, key.Scale, key.LightGain);
    }

    //计算非弹性分段缓动曲线，匹配抛物重力与金属惯性衰减
    private static float ApplyEase(EaseKind kind, float t)
    {
        switch (kind)
        {
            case EaseKind.EaseInQuad:
                return t * t;
            case EaseKind.EaseOutQuad:
                return 1f - (1f - t) * (1f - t);
            case EaseKind.EaseInOutCubic:
                return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
            case EaseKind.EaseOutCubic:
            {
                float inv = 1f - t;
                return 1f - inv * inv * inv;
            }
            case EaseKind.EaseInOutSine:
                return 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI);
            default:
                return t;
        }
    }

    //计算瞬时起落脉冲包络，用于触地反光与揭示微泽
    private static float EvaluatePulse(float elapsed, float peakTime, float riseDuration, float decayDuration)
    {
        float start = peakTime - riseDuration;
        if (elapsed <= start || elapsed >= peakTime + decayDuration)
        {
            return 0f;
        }

        if (elapsed < peakTime)
        {
            float u = (elapsed - start) / riseDuration;
            return u * u;
        }

        float d = 1f - (elapsed - peakTime) / decayDuration;
        return d * d;
    }

    //计算平滑区间插值，避免与 UnityEngine.Mathf.SmoothStep 参数语义混淆
    private static float SmoothRange(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    //手K轨道分段缓动类型
    private enum EaseKind
    {
        Linear,
        EaseInQuad,
        EaseOutQuad,
        EaseInOutCubic,
        EaseOutCubic,
        EaseInOutSine
    }

    //单帧手K姿态关键帧定义
    private readonly struct PoseKey
    {
        internal readonly float Time;
        internal readonly float NormX;
        internal readonly float NormY;
        internal readonly float Height;
        internal readonly Vector3 EulerOffset;
        internal readonly Vector3 Scale;
        internal readonly float LightGain;
        internal readonly EaseKind Ease;

        //创建一条时间轨道关键帧
        internal PoseKey(float time, float normX, float normY, float height, Vector3 eulerOffset, Vector3 scale, float lightGain, EaseKind ease)
        {
            Time = time;
            NormX = normX;
            NormY = normY;
            Height = height;
            EulerOffset = eulerOffset;
            Scale = scale;
            LightGain = lightGain;
            Ease = ease;
        }
    }

    //插值后的实时骰体姿态
    private readonly struct DiePose
    {
        internal readonly float NormX;
        internal readonly float NormY;
        internal readonly float Height;
        internal readonly Vector3 EulerOffset;
        internal readonly Vector3 Scale;
        internal readonly float LightGain;

        //创建实时插值姿态
        internal DiePose(float normX, float normY, float height, Vector3 eulerOffset, Vector3 scale, float lightGain)
        {
            NormX = normX;
            NormY = normY;
            Height = height;
            EulerOffset = eulerOffset;
            Scale = scale;
            LightGain = lightGain;
        }
    }
}
