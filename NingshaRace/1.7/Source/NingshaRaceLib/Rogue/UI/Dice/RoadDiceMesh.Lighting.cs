using UnityEngine;

namespace NingshaRaceLib.Rogue;

//为两枚骰子计算金属明暗、触地反光、沙粒和显点余晕。
internal static partial class RoadDiceMesh
{
    //静态定向光照参数，模拟冷青沙漠夜色与暖灯主光
    private static readonly Vector3 KeyLightDir = new Vector3(-0.46f, 0.64f, 0.615f).normalized;
    private static readonly Vector3 HalfLightDir = (new Vector3(-0.46f, 0.64f, 0.615f).normalized + Vector3.forward).normalized;
    private static readonly Vector3 FillLightDir = new Vector3(0.72f, -0.32f, 0.61f).normalized;

    private static readonly Color KeyLightColor = new Color(1.00f, 0.93f, 0.78f);
    private static readonly Color SpecularColor = new Color(1.00f, 0.96f, 0.85f);
    private static readonly Color SkyAmbientColor = new Color(0.46f, 0.69f, 0.78f);
    private static readonly Color GroundAmbientColor = new Color(0.28f, 0.24f, 0.36f);
    private static readonly Color FillLightColor = new Color(0.60f, 0.54f, 0.76f);
    private static readonly Color ShadowColor = new Color(0.02f, 0.05f, 0.08f);
    private static readonly Color RevealVioletGlow = new Color(0.56f, 0.46f, 0.72f);

    //十位旧铜金与个位松石绿双壳色方案
    private static readonly DiePalette TensPalette = new DiePalette(
        new Color(0.95f, 0.79f, 0.50f),
        new Color(0.99f, 0.93f, 0.80f),
        new Color(0.86f, 0.68f, 0.42f),
        new Color(0.96f, 0.80f, 0.50f),
        new Color(0.68f, 0.56f, 0.40f));

    private static readonly DiePalette UnitsPalette = new DiePalette(
        new Color(0.54f, 0.89f, 0.84f),
        new Color(0.86f, 0.98f, 0.95f),
        new Color(0.48f, 0.82f, 0.78f),
        new Color(0.58f, 0.92f, 0.87f),
        new Color(0.40f, 0.66f, 0.68f));

    //落地铜砂散射固定方向，避免随机与每帧分配
    private static readonly Vector2[] SandDirections =
    {
        new Vector2(-0.94f, -0.34f),
        new Vector2(-0.48f, -0.88f),
        new Vector2(0.32f, -0.95f),
        new Vector2(0.91f, -0.41f),
        new Vector2(0.78f, 0.62f),
        new Vector2(-0.66f, 0.75f)
    };

