Shader "NingshaRace/Combat/MeleeFlameTrail"
{
    Properties
    {
        _Color ("颜色与透明度", Color) = (0.59,0.12,1,1)
        _SecondaryColor ("电浆高光色", Color) = (0.68,0.78,1,1)
        _Additive ("光束叠加比例", Range(0,1)) = 0.22
        _DisplacementTex ("刀光 RG 置换图", 2D) = "gray" {}
        _NoiseAtlasTex ("多通道无缝噪声图", 2D) = "gray" {}
        _SlashPatternTex ("刀光笔触与焰舌图", 2D) = "gray" {}
        _SlashTime ("刀光时间", Float) = 0
        _SlashDistortion ("刀光扰动", Range(0,2)) = 0.75
        _Glow ("柔光强度", Range(0,2)) = 0.9
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual
        Blend One OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"

        float4 _Color, _SecondaryColor;
        float _Additive, _Glow, _SlashTime, _SlashDistortion;
        sampler2D _DisplacementTex, _NoiseAtlasTex, _SlashPatternTex;

        struct appdata
        {
            float4 vertex : POSITION;
            float2 uv : TEXCOORD0;
            float4 color : COLOR;
        };

        struct v2f
        {
            float4 vertex : SV_POSITION;
            float2 uv : TEXCOORD0;
            float4 color : COLOR;
        };

        //沿用每层刀光与火屑的实际世界顶点。
        v2f vert(appdata v)
        {
            v2f o;
            o.vertex = UnityObjectToClipPos(v.vertex);
            o.uv = v.uv;
            o.color = v.color;
            return o;
        }

        //拖尾流星火屑：深紫暗尾高不透明度，炽亮菱形前端触发精细 Bloom。
        float4 spark(v2f i)
        {
            float along = saturate(i.uv.y);
            float bend = sin(along * 5.2 + i.color.r * 3.1) * (1.0 - along) * 0.16;
            float across = (i.uv.x - 0.5) * 2.0 - bend;
            float env = pow(max(saturate(sin(along * 3.14159265)), 0.0001), 0.55) * lerp(0.18, 1.05, along);
            float edge = abs(across) / max(env, 0.001);
            float aa = max(fwidth(edge), 0.10);
            float body = 1.0 - smoothstep(1.0 - aa, 1.0 + aa, edge);
            float ends = smoothstep(0.0, 0.09, along) * (1.0 - smoothstep(0.84, 1.0, along));

            float head = exp2(-across * across * 28.0 - (along - 0.72) * (along - 0.72) * 34.0);
            float rimHalo = exp2(-edge * edge * 2.4) * 0.25 * ends;
            float alpha = saturate(body * ends + rimHalo) * saturate(i.color.a) * _Color.a;

            float3 ink = float3(0.025, 0.006, 0.07);
            float3 mid = lerp(_Color.rgb * 0.85, _SecondaryColor.rgb * 1.15, smoothstep(0.25, 0.85, along));
            float3 hot = float3(1.0, 0.92, 1.0) * (1.55 + _Glow * 0.55);
            float3 col = lerp(ink, mid, smoothstep(0.08, 0.45, along) * body);
            col = lerp(col, hot, saturate(head * 1.1));
            col *= i.color.rgb;

            float outAlpha = alpha * lerp(0.88, 0.25, saturate(head * 0.9));
            return float4(col * alpha, outAlpha);
        }

        //主斩击立体紫焰月牙：厚重墨紫边缘衬托高饱和皇家紫焰、电浆丝脉与极细锋利刀脊，在亮沙地亦不发白。
        float4 primarySlash(v2f i)
        {
            float u = saturate(i.uv.x - 2.0);
            float v = i.uv.y;
            float ageAlpha = saturate(i.color.a);

            float2 flowUv = float2(u * 1.15, v * 2.1 - _SlashTime * 2.6);
            float4 nAtlas = tex2D(_NoiseAtlasTex, flowUv);
            float2 disp = (tex2D(_DisplacementTex, flowUv * 1.35).rg * 2.0 - 1.0) * (0.065 * _SlashDistortion);
            float2 patUv = float2(saturate(u + disp.x + (nAtlas.r - 0.5) * 0.085 * _SlashDistortion), v * 1.85 - _SlashTime * 2.2 + disp.y);
            float4 slashPat = tex2D(_SlashPatternTex, patUv);
            float4 detailAtlas = tex2D(_NoiseAtlasTex, float2(u * 2.2 - _SlashTime * 0.6, v * 3.8 - _SlashTime * 4.2));

            float erosionField = slashPat.g * 0.58 + nAtlas.r * 0.27 + detailAtlas.a * 0.15;
            float radialMask = smoothstep(0.04, 0.24, u) * (1.0 - smoothstep(0.91, 0.995, u));
            float dissolveThresh = lerp(0.86, 0.06, pow(max(ageAlpha, 0.0001), 0.72));
            float inkMask = smoothstep(dissolveThresh - 0.18, dissolveThresh + 0.03, erosionField * 0.94 + slashPat.r * 0.40) * radialMask;
            float flameMask = smoothstep(dissolveThresh - 0.02, dissolveThresh + 0.12, erosionField * 0.72 + slashPat.r * 0.52) * radialMask;

            //收窄为刀刃外沿的极细锐利白紫亮脊（避免宽白带糊掉紫焰细节）。
            float edgeProfile = exp2(-pow((u - 0.87 + (nAtlas.r - 0.5) * 0.028) * 24.0, 2.0));
            float leadingCrest = edgeProfile * (0.72 + 0.35 * slashPat.r) * smoothstep(0.16, 0.62, ageAlpha);
            float speedStreaks = smoothstep(0.48, 0.90, slashPat.r) * smoothstep(0.18, 0.80, u) * (1.0 - smoothstep(0.86, 0.96, u));
            float veins = pow(max(saturate(slashPat.b * 0.62 + detailAtlas.g * 0.52), 0.0001), 1.35) * flameMask * smoothstep(0.22, 0.88, u);
            float emberCrumbs = smoothstep(0.78, 0.94, detailAtlas.a) * smoothstep(dissolveThresh - 0.24, dissolveThresh + 0.02, erosionField) * radialMask * (1.0 - flameMask);

            float3 darkInk = float3(0.014, 0.003, 0.046);
            float3 deepViolet = _Color.rgb * 0.48;
            float3 vividViolet = lerp(_Color.rgb * 0.95, _SecondaryColor.rgb * 1.12, saturate(speedStreaks * 0.55 + veins * 0.65));
            float3 hotCore = lerp(_SecondaryColor.rgb, float3(1.0, 0.94, 1.0), 0.70) * (1.65 + _Glow * 0.55);

            float3 col = darkInk * inkMask;
            col = lerp(col, deepViolet, flameMask * 0.86);
            col += vividViolet * (speedStreaks * 0.58 + veins * (0.95 + _Glow * 0.35)) * flameMask;
            col += hotCore * (leadingCrest * 1.15 + veins * veins * 0.45 + emberCrumbs * 0.75);
            //轻度钳制顶点倍率，防止重斧 1.65x 叠加成纯白过曝。
            col *= lerp(float3(1.0, 1.0, 1.0), i.color.rgb, 0.55);

            float energy = saturate(leadingCrest + veins * 0.55 + emberCrumbs);
            float coverage = saturate(inkMask * 0.95 + flameMask * 0.45 + leadingCrest * 0.5 + emberCrumbs * 0.65) * _Color.a;
            float outAlpha = saturate(inkMask * 0.90 * (1.0 - energy * 0.48) + flameMask * 0.42) * _Color.a;
            return float4(col * coverage, outAlpha);
        }

        //深渊墨焰底衬弧：高不透明度漆黑墨紫卷烟轮廓，在亮沙漠背景下牢牢托住整个刀光。
        float4 inkUnderSweep(v2f i)
        {
            float u = saturate(i.uv.x - 4.0);
            float v = i.uv.y;
            float ageAlpha = saturate(i.color.a);

            float4 smoke = tex2D(_NoiseAtlasTex, float2(u * 1.4, v * 1.9 - _SlashTime * 1.7));
            float4 lick = tex2D(_SlashPatternTex, float2(u, v * 1.6 - _SlashTime * 1.9));
            float shape = smoothstep(0.03, 0.28, u) * (1.0 - smoothstep(0.82, 0.99, u));
            float maskField = smoke.b * 0.55 + lick.g * 0.45;
            float thresh = lerp(0.88, 0.12, pow(max(ageAlpha, 0.0001), 0.75));
            float mask = smoothstep(thresh - 0.14, thresh + 0.08, maskField) * shape;

            float rimBurn = smoothstep(thresh - 0.06, thresh + 0.05, maskField) * (1.0 - smoothstep(thresh + 0.05, thresh + 0.22, maskField)) * shape;
            float3 inkCol = float3(0.010, 0.002, 0.032) + _Color.rgb * (0.12 * smoke.r + 0.45 * rimBurn);
            float alpha = mask * _Color.a * 0.92;
            return float4(inkCol * alpha, alpha);
        }

        //外延剑气/斧气速度丝弧：纤细高饱和电紫与淡青速度针。
        float4 outerQiArc(v2f i)
        {
            float u = saturate(i.uv.x - 6.0);
            float v = i.uv.y;
            float ageAlpha = saturate(i.color.a);

            float4 pat = tex2D(_SlashPatternTex, float2(u, v * 2.4 - _SlashTime * 3.8));
            float4 n = tex2D(_NoiseAtlasTex, float2(u * 2.0, v * 3.2 - _SlashTime * 4.5));
            float env = smoothstep(0.05, 0.26, u) * (1.0 - smoothstep(0.72, 0.99, u));
            float whip = smoothstep(0.50, 0.90, pat.a * 0.65 + n.g * 0.55) * env;
            float arcLine = exp2(-pow((u - 0.34 + (n.r - 0.5) * 0.11) * 20.0, 2.0)) * (0.45 + 0.55 * n.g);
            float fade = pow(max(ageAlpha, 0.0001), 1.2);

            float intensity = saturate(whip * 0.75 + arcLine * 0.95) * fade;
            float3 col = lerp(_Color.rgb * 0.95, lerp(_SecondaryColor.rgb, float3(1.0, 0.95, 1.0), 0.55), saturate(arcLine + n.g * 0.5));
            col *= (1.05 + _Glow * 0.55);
            return float4(col * intensity * _Color.a, intensity * 0.22 * _Color.a);
        }

        //通过 UV.x 区间单次 DrawCall 合并火屑、主刀光、墨焰底衬与外延剑气。
        float4 frag(v2f i) : SV_Target
        {
            if (i.uv.x < 1.5) return spark(i);
            if (i.uv.x < 3.5) return primarySlash(i);
            if (i.uv.x < 5.5) return inkUnderSweep(i);
            return outerQiArc(i);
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
