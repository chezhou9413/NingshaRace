Shader "NingshaRace/Zhenni/Bladebearer/Particles"
{
    Properties
    {
        _Color ("颜色与透明度", Color) = (0.7,0.4,1,1)
        _Additive ("光束叠加比例", Range(0,1)) = 0
        _BloomIntensity ("辉光强度", Range(0,2)) = 0.9
        _BloomThreshold ("亮部阈值", Range(0,1)) = 0.5
        [HideInInspector] _BloomCapture ("辉光捕获", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual
        Blend One OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"
        half4 _Color;
        float _Additive, _BloomIntensity, _BloomThreshold, _BloomCapture;
        struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
        struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

        //直接使用每颗粒子的实际顶点，不绘制任何静态粒子底图。
        v2f vert(appdata v)
        {
            v2f o;
            o.vertex = UnityObjectToClipPos(v.vertex);
            o.uv = v.uv;
            o.color = v.color;
            return o;
        }

        //多形态商业级幽焰粒子：锐利菱形碎晶与弯曲流星火星，兼备深紫暗尾与 HDR 白紫亮核。
        half4 spark(v2f i)
        {
            //通过 UV.x 区分普通弯曲火屑 (0..1) 与菱形尖锐灵晶 (2..3)。
            bool shard = i.uv.x > 1.5;
            float u = shard ? i.uv.x - 2.0 : i.uv.x;
            float along = saturate(i.uv.y);

            if (shard)
            {
                float x = (u - 0.5) * 2.0;
                float y = (along - 0.55) * 2.0;
                //尖锐风筝形灵能碎片：前端短锐、尾端拖长收尖。
                float profile = abs(x) * 1.35 + (y > 0.0 ? y * 1.45 : -y * 0.72);
                float aa = max(fwidth(profile), 0.08);
                float shape = 1.0 - smoothstep(0.88 - aa, 0.88 + aa, profile);
                float core = exp2(-profile * profile * 6.5);
                float halo = exp2(-profile * profile * 2.0) * 0.32;
                half alpha = saturate(shape + halo) * i.color.a * _Color.a;
                half3 ink = half3(0.03, 0.008, 0.09);
                half3 body = lerp(ink, _Color.rgb * 1.25, smoothstep(0.15, 0.65, 1.0 - profile));
                half3 hot = half3(1.0, 0.94, 1.0) * (2.6 + _BloomIntensity * 0.9);
                half3 col = lerp(body, hot, saturate(core * 1.2)) * i.color.rgb;
                return half4(col, alpha);
            }

            float bend = sin(along * 5.0) * (1.0 - along) * 0.16;
            float across = (u - 0.5) * 2.0 - bend;
            float width = max(pow(max(saturate(sin(along * 3.14159265)), 0.0001), 0.62) * lerp(0.22, 1.05, along), 0.001);
            float edge = abs(across) / width;
            float aa2 = max(fwidth(edge), 0.10);
            float silhouette = 1.0 - smoothstep(1.0 - aa2, 1.0 + aa2, edge);
            float ends = smoothstep(0.0, 0.10, along) * (1.0 - smoothstep(0.82, 1.0, along));
            float halo2 = exp2(-edge * edge * 2.4) * 0.28 * ends;
            half alpha2 = saturate(silhouette * ends + halo2) * i.color.a * _Color.a;
            float core2 = exp2(-across * across * 22.0 - (along - 0.68) * (along - 0.68) * 30.0);
            half3 tailCol = lerp(half3(0.06, 0.015, 0.16), _Color.rgb * 1.15, smoothstep(0.08, 0.55, along));
            half3 hot2 = half3(1.0, 0.92, 1.0) * (2.2 + _BloomIntensity * 0.85);
            half3 color = lerp(tailCol, hot2, saturate(core2 * 1.1)) * i.color.rgb;
            return half4(color, alpha2);
        }

        //单 Pass 提交预乘线性 HDR 颜色，亮核进入 Layer 28 Bloom，暗尾保留轮廓反差。
        half4 frag(v2f i) : SV_Target
        {
            half4 c = spark(i);
            float brightness = max(c.r, max(c.g, c.b));
            if (_BloomCapture < 0.5)
            {
                float outAlpha = c.a * lerp(0.75, 0.16, saturate(brightness * 0.45 + _Additive * 0.5));
                return half4(c.rgb * c.a, outAlpha);
            }
            float knee = max(_BloomThreshold * 0.5, 0.0001);
            float soft = clamp(brightness - _BloomThreshold + knee, 0.0, 2.0 * knee);
            soft = soft * soft / (4.0 * knee);
            float contribution = max(brightness - _BloomThreshold, soft) / max(brightness, 0.0001);
            return half4(c.rgb * c.a * contribution * _BloomIntensity, c.a * (1.0 - _Additive));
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
