Shader "NingshaRace/Zhenni/Bladebearer/PhaseEmbers"
{
    Properties
    {
        _MainTex ("实体轮廓", 2D) = "white" {}
        _DisplacementTex ("循环置换图 RG", 2D) = "gray" {}
        _NoiseAtlasTex ("多通道无缝噪声图", 2D) = "gray" {}
        _Color ("颜色与透明度", Color) = (1,1,1,1)
        _PhaseAge ("阶段经过秒数", Float) = 0
        _PhaseDuration ("剥离或聚合秒数", Float) = 0.2
        _PhaseLifetime ("火屑存活秒数", Float) = 0.9
        _PhaseAssemble ("聚合方向", Float) = 0
        _PhaseInitial ("起始剥离进度", Float) = 0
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
            #pragma vertex emberVert
            #pragma fragment emberFrag
            #include "BladebearerFlameCommon.cginc"
            float _PhaseAge, _PhaseDuration, _PhaseLifetime, _PhaseAssemble, _PhaseInitial;
            struct emberInput { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 corner : TEXCOORD1; };
            struct emberOutput { float4 vertex : SV_POSITION; float2 source : TEXCOORD0; float2 uv : TEXCOORD1; float2 life : TEXCOORD2; };

            //瞬移与死亡的灵魂碎片：旋涡卷动脱离或高速聚拢，拖出长锐紫白灵焰微刃。
            emberOutput emberVert(emberInput v)
            {
                emberOutput o;
                float field = phaseField(v.uv);
                float2 seed = tex2Dlod(_DisplacementTex, float4(v.uv * 11.9 + 0.73, 0, 0)).rg;
                float age = _PhaseAssemble > 0.5 ? (1.0 - field) * _PhaseDuration - _PhaseAge
                    : _PhaseAge - saturate((field - _PhaseInitial) / max(1.0 - _PhaseInitial, 0.001)) * _PhaseDuration;
                float lifetime = _PhaseAssemble > 0.5 ? _PhaseDuration : _PhaseLifetime * lerp(0.65, 1.05, seed.x);
                float travel = max(age, 0.0);
                float2 noise = tex2Dlod(_DisplacementTex, float4(v.uv * 3.1 + float2(travel * 0.36, -travel * 0.52), 0, 0)).rg;
                float2 initialNoise = tex2Dlod(_DisplacementTex, float4(v.uv * 3.1, 0, 0)).rg;

                //加入轻微旋涡角动量，让聚合与消散呈现吸积与飞升的商业动感。
                float2 radial = v.uv - 0.5;
                float2 swirl = float2(-radial.y, radial.x) * (travel * (_PhaseAssemble > 0.5 ? 0.95 : 0.42));
                float2 direction = normalize(float2(seed.x - 0.5, 0.24 + seed.y));
                float2 drift = direction * travel * 0.44 + (noise - initialNoise) * 0.42 + swirl;
                if (_PhaseAssemble > 0.5) drift += radial * travel * 1.45;
                float2 velDir = normalize(direction + swirl * 1.2 + float2(0.0001, 0.0001));
                float2 side = float2(-velDir.y, velDir.x);

                float size = lerp(0.0042, 0.0115, seed.x * seed.x);
                float shrink = _PhaseAssemble > 0.5 ? lerp(0.65, 1.15, saturate(age / max(lifetime, 0.001)))
                    : lerp(1.15, 0.25, saturate(age / max(lifetime, 0.001)));
                float2 corner = (v.corner - 0.5) * 2.0;
                float stretch = lerp(2.6, 5.4, seed.y);
                float2 fragmentPosition = v.vertex.xz + drift + (side * corner.x + velDir * corner.y * stretch) * size * shrink;
                o.vertex = UnityObjectToClipPos(float4(fragmentPosition.x, v.vertex.y, fragmentPosition.y, 1.0));
                o.source = v.uv;
                o.uv = v.corner;
                float fade = smoothstep(0.0, 0.045, age) * (1.0 - smoothstep(lifetime * 0.38, lifetime, age));
                if (_PhaseAssemble > 0.5) fade = smoothstep(0.0, 0.035, _PhaseAge) * smoothstep(0.0, 0.045, age);
                if (_PhaseAssemble < 0.5) fade *= step(_PhaseInitial, field);
                o.life = float2(fade, seed.y);
                return o;
            }

            //透明空白处不产生粒子；暗墨边+炽白紫电核心打造破碎甲胄燃成幽焰的奢华质感。
            half4 emberFrag(emberOutput i) : SV_Target
            {
                float along, flameTime;
                float2 sourceUV = displacedUV(i.source, along, flameTime);
                clip(min(min(sourceUV.x, sourceUV.y), min(1.0 - sourceUV.x, 1.0 - sourceUV.y)));
                half4 source = tex2D(_MainTex, sourceUV) * _Color;
                clip(source.a - 0.12);
                clip(i.life.x - 0.001);

                float y = i.uv.y;
                float x = (i.uv.x - 0.5) * 2.0 - sin(y * 5.0) * (1.0 - y) * 0.14;
                float width = max(pow(max(saturate(sin(y * 3.14159265)), 0.0001), 0.6) * lerp(0.24, 1.05, y), 0.001);
                float edge = abs(x) / width;
                float shape = 1.0 - smoothstep(0.62, 1.12, edge);
                float core = exp2(-x * x * 24.0 - (y - 0.68) * (y - 0.68) * 28.0);
                float halo = exp2(-edge * edge * 2.4) * 0.26;
                float ends = smoothstep(0.0, 0.10, y) * (1.0 - smoothstep(0.84, 1.0, y));
                half alpha = source.a * i.life.x * ends * saturate(shape + halo);

                half3 darkTail = half3(0.04, 0.008, 0.12);
                half3 midViolet = lerp(half3(0.62, 0.12, 1.35), half3(0.45, 0.82, 1.45), step(0.82, i.life.y) * 0.55);
                half3 hotCore = half3(1.9, 1.55, 2.55);
                half3 color = lerp(darkTail, midViolet, smoothstep(0.10, 0.52, y));
                color = lerp(color, hotCore, saturate(core * 1.15));
                color *= lerp(0.9, 1.95, step(0.68, i.life.y));

                half outAlpha = alpha * lerp(0.74, 0.18, saturate(core * 0.9));
                return half4(color * alpha, outAlpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