    //按动态世界法线计算定向环境光、漫反射、暖硬高光与微弱补光，保持正面数字明亮可读
    private static RimUnity.Color ShadeFace(
        Vector3 worldNormal,
        DiePalette palette,
        float keyframeGain,
        float impactFlash,
        float revealSheen,
        bool boostReadingFace)
    {
        float ndotl = Mathf.Clamp01(Vector3.Dot(worldNormal, KeyLightDir));
        float ndoth = Mathf.Clamp01(Vector3.Dot(worldNormal, HalfLightDir));
        float fillTerm = Mathf.Clamp01(Vector3.Dot(worldNormal, FillLightDir)) * 0.13f;

        float skyFactor = worldNormal.y * 0.5f + 0.5f;
        Color ambient = Color.Lerp(GroundAmbientColor, SkyAmbientColor, skyFactor) * 0.46f;
        Color diffuse = KeyLightColor * (ndotl * 0.94f);
        Color fill = FillLightColor * fillTerm;

        Color lit = ambient + diffuse + fill;
        float r = palette.Shell.r * lit.r;
        float g = palette.Shell.g * lit.g;
        float b = palette.Shell.b * lit.b;

        //受光侧叠加清晰暖硬高光，翻滚过棱时呈现金属折光
        float specBroad = Mathf.Pow(ndoth, 14f) * 0.34f;
        float specHard = SmoothRange(0.87f, 0.985f, ndoth) * 0.24f;
        float spec = (specBroad + specHard) * (0.35f + 0.65f * ndotl);
        r += SpecularColor.r * spec;
        g += SpecularColor.g * spec;
        b += SpecularColor.b * spec;

        //正对视线的读数面略向骨白提亮，避免壳色把数字压暗
        float frontFactor = SmoothRange(0.62f, 0.96f, worldNormal.z);
        float readabilityMix = frontFactor * (boostReadingFace ? 0.24f : 0.14f);
        r = Mathf.Lerp(r, palette.ReadingHighlight.r, readabilityMix);
        g = Mathf.Lerp(g, palette.ReadingHighlight.g, readabilityMix);
        b = Mathf.Lerp(b, palette.ReadingHighlight.b, readabilityMix);

        //按时间轨道渐亮并叠加落地瞬光与揭示轻泽
        float exposure = keyframeGain + impactFlash * 0.10f + revealSheen * 0.12f * frontFactor;
        r *= exposure;
        g *= exposure;
        b *= exposure;

        return new RimUnity.Color(
            Mathf.Clamp(r, 0.15f, 1.0f),
            Mathf.Clamp(g, 0.16f, 1.0f),
            Mathf.Clamp(b, 0.18f, 1.0f),
            1f);
    }

    //绘制停稳落点处的节制地环微光，增强沙漠夜色石台的承托感
    private static void DrawTargetSeat(Vector2 restPos, float dieDiameter, DiePalette palette, float elapsed, float impactTime)
    {
        float intro = SmoothRange(0.02f, 0.28f, elapsed);
        float settled = SmoothRange(impactTime, impactTime + 0.22f, elapsed);
        float baseAlpha = (0.055f + 0.055f * settled) * intro;
        if (baseAlpha <= 0.002f)
        {
            return;
        }

        Vector2 seatCenter = new Vector2(restPos.x, restPos.y + dieDiameter * 0.12f);
        RoadAtmosphere.Bloom(seatCenter, (dieDiameter * 1.55f) * 0.5f, palette.SeatTone, baseAlpha);
    }

    //按骰子高度与主光方向绘制节制地表软影及触地暖光
    private static void DrawGroundShadow(
        Rect stage,
        DiePose pose,
        float dieDiameter,
        float dieRadius,
        DiePalette palette,
        float elapsed,
        float impactTime)
    {
        float avgScale = (pose.Scale.x + pose.Scale.y + pose.Scale.z) / 3f;
        if (avgScale <= 0.02f)
        {
            return;
        }

        float heightFactor = Mathf.Clamp01(pose.Height / 0.85f);
        float groundX = stage.x + stage.width * pose.NormX;
        float groundY = stage.y + stage.height * pose.NormY;

        Vector2 shadowPos = new Vector2(
            groundX + dieRadius * (0.14f + heightFactor * 0.28f),
            groundY + dieRadius * (0.28f + heightFactor * 0.14f));

        float softDiameter = dieDiameter * Mathf.Lerp(1.16f, 1.58f, heightFactor) * Mathf.Clamp01(avgScale);
        float softAlpha = Mathf.Lerp(0.40f, 0.13f, heightFactor) * Mathf.Clamp01(avgScale);
        RoadAtmosphere.Bloom(shadowPos, (softDiameter) * 0.5f, ShadowColor, softAlpha);

        float contactWeight = 1f - SmoothRange(0.00f, 0.14f, pose.Height);
        if (contactWeight > 0.01f)
        {
            Vector2 contactPos = new Vector2(groundX + dieRadius * 0.06f, groundY + dieRadius * 0.22f);
            RoadAtmosphere.Bloom(contactPos, (dieDiameter * 0.74f) * 0.5f, ShadowColor, 0.26f * contactWeight * Mathf.Clamp01(avgScale));
        }

        float landingPulse = EvaluatePulse(elapsed, impactTime, 0.02f, 0.34f);
        if (landingPulse > 0.005f)
        {
            Vector2 lightPos = new Vector2(groundX, groundY + dieRadius * 0.16f);
            RoadAtmosphere.Bloom(lightPos, dieRadius * Mathf.Lerp(1.05f, 1.48f, 1f - landingPulse), palette.LandingLight, 0.26f * landingPulse);
        }
    }

