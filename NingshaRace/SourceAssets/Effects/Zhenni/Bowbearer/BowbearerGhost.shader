Shader "NingshaRace/Zhenni/Bowbearer/Ghost"
{
    Properties
    {
        _Color ("紫焰颜色与亮度", Color) = (0.7,0.38,1,1)
        _SecondaryColor ("电浆高光色", Color) = (0.45,0.86,1,1)
        _Intensity ("发光强度", Float) = 1
        _DisplacementTex ("流动噪声", 2D) = "gray" {}
        _NoiseAtlasTex ("多通道无缝噪声图", 2D) = "gray" {}
        _SlashPatternTex ("刀光与焰舌图", 2D) = "gray" {}
        _PolarVfxTex ("极坐标星芒与铭文图", 2D) = "gray" {}
        _EffectTime ("游戏时间", Float) = 0
        _Distortion ("扰动", Float) = 0.65
        _Glow ("辉光", Float) = 1.2
        _Mode ("模式", Float) = 0
        _Progress ("进度", Float) = 0
        _Seed ("相位", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Color, _SecondaryColor;
            sampler2D _DisplacementTex, _NoiseAtlasTex, _SlashPatternTex, _PolarVfxTex;
            float _Intensity, _EffectTime, _Distortion, _Glow, _Mode, _Progress, _Seed;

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

            //沿用地图和预览提交的实际网格与颜色。
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            //模式 0：双股/三股幽焰螺旋丝带，保留高辨识度立体编织感与电浆细脉。
            float4 trail(v2f i)
            {
                float across = i.uv.x * 2.0 - 1.0;
                float distU = i.uv.y;
                float fadeAge = saturate(i.color.a);

                float2 flow = float2(distU * 0.95 - _EffectTime * 2.4, across * 0.55 + _Seed * 0.37);
                float2 disp = tex2D(_DisplacementTex, flow).rg * 2.0 - 1.0;
                float4 atlas = tex2D(_NoiseAtlasTex, float2(i.uv.x * 1.15, distU * 0.85 - _EffectTime * 2.9));
                float4 pat = tex2D(_SlashPatternTex, float2(saturate(abs(across)), distU * 1.1 - _EffectTime * 3.1));

                float center = (disp.x * 0.14 + (atlas.r - 0.5) * 0.15) * _Distortion;
                float x = across - center;
                float ax = abs(x);

                float inkEnv = (1.0 - smoothstep(0.45, 0.95, ax)) * smoothstep(lerp(0.84, 0.12, fadeAge), lerp(0.96, 0.28, fadeAge), atlas.b * 0.55 + pat.g * 0.45 + (1.0 - ax) * 0.35);
                float core = exp2(-x * x * 88.0) * (0.78 + 0.32 * atlas.r);
                float ribbonFlame = exp2(-x * x * (8.5 + pat.g * 8.0)) * (0.55 + 0.60 * pat.g);
                float plasmaVein = exp2(-x * x * 20.0) * atlas.g * (0.60 + 0.50 * pat.b);
                float halo = exp2(-across * across * 4.0) * (1.0 - smoothstep(0.75, 1.0, abs(across)));

                float3 darkInk = float3(0.015, 0.004, 0.05);
                float3 violet = lerp(_Color.rgb * 1.05, _SecondaryColor.rgb * 1.25, saturate(plasmaVein * 0.7 + core * 0.35));
                float3 hot = lerp(_SecondaryColor.rgb, float3(1.0, 0.95, 1.0), 0.72) * (1.85 + _Glow * 0.65);

                float3 col = darkInk * inkEnv * 0.92;
                col = lerp(col, violet * (0.7 + 0.45 * atlas.r), saturate(ribbonFlame * 1.05));
                col += violet * (halo * _Glow * 0.20 + plasmaVein * (0.95 + _Glow * 0.35));
                col += hot * core;
                col *= _Intensity * i.color.rgb;

                float fade = fadeAge * _Color.a * (1.0 - smoothstep(0.78, 1.0, abs(across)));
                float brightAmt = saturate(core + plasmaVein * 0.55);
                float outAlpha = saturate(inkEnv * 0.84 * (1.0 - brightAmt * 0.68) + ribbonFlame * 0.22) * fade;
                return float4(col * saturate(inkEnv + ribbonFlame + core + halo * 0.45) * fade, outAlpha);
            }

            //模式 1：中心高速穿刺流光束。
            float4 coreBeam(v2f i)
            {
                float across = i.uv.x * 2.0 - 1.0;
                float distU = i.uv.y;
                float fadeAge = saturate(i.color.a);

                float4 atlas = tex2D(_NoiseAtlasTex, float2(i.uv.x * 1.2, distU * 1.35 - _EffectTime * 4.8));
                float4 pat = tex2D(_SlashPatternTex, float2(saturate(abs(across)), distU * 1.5 - _EffectTime * 5.2));
                float x = across + (atlas.r - 0.5) * 0.08 * _Distortion;
                float ax = abs(x);

                float darkBorder = exp2(-ax * ax * 10.0) * (1.0 - smoothstep(0.55, 0.98, ax));
                float needle = exp2(-ax * ax * 110.0);
                float slipstream = exp2(-ax * ax * 18.0) * (0.45 + 0.70 * pat.a + 0.40 * atlas.g);

                float3 ink = float3(0.014, 0.004, 0.048);
                float3 mid = lerp(_Color.rgb * 1.05, _SecondaryColor.rgb * 1.3, saturate(atlas.g * 0.6 + slipstream * 0.45));
                float3 hot = lerp(_SecondaryColor.rgb, float3(1.0, 0.96, 1.0), 0.76) * (2.0 + _Glow * 0.6);

                float3 col = ink * darkBorder + mid * slipstream + hot * needle;
                col *= _Intensity * i.color.rgb;

                float fade = fadeAge * _Color.a;
                float outAlpha = saturate(darkBorder * 0.82 * (1.0 - saturate(needle + slipstream * 0.35))) * fade;
                return float4(col * saturate(darkBorder + slipstream + needle) * fade, outAlpha);
            }

            //模式 2：挽弓蓄力汇聚魔阵（精细清晰铭文环 + 聚能吸流 + 宝石般锐利亮核，不糊成大白团）。
            float4 chargeHalo(v2f i)
            {
                float t = saturate(_Progress);
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                float angle = atan2(p.y, p.x);
                float ang01 = (angle + 3.14159265) / 6.2831853;

                float rot = -_EffectTime * 1.65 + _Seed;
                float s = sin(rot), c = cos(rot);
                float2 rotUv = float2(p.x * c - p.y * s, p.x * s + p.y * c) * 0.5 + 0.5;
                float4 polarRot = tex2D(_PolarVfxTex, rotUv);
                float4 polarStatic = tex2D(_PolarVfxTex, i.uv);

                float4 suction = tex2D(_NoiseAtlasTex, float2(ang01 * 4.0, r * 1.8 + _EffectTime * 2.4));
                float wisps = smoothstep(0.55, 0.92, suction.r * 0.6 + suction.g * 0.6) * smoothstep(0.14, 0.38, r) * (1.0 - smoothstep(0.72, 0.96, r));

                float rune = pow(max(polarRot.a, 0.0001), 1.35) * smoothstep(0.12, 0.85, t);
                float star = pow(max(polarStatic.g, 0.0001), 1.55) * smoothstep(0.35, 1.0, t);
                float centerOrb = exp2(-r * r * (68.0 - t * 18.0)) * (0.45 + 0.75 * t);
                float darkWell = exp2(-r * r * 12.0) * (1.0 - centerOrb * 0.85) * 0.65;

                float3 darkInk = float3(0.012, 0.003, 0.042);
                float3 mid = lerp(_Color.rgb * 0.95, _SecondaryColor.rgb * 1.25, saturate(t * 0.55 + suction.g * 0.45));
                float3 hot = lerp(_SecondaryColor.rgb, float3(1.0, 0.95, 1.0), 0.72) * (1.65 + _Glow * 0.45);

                float3 col = darkInk * darkWell + mid * (wisps * 0.72 + rune * 0.95) + hot * (star * 0.85 + centerOrb * 1.15);
                col *= _Intensity * i.color.rgb;

                float edge = 1.0 - smoothstep(0.88, 1.0, r);
                float fade = smoothstep(0.0, 0.12, t) * edge * _Color.a * i.color.a;
                float outAlpha = saturate(darkWell * 0.75 + rune * 0.35 + wisps * 0.25) * fade;
                return float4(col * fade, outAlpha);
            }

            //根据模式分发至螺旋、中心流光或蓄力法阵分支。
            float4 frag(v2f i) : SV_Target
            {
                if (_Mode < 0.5) return trail(i);
                if (_Mode < 1.5) return coreBeam(i);
                return chargeHalo(i);
            }
            ENDCG
        }
    }
    Fallback Off
}
