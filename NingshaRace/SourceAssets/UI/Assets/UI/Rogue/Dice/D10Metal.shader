//往昔之路十面金属骰子着色器，适配标准 UI 图集与顶点3D光色输入
Shader "NingshaRace/Rogue/D10Metal"
{
    Properties
    {
        _MainTex ("Dice Atlas", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Color;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 texcoord : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 texcoord : TEXCOORD0;
                float4 color : COLOR;
            };

            //变换顶点并传递图集坐标与3D面法线光色
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            //计算风蚀古铜拉丝、浅浮雕亮部、冷暖边缘与金属倒角光
            float4 frag(v2f i) : SV_Target
            {
                float4 texCol = tex2D(_MainTex, i.texcoord);
                float3 albedo = texCol.rgb;
                float texLum = dot(albedo, float3(0.299, 0.587, 0.114));
                float texMax = max(albedo.r, max(albedo.g, albedo.b));

                //5列2行图集单格坐标，菱形面顶点位于(.5,.96)(.96,.5)(.5,.04)(.04,.5)
                float2 gridPos = i.texcoord * float2(5.0, 2.0);
                float2 cellOrigin = floor(gridPos);
                float2 localUv = frac(gridPos);
                float2 p = localUv - float2(0.5, 0.5);
                float l1 = (abs(p.x) + abs(p.y)) / 0.46;
                float edgeDist = saturate(1.0 - l1);

                //四条菱形边的平滑外法线，角点自然过渡避免硬切锯齿
                float2 rawBevelDir = float2(p.x / (abs(p.x) + 0.028), p.y / (abs(p.y) + 0.028));
                float2 bevelDir = rawBevelDir * rsqrt(dot(rawBevelDir, rawBevelDir) + 1e-5);
                float2 keyDir = float2(-0.56, 0.8285);

                //保护内侧高亮雕刻数字，避免拉丝和冷暖染色压暗或污染字形
                float innerField = 1.0 - smoothstep(0.70, 0.92, l1);
                float numeralMask = saturate(smoothstep(0.54, 0.82, max(texLum, texMax * 0.92)) * innerField);
                float bodyMask = 1.0 - numeralMask;

                //从上层3D动态法线写入的顶点光色提取明暗强度与克制色偏
                float3 vCol = i.color.rgb;
                float vLum = dot(vCol, float3(0.299, 0.587, 0.114));
                float vPeak = max(vCol.r, max(vCol.g, vCol.b));
                float lightStrength = saturate(lerp(vLum, vPeak, 0.35));
                float lightRoot = sqrt(lightStrength + 1e-5);
                float activeFace = saturate(lightStrength * 10.0);
                float shadowFactor = (1.0 - lightStrength) * activeFace;

                //中性染色：铜面保留轻微光色倾向，高亮雕刻数字保持干净本色
                float3 rawChroma = clamp(vCol / max(vLum, 0.001), float3(0.74, 0.74, 0.74), float3(1.30, 1.30, 1.30));
                float3 bodyTint = lerp(float3(1.0, 1.0, 1.0), rawChroma, 0.45);
                float3 numeralTint = lerp(float3(1.0, 1.0, 1.0), rawChroma, 0.10);
                float3 surfaceTint = lerp(bodyTint, numeralTint, numeralMask);

                //抬升暗面下限同时保留3D面间明暗差，避免背光面过暗发闷
                float bodyCurve = lerp(lightStrength, lightRoot, 0.34);
                float numeralCurve = lerp(lightStrength, lightRoot, 0.45);
                float bodyLight = lerp(0.24, 1.06, bodyCurve) * activeFace;
                float numeralLight = lerp(0.46, 1.04, numeralCurve) * activeFace;
                float faceLight = lerp(bodyLight, numeralLight, numeralMask);

                float3 neutralBase = lerp(albedo, float3(texLum, texLum, texLum) * float3(1.03, 0.99, 0.94), 0.08 * bodyMask);
                float3 litColor = neutralBase * surfaceTint * faceLight;

                //往昔之路主色调：赭金、骨白、松石、冷青夜色与克制的暗紫
                float3 colOchreGold = float3(0.86, 0.67, 0.38);
                float3 colBoneWhite = float3(0.95, 0.91, 0.83);
                float3 colTurquoise = float3(0.36, 0.72, 0.72);
                float3 colNightCyan = float3(0.28, 0.56, 0.64);
                float3 colMutedPurple = float3(0.46, 0.37, 0.58);

                //背光铜面补入冷青沙漠夜色与微量紫灰环境光
                float nightGrad = smoothstep(0.0, 1.0, 0.5 - p.y);
                float3 nightAmbient = lerp(float3(0.18, 0.33, 0.36), float3(0.26, 0.23, 0.34), nightGrad);
                litColor += nightAmbient * (0.14 * shadowFactor * bodyMask * (0.55 + 0.45 * texLum));

                //拉丝金属：斜向平滑谐波细纹与随受光微移的各向异性丝光带
                float2 brushDir = float2(0.9135, 0.4067);
                float2 brushOrtho = float2(-0.4067, 0.9135);
                float along = dot(p, brushDir);
                float across = dot(p, brushOrtho);

                float grain1 = sin(across * 74.0 + along * 4.2);
                float grain2 = sin(across * 128.0 - along * 6.8 + 1.37);
                float grain3 = sin(across * 36.0 + along * 2.1 + 2.41);
                float brushedWave = grain1 * 0.48 + grain2 * 0.24 + grain3 * 0.28;

                float sheenCenter = lerp(-0.18, 0.16, lightStrength);
                float sheenD1 = (along - sheenCenter) * 4.2;
                float sheenD2 = (along + sheenCenter * 0.65 + 0.12) * 6.5;
                float anisoSheen = (exp(-(sheenD1 * sheenD1)) + exp(-(sheenD2 * sheenD2)) * 0.35) * (0.72 + 0.28 * brushedWave);

                float3 brushTint = lerp(float3(0.46, 0.68, 0.69), colOchreGold, smoothstep(0.22, 0.85, lightStrength));
                float brushWeight = bodyMask * smoothstep(0.02, 0.14, edgeDist) * activeFace;
                litColor *= 1.0 + brushedWave * 0.038 * brushWeight * (0.45 + 0.55 * lightStrength);
                litColor += brushTint * (anisoSheen * (0.04 + 0.11 * lightStrength) * brushWeight);

                //浅浮雕亮部：单格内沿主光方向对称采样，阈滤噪点只提亮真实浮雕迎光脊
                float2 sampleOffset = keyDir * 0.0045;
                float2 localUvUp = clamp(localUv + sampleOffset, float2(0.01, 0.01), float2(0.99, 0.99));
                float2 localUvDown = clamp(localUv - sampleOffset, float2(0.01, 0.01), float2(0.99, 0.99));
                float2 uvUp = (cellOrigin + localUvUp) * float2(0.2, 0.5);
                float2 uvDown = (cellOrigin + localUvDown) * float2(0.2, 0.5);

                float lumUp = dot(tex2D(_MainTex, uvUp).rgb, float3(0.299, 0.587, 0.114));
                float lumDown = dot(tex2D(_MainTex, uvDown).rgb, float3(0.299, 0.587, 0.114));
                float reliefSlope = lumDown - lumUp;
                float reliefInterior = smoothstep(0.02, 0.14, edgeDist);

                float reliefSpec = smoothstep(0.04, 0.24, reliefSlope);
                float3 reliefColor = lerp(colOchreGold, colBoneWhite, numeralMask);
                float reliefAmp = lerp(0.14, 0.22, numeralMask) * (0.35 + 0.65 * lightStrength) * activeFace;
                litColor += reliefColor * (reliefSpec * reliefInterior * reliefAmp);

                float reliefCool = smoothstep(0.08, 0.28, -reliefSlope) * reliefInterior * bodyMask;
                litColor += colTurquoise * (reliefCool * (0.04 + 0.05 * shadowFactor) * activeFace);

                //边缘冷暖变化与精练倒角光：迎光边赭金骨白，背光边冷青松石带克制微紫
                float bevelDot = dot(bevelDir, keyDir);
                float warmSide = saturate(bevelDot * 0.5 + 0.5);
                float bevelWarmRaw = saturate(bevelDot);
                float bevelCoolRaw = saturate(-bevelDot);
                float sideSheen = 1.0 - abs(bevelDot);

                float edgeAura = (1.0 - smoothstep(0.03, 0.28, edgeDist)) * bodyMask * activeFace;
                float3 coolEdgeMult = lerp(float3(0.86, 1.04, 1.12), float3(0.98, 0.93, 1.14), 0.30);
                float3 warmEdgeMult = float3(1.12, 1.04, 0.88);
                litColor *= lerp(float3(1.0, 1.0, 1.0), lerp(coolEdgeMult, warmEdgeMult, warmSide), edgeAura * 0.45);

                float bevelBand = (1.0 - smoothstep(0.025, 0.115, edgeDist)) * smoothstep(0.0, 0.014, edgeDist);
                float crestDelta = (edgeDist - 0.032) / 0.018;
                float bevelCrest = exp(-(crestDelta * crestDelta));
                float creaseDelta = (edgeDist - 0.105) / 0.022;
                float innerCrease = exp(-(creaseDelta * creaseDelta));
                litColor *= 1.0 - innerCrease * 0.09 * bodyMask;

                float warmRoot = sqrt(bevelWarmRaw + 1e-5);
                float warmSpec = bevelWarmRaw * warmRoot * bevelBand;
                float warmCrest = bevelWarmRaw * bevelWarmRaw * warmRoot * bevelCrest;
                float warmDrive = (0.30 + 0.70 * lightStrength) * activeFace;
                litColor += (colOchreGold * (warmSpec * 0.24) + colBoneWhite * (warmCrest * 0.22)) * warmDrive;

                float coolRoot = sqrt(bevelCoolRaw + 1e-5);
                float coolSpec = (bevelCoolRaw * coolRoot * 0.85 + sideSheen * 0.25) * bevelBand;
                float coolCrest = bevelCoolRaw * bevelCoolRaw * bevelCrest;
                float purpleMix = saturate(0.24 + 0.22 * shadowFactor - 0.18 * p.x);
                float3 coolRimPalette = lerp(colTurquoise, colMutedPurple, purpleMix);
                float coolDrive = (0.48 + 0.52 * shadowFactor) * activeFace;
                litColor += (coolRimPalette * (coolSpec * 0.20) + colNightCyan * (coolCrest * 0.12)) * coolDrive;

                //高光柔和收敛，防止倒角脊线和雕刻数字亮部硬裁发平
                float3 overBright = max(litColor - float3(0.92, 0.92, 0.92), float3(0.0, 0.0, 0.0));
                float3 finalRgb = saturate(litColor / (float3(1.0, 1.0, 1.0) + overBright * 0.45));
                return float4(finalRgb, texCol.a * i.color.a);
            }
            ENDCG
        }
    }
}