    //对应每次触地触发扩散尘环与少量飞散铜砂微粒
    private static void DrawImpactDustAndSand(
        Vector2 origin,
        float dieDiameter,
        DiePalette palette,
        float elapsed,
        float impactTime,
        float strength,
        float anglePhase)
    {
        float dt = elapsed - impactTime;
        if (dt < 0f)
        {
            return;
        }

        const float burstDuration = 0.46f;
        if (dt <= burstDuration)
        {
            float progress = dt / burstDuration;
            RoadAtmosphere.Burst(origin, dieDiameter * 0.62f * strength, progress, palette.DustRing);
        }

        const float sandDuration = 0.50f;
        if (dt > sandDuration)
        {
            return;
        }

        float sandT = dt / sandDuration;
        float travel = 1f - (1f - sandT) * (1f - sandT);
        float fade = (1f - sandT) * (1f - sandT) * 0.42f * strength;
        if (fade <= 0.005f)
        {
            return;
        }

        float cosA = Mathf.Cos(anglePhase);
        float sinA = Mathf.Sin(anglePhase);
        float maxDist = dieDiameter * 0.68f * strength;

        for (int i = 0; i < SandDirections.Length; i++)
        {
            Vector2 d = SandDirections[i];
            float rx = d.x * cosA - d.y * sinA;
            float ry = (d.x * sinA + d.y * cosA) * 0.66f;
            float dist = maxDist * (0.48f + 0.11f * i) * travel;
            float moteSize = Mathf.Lerp(5.8f, 2.2f, sandT) * (0.85f + 0.06f * (i % 3)) * strength;

            Vector2 motePos = new Vector2(origin.x + rx * dist, origin.y + dieDiameter * 0.14f + ry * dist);
            RoadAtmosphere.Bloom(motePos, (moteSize) * 0.5f, palette.LandingLight, fade);
        }
    }

    //揭示时刻在骰底叠加克制的冷紫与金属余晕
    private static void DrawRevealAura(Vector2 restPos, float dieDiameter, DiePalette palette, float elapsed)
    {
        float onset = SmoothRange(Reveal - 0.08f, Reveal + 0.05f, elapsed);
        if (onset <= 0.004f)
        {
            return;
        }

        float pulse = EvaluatePulse(elapsed, Reveal + 0.04f, 0.06f, 0.42f);
        RoadAtmosphere.Bloom(restPos, (dieDiameter * 1.42f) * 0.5f, RevealVioletGlow, (0.07f + 0.09f * pulse) * onset);
        if (pulse > 0.005f)
        {
            RoadAtmosphere.Bloom(restPos, (dieDiameter * (1.12f + 0.18f * (1f - pulse))) * 0.5f, palette.LandingLight, 0.13f * pulse);
        }
    }

    //单枚骰子的壳色与地表氛围配色
    private readonly struct DiePalette
    {
        internal readonly Color Shell;
        internal readonly Color ReadingHighlight;
        internal readonly Color DustRing;
        internal readonly Color LandingLight;
        internal readonly Color SeatTone;

        //创建骰子材质与尘环配色
        internal DiePalette(Color shell, Color readingHighlight, Color dustRing, Color landingLight, Color seatTone)
        {
            Shell = shell;
            ReadingHighlight = readingHighlight;
            DustRing = dustRing;
            LandingLight = landingLight;
            SeatTone = seatTone;
        }
    }
}
