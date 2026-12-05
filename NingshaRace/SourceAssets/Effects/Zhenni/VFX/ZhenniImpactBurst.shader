Shader "NingshaRace/Zhenni/VFX/ImpactBurst"
{
    Properties
    {
        _Color ("主焰颜色", Color) = (0.58,0.12,1,1)
        _SecondaryColor ("高光次色", Color) = (0.38,0.78,1,1)
        _NoiseAtlasTex ("多通道无缝噪声图", 2D) = "gray" {}
        _SlashPatternTex ("刀光与速度丝图", 2D) = "gray" {}
        _PolarVfxTex ("极坐标冲击与铭文图", 2D) = "gray" {}
        _EffectTime ("游戏时间", Float) = 0
        _Progress ("生命周期进度", Float) = 0
        _Intensity ("发光强度", Float) = 1.0
        _Distortion ("扰动强度", Float) = 0.8
        _Seed ("随机相位", Float) = 0
        _Mode ("模式索引", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual
        Blend One OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"

        float4 _Color, _SecondaryColor;
        sampler2D _NoiseAtlasTex, _SlashPatternTex, _PolarVfxTex;
        float _EffectTime, _Progress, _Intensity, _Distortion, _Seed, _Mode;

        struct appdata
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float2 uv : TEXCOORD0;
            float4 color : COLOR;
        };

        struct v2f
        {
            float4 vertex : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 localNormal : TEXCOORD1;
            float3 localPos : TEXCOORD2;
            float4 color : COLOR;
        };

        //传递局部法线与位置，供俯视角 3D 穹顶与音爆锥计算真实轮廓菲涅尔。
        v2f vert(appdata v)
        {
            v2f o;
            o.vertex = UnityObjectToClipPos(v.vertex);
            o.uv = v.uv;
            o.localNormal = v.normal;
            o.localPos = v.vertex.xyz;
            o.color = v.color;
            return o;
        }

        //模式 0：3D 立体交叉斩痕 + 顿挫反差闪光（墨黑斩影包边 + 饱和紫电锋刃 + 极细白芯，绝不糊成白球）。
        float4 modeCrossFlash(v2f i)
        {
            float t = saturate(_Progress);
            float2 p = i.uv * 2.0 - 1.0;
            float r = length(p);

            //vcol.g > 0.5 表示 3D 立体锐刃（按 uv.x 刃宽 / uv.y 刃长着色）；否则为中心十字星芒盘。
            if (i.color.g > 0.5)
            {
                float across = abs(i.uv.x * 2.0 - 1.0);
                float along = i.uv.y;
                float4 n = tex2D(_NoiseAtlasTex, float2(i.uv.x * 1.5 + _Seed, along * 2.2 - _EffectTime * 4.0));
                float ends = pow(max(saturate(sin(along * 3.14159265)), 0.0001), 0.55);
                float halfW = max(0.06, ends * lerp(1.0, 0.28, t));
                float d = (across + (n.r - 0.5) * 0.14 * _Distortion) / halfW;

                float inkMask = (1.0 - smoothstep(0.68, 1.02, d)) * ends;
                float violetBody = (1.0 - smoothstep(0.28, 0.68, d)) * ends;
                float razorCore = exp2(-d * d * 22.0) * ends * (1.0 - smoothstep(0.15, 0.85, t));

                float fade = smoothstep(0.0, 0.05, t) * (1.0 - smoothstep(0.35, 1.0, t)) * _Color.a * i.color.a;
                float3 darkInk = float3(0.012, 0.003, 0.038);
                float3 vividViolet = lerp(_Color.rgb * 1.05, _SecondaryColor.rgb * 1.15, saturate(n.g * 0.7 + (1.0 - d) * 0.3));
                float3 hotSpine = lerp(_SecondaryColor.rgb, float3(1.0, 0.94, 1.0), 0.72) * 1.85;

                float3 col = darkInk;
                col = lerp(col, vividViolet, violetBody * 0.92);
                col += hotSpine * razorCore;
                col *= _Intensity;

                float outAlpha = saturate(inkMask * 0.92 * (1.0 - razorCore * 0.65)) * fade;
                return float4(col * inkMask * fade, outAlpha);
            }

            float4 polar = tex2D(_PolarVfxTex, i.uv);
            float4 n2 = tex2D(_NoiseAtlasTex, i.uv * 2.2 + float2(_Seed * 0.37, -_EffectTime * 1.6));
            float impactSnap = exp2(-t * 16.0);
            float star = pow(max(polar.g, 0.0001), 1.45) * (1.0 - smoothstep(0.12, 0.92, t));
            float corePin = exp2(-r * r * (48.0 + t * 40.0)) * (1.0 - smoothstep(0.04, 0.45, t));
            //极短暂的黑紫虚空反差圈，只在命中前 0.08s 压暗中心外沿以制造顿挫感。
            float voidRing = exp2(-pow((r - (0.14 + t * 0.42)) / 0.065, 2.0)) * impactSnap;

            float fade2 = (1.0 - smoothstep(0.42, 1.0, t)) * _Color.a * i.color.a;
            float3 ink2 = float3(0.01, 0.002, 0.032);
            float3 violet2 = lerp(_Color.rgb * 0.95, _SecondaryColor.rgb * 1.1, saturate(star * 0.6 + n2.g * 0.4));
            float3 hot2 = lerp(_SecondaryColor.rgb, float3(1.0, 0.95, 1.0), 0.75) * 2.1;

            float3 col2 = violet2 * star * 1.05 + hot2 * (corePin * 1.25 + star * star * 0.55);
            col2 = lerp(col2, ink2, saturate(voidRing * 0.92 * (1.0 - corePin)));
            col2 *= _Intensity;

            float cov = saturate(star + corePin + voidRing);
            float outAlpha2 = saturate(voidRing * 0.90 + star * 0.25 * (1.0 - corePin)) * fade2;
            return float4(col2 * cov * fade2, outAlpha2);
        }

        //模式 1：3D 立体倒角锐利冲击环（窄细墨紫暗框 + 高饱和电紫主环 + 细锐青白波嵴 + 碎裂电弧）。
        float4 modeShockRing(v2f i)
        {
            float t = saturate(_Progress);
            float radial = i.uv.x;
            float angleU = i.uv.y;

            float4 n = tex2D(_NoiseAtlasTex, float2(angleU * 3.0 + _Seed * 0.31, radial * 1.8 - _EffectTime * 2.6));
            float4 pat = tex2D(_SlashPatternTex, float2(radial, angleU * 2.0 - _EffectTime * 2.0));

            float rWarp = saturate(radial + (n.r - 0.5) * 0.12 * _Distortion);
            //收窄波带，形成锐利高速风压波环而非厚重光墙。
            float ringEnv = smoothstep(0.28, 0.52, rWarp) * (1.0 - smoothstep(0.76, 0.96, rWarp));
            float crest = exp2(-pow((rWarp - 0.66) * 14.0, 2.0));
            float outerInk = exp2(-pow((rWarp - 0.76) * 11.0, 2.0)) * (1.0 - crest * 0.75);

            float breakupField = pat.g * 0.48 + n.g * 0.37 + n.a * 0.15;
            float thresh = lerp(0.10, 0.86, pow(max(t, 0.0001), 0.92));
            float inkBand = smoothstep(thresh - 0.18, thresh + 0.04, breakupField + crest * 0.42 + outerInk * 0.35) * ringEnv;
            float glowBand = smoothstep(thresh - 0.02, thresh + 0.14, breakupField + crest * 0.55) * ringEnv;

            float fade = smoothstep(0.0, 0.05, t) * (1.0 - smoothstep(0.62, 1.0, t)) * _Color.a * i.color.a;
            float3 ink = float3(0.012, 0.003, 0.042);
            float3 mid = lerp(_Color.rgb * 0.85, _SecondaryColor.rgb * 1.05, saturate(n.g * 0.75 + crest * 0.35));
            float3 hot = lerp(_SecondaryColor.rgb, float3(1.0, 0.95, 1.0), 0.65) * 1.65;

            float3 col = ink * inkBand;
            col = lerp(col, mid, glowBand * 0.88);
            col += hot * crest * glowBand * (0.65 + 0.65 * n.g);
            col *= _Intensity * i.color.rgb;

            float hotW = saturate(crest * glowBand);
            float outAlpha = saturate(inkBand * 0.86 * (1.0 - hotW * 0.55) + glowBand * 0.25) * fade;
            return float4(col * saturate(inkBand + glowBand) * fade, outAlpha);
        }

        //模式 2：3D 立体 14 枚放射冲击尖刺冠（深黑紫锐利外轮廓破形 + 饱和电紫刃身 + 极细炽亮中脊）。
        float4 modeBlastSpikes(v2f i)
        {
            float t = saturate(_Progress);
            float across = i.uv.x;
            float along = i.uv.y;
            float bladeSeed = i.color.r;

            float localT = saturate((t - bladeSeed * 0.07) / max(1.0 - bladeSeed * 0.07, 0.25));
            float4 n = tex2D(_NoiseAtlasTex, float2(across * 1.4 + bladeSeed * 1.7, along * 1.8 - _EffectTime * 3.4));
            float4 pat = tex2D(_SlashPatternTex, float2(across, along * 1.4 - localT * 1.5 + bladeSeed));

            float xCenter = abs(across * 2.0 - 1.0);
            float taper = lerp(0.96, 0.06, pow(max(along, 0.0001), 0.70));
            float outerShape = (1.0 - smoothstep(taper * 0.62, taper, xCenter)) * smoothstep(0.0, 0.08, along) * (1.0 - smoothstep(0.88, 1.0, along));
            float innerShape = (1.0 - smoothstep(taper * 0.28, taper * 0.68, xCenter)) * outerShape;

            //光浪从根部向外高速冲刷并在后半程碎裂成焰针。
            float wave = smoothstep(localT * 0.90 - 0.42, localT * 0.90 + 0.12, along);
            float erosion = smoothstep(lerp(0.04, 0.86, localT), lerp(0.18, 0.98, localT), pat.g * 0.52 + n.g * 0.48 + (1.0 - xCenter) * 0.35);
            float mask = outerShape * wave * erosion;
            float spine = exp2(-pow(xCenter / max(taper * 0.24, 0.03), 2.0)) * mask * (0.6 + 0.6 * n.g);

            float fade = smoothstep(0.0, 0.04, localT) * (1.0 - smoothstep(0.55, 1.0, localT)) * _Color.a * i.color.a;
            float3 darkInk = float3(0.014, 0.003, 0.045);
            float3 body = lerp(_Color.rgb * 0.88, _SecondaryColor.rgb * 1.15, saturate(along * 0.65 + n.g * 0.4));
            float3 hot = lerp(_SecondaryColor.rgb, float3(1.0, 0.95, 1.0), 0.68) * 1.85;

            float3 col = lerp(darkInk, body, innerShape * 0.92) + hot * spine;
            col *= _Intensity;

            //强暗墨描边保持高不透明度，在亮沙漠和亮穹顶外围形成极具攻击性的尖锐剪影！
            float outAlpha = saturate(mask * 0.90 * (1.0 - spine * 0.62)) * fade;
            return float4(col * mask * fade, outAlpha);
        }

        //模式 3：3D 立体体积感幽焰穹顶（厚重墨黑紫烟壳主导层次 + 锐利电紫/冰青 Voronoi 裂脉 + 细锐 3D 菲涅尔光边）。
        float4 modePlumeDome(v2f i)
        {
            float t = saturate(_Progress);
            float3 nrm = normalize(i.localNormal + float3(0.0, 0.0001, 0.0));
            float ndotv = saturate(abs(nrm.y));
            float fresnel = pow(max(1.0 - ndotv, 0.0001), 2.35);

            float2 uvA = i.uv * float2(3.0, 1.6) + float2(_Seed * 0.41, -_EffectTime * 0.80 - t * 0.55);
            float4 atlasA = tex2D(_NoiseAtlasTex, uvA);
            float2 uvB = i.uv * float2(5.2, 2.8) + float2(-_Seed * 0.29 + (atlasA.b - 0.5) * 0.24 * _Distortion, -_EffectTime * 1.35 - t * 0.95);
            float4 atlasB = tex2D(_NoiseAtlasTex, uvB);

            float smokeField = atlasA.b * 0.56 + atlasB.r * 0.44;
            //仅在真正尖锐的细胞裂隙处发光（pow 提纯），其余 75% 保持深沉墨紫卷烟体块！
            float rawVeins = saturate(atlasA.g * 0.55 + atlasB.g * 0.72);
            float crackVeins = pow(max(smoothstep(0.48, 0.94, rawVeins), 0.0001), 1.75);
            float heightGrad = saturate(i.localPos.y * 1.25 + 0.10);

            float dissolve = lerp(0.06, 0.92, pow(max(t, 0.0001), 1.08));
            float bodyMask = smoothstep(dissolve - 0.14, dissolve + 0.08, smokeField * 0.70 + atlasB.a * 0.30 + (1.0 - t) * 0.26);
            float mask = bodyMask * (0.30 + 0.70 * smoothstep(0.04, 0.32, ndotv));

            //热核仅在爆发前 20% 迅速闪烁，之后立刻呈现厚重深紫墨烟与锐利裂纹的绝美层次！
            float heat = pow(max(1.0 - t, 0.0001), 1.65);
            float fissureGlow = crackVeins * (0.45 + 0.85 * heat);
            float rimGlow = fresnel * (0.35 + 0.75 * atlasB.r) * (0.45 + 0.65 * heat);
            float initialFlash = exp2(-t * 20.0) * ndotv * 0.75;

            //暗墨黑紫主色调 -> 饱和皇家紫内晕 -> 锐利冰蓝/薰衣草电浆裂脉。
            float3 obsidianSmoke = lerp(float3(0.012, 0.004, 0.036), _Color.rgb * 0.26, saturate(smokeField * 0.55 + heightGrad * 0.35));
            float3 violetFire = _Color.rgb * (0.55 + 0.65 * heat);
            float3 veinHot = lerp(_SecondaryColor.rgb * 1.35, float3(1.0, 0.94, 1.0), 0.48) * 1.75;

            float3 col = obsidianSmoke;
            col = lerp(col, violetFire, saturate(rimGlow * 0.85 + crackVeins * 0.5));
            col += veinHot * (fissureGlow * 1.05 + rimGlow * 0.55 + initialFlash);
            col *= _Intensity * i.color.rgb;

            float fade = smoothstep(0.0, 0.04, t) * (1.0 - smoothstep(0.68, 1.0, t)) * _Color.a * i.color.a;
            //保持高不透明度让墨紫幽烟真实遮盖底层亮光与亮沙地，仅极亮裂隙略微偏向加色。
            float outAlpha = saturate(mask * lerp(0.92, 0.52, saturate(fissureGlow * 0.8))) * fade;
            return float4(col * mask * fade, outAlpha);
        }

        //模式 4：地面虚空裂纹 + 震尼冷峻几何铭文环（焦黑地坑衬底 + 紫电地裂 + 锐利不刺眼的铭文线条）。
        float4 modeGroundRune(v2f i)
        {
            float t = saturate(_Progress);
            float2 p = i.uv * 2.0 - 1.0;
            float r = length(p);

            float rot = _EffectTime * 0.45 + _Seed;
            float s = sin(rot), c = cos(rot);
            float2 rotUv = float2(p.x * c - p.y * s, p.x * s + p.y * c) * 0.5 + 0.5;

            float4 polarStatic = tex2D(_PolarVfxTex, i.uv);
            float4 polarRot = tex2D(_PolarVfxTex, rotUv);
            float4 n = tex2D(_NoiseAtlasTex, i.uv * 2.2 + float2(_Seed, -_EffectTime * 0.35));

            float crackReveal = 1.0 - smoothstep(t * 3.0, t * 3.0 + 0.16, r);
            float cracks = pow(max(polarStatic.b, 0.0001), 1.25) * crackReveal;
            float rune = pow(max(polarRot.a, 0.0001), 1.35) * smoothstep(0.0, 0.07, t) * (1.0 - smoothstep(0.42, 0.94, t));
            float scorch = exp2(-r * r * 3.2) * (0.58 + 0.42 * n.b) * (1.0 - smoothstep(0.55, 1.0, t));
            float heat = pow(max(1.0 - t, 0.0001), 1.6);

            float3 darkScorch = float3(0.010, 0.003, 0.028);
            float3 crackCol = lerp(_Color.rgb * 0.95, lerp(_SecondaryColor.rgb * 1.2, float3(1.0, 0.94, 1.0), 0.5) * 1.55, heat * saturate(cracks * 1.2));
            float3 runeCol = lerp(_Color.rgb * 0.85, _SecondaryColor.rgb * 1.15, 0.45 + 0.45 * n.g) * (0.85 + heat * 0.45);

            float fade = (1.0 - smoothstep(0.62, 1.0, t)) * (1.0 - smoothstep(0.88, 1.0, r)) * _Color.a * i.color.a;
            float3 col = darkScorch * scorch + crackCol * cracks * 1.05 + runeCol * rune * 0.82;
            col *= _Intensity * i.color.rgb;

            float energy = saturate(cracks * heat * 0.8 + rune * 0.45);
            float cov = saturate(scorch * 0.85 + cracks * 0.95 + rune * 0.85);
            float outAlpha = saturate(scorch * 0.84 * (1.0 - energy * 0.45) + cracks * 0.42 + rune * 0.25) * fade;
            return float4(col * cov * fade, outAlpha);
        }

        //模式 5：3D 立体音爆锥壳（清晰半透明 3D 锥面风压肋条 + 墨紫裙边 + 锐利前端破风环）。
        float4 modeMachCone(v2f i)
        {
            float t = saturate(_Progress);
            float around = i.uv.x;
            float along = i.uv.y;

            float3 nrm = normalize(i.localNormal + float3(0.0, 0.0001, 0.0));
            float fresnel = pow(max(1.0 - saturate(abs(nrm.y)), 0.0001), 1.65);

            float4 pat = tex2D(_SlashPatternTex, float2(along, around * 2.0 - _EffectTime * 3.6 + _Seed));
            float4 n = tex2D(_NoiseAtlasTex, float2(around * 3.0 + _Seed * 0.3, along * 2.2 - _EffectTime * 4.4));

            float noseRim = exp2(-pow((along - 0.12) * 12.0, 2.0));
            float windNeedles = (pat.a * 0.72 + n.g * 0.45) * smoothstep(0.04, 0.24, along) * (1.0 - smoothstep(0.65, 0.98, along));
            float erosion = smoothstep(lerp(0.12, 0.85, t), lerp(0.32, 0.98, t), windNeedles + noseRim * 0.65 + fresnel * 0.42);
            float env = smoothstep(0.0, 0.08, along) * (1.0 - smoothstep(0.72, 1.0, along));

            float fade = smoothstep(0.0, 0.07, t) * (1.0 - smoothstep(0.55, 1.0, t)) * _Color.a * i.color.a;
            float3 ink = float3(0.015, 0.004, 0.05);
            float3 mid = lerp(_Color.rgb * 0.88, _SecondaryColor.rgb * 1.15, saturate(fresnel * 0.65 + n.g * 0.45));
            float3 hot = lerp(_SecondaryColor.rgb, float3(1.0, 0.95, 1.0), 0.65) * 1.65;

            float rimEnergy = saturate(noseRim * 0.85 + fresnel * windNeedles * 0.85);
            float3 col = lerp(ink, mid, saturate(windNeedles * 0.75 + fresnel * 0.55)) + hot * rimEnergy;
            col *= _Intensity * i.color.rgb;

            float mask = env * erosion;
            float outAlpha = saturate(mask * 0.72 * (1.0 - rimEnergy * 0.55)) * fade;
            return float4(col * mask * fade, outAlpha);
        }

        //模式 6：3D 空间撕裂瞬移裂隙与跃迁斩光束（极致漆黑虚空撕裂内核 + 锐利紫电/冰青锯齿撕裂边）。
        float4 modePhaseRift(v2f i)
        {
            float t = saturate(_Progress);
            float across = i.uv.x * 2.0 - 1.0;
            float along = i.uv.y;

            float4 n = tex2D(_NoiseAtlasTex, float2(across * 1.2 + _Seed, along * 2.6 - _EffectTime * 4.2));
            float4 pat = tex2D(_SlashPatternTex, float2(saturate(abs(across)), along * 2.0 - _EffectTime * 3.5));

            float openCurve = smoothstep(0.0, 0.14, t) * (1.0 - smoothstep(0.32, 1.0, t));
            float ends = pow(max(saturate(sin(along * 3.14159265)), 0.0001), 0.60);
            float width = max(0.07, ends * (0.30 + 0.66 * openCurve));
            float distortedX = abs(across + (n.r - 0.5) * 0.22 * _Distortion);
            float d = distortedX / width;

            //宽大明确的漆黑虚空撕裂口，完全压暗底下任何场景光与铭文，只留锐利外沿电弧！
            float voidCore = 1.0 - smoothstep(0.42, 0.62, d);
            float electricEdge = exp2(-pow((d - 0.68) * 9.0, 2.0)) * (0.65 + 0.65 * n.g);
            float outerAura = exp2(-pow((d - 0.82) * 3.8, 2.0)) * (0.45 + 0.55 * pat.g) * (1.0 - smoothstep(0.95, 1.45, d)) * (1.0 - voidCore);

            float3 pitchVoid = float3(0.005, 0.001, 0.016);
            float3 violet = lerp(_Color.rgb * 1.05, _SecondaryColor.rgb * 1.25, n.g);
            float3 hot = lerp(_SecondaryColor.rgb, float3(1.0, 0.94, 1.0), 0.68) * 1.75;

            float3 col = pitchVoid * voidCore + violet * outerAura * 0.95 + hot * electricEdge;
            col *= lerp(1.0, _Intensity, 1.0 - voidCore);
            col *= i.color.rgb;

            float fade = smoothstep(0.0, 0.05, t) * (1.0 - smoothstep(0.75, 1.0, t)) * _Color.a * i.color.a * ends;
            float coverage = saturate(voidCore + electricEdge + outerAura);
            float outAlpha = saturate(voidCore * 0.97 + outerAura * 0.55 + electricEdge * 0.22) * fade;
            return float4(col * coverage * fade, outAlpha);
        }

        //按模式索引分发至对应 3D 特效着色分支。
        float4 frag(v2f i) : SV_Target
        {
            if (_Mode < 0.5) return modeCrossFlash(i);
            if (_Mode < 1.5) return modeShockRing(i);
            if (_Mode < 2.5) return modeBlastSpikes(i);
            if (_Mode < 3.5) return modePlumeDome(i);
            if (_Mode < 4.5) return modeGroundRune(i);
            if (_Mode < 5.5) return modeMachCone(i);
            return modePhaseRift(i);
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            ENDCG
        }
    }
    Fallback Off
}
