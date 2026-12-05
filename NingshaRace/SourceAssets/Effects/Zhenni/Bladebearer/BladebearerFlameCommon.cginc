#include "UnityCG.cginc"

sampler2D _MainTex, _DisplacementTex, _NoiseAtlasTex;
float4 _MainTex_ST, _Displacement, _Root, _Tip, _NoiseScale, _BreakupScale;
half4 _Color;
float _RootLock, _BendPower, _Speed, _DetailStrength, _Phase, _Additive;
float _FlowAngle;
float _Breakup;
float _BladebearerPreviewEnabled, _BladebearerPreviewTime;
float _PhaseDissolve;

//瞬移与死亡共用锐利细胞裂纹破碎场，火屑与实体轮廓沿完全一致的裂隙剥离或聚合。
float phaseField(float2 uv)
{
    float4 atlas = tex2Dlod(_NoiseAtlasTex, float4(uv * float2(2.6, 3.4) + float2(0.173, 0.419), 0, 0));
    float2 disp = tex2Dlod(_DisplacementTex, float4(uv * float2(4.2, 5.1) + float2(0.31, 0.73), 0, 0)).rg;
    float field = atlas.a * 0.46 + atlas.b * 0.24 + (1.0 - atlas.g) * 0.14 + disp.r * 0.08 + saturate(uv.y) * 0.08;
    return clamp(field, 0.02, 0.98);
}

//扩展网格为置换留出空间，UV 仍以原图画布为基准。
struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
v2f vert(appdata v)
{
    v2f o;
    v.vertex.xyz *= 1.8;
    o.vertex = UnityObjectToClipPos(v.vertex);
    o.uv = v.uv * 1.8 - 0.4;
    return o;
}

//根部固定，主波动与多通道幽焰域扭曲共同拉开锐利火焰轮廓。
float2 displacedUV(float2 sourceUV, out float alongOut, out float flameClockOut)
{
    alongOut = 0.0;
    float clock = lerp(_Time.y, _BladebearerPreviewTime, _BladebearerPreviewEnabled);
    flameClockOut = clock * _Speed + _Phase;
    //实体与静止光束无需重复采样置换噪声，完全保持原画清晰度。
    if (max(abs(_Displacement.x), abs(_Displacement.y)) < 0.000001) return sourceUV;
    float2 axis = _Tip.xy - _Root.xy;
    float lengthSquared = max(dot(axis, axis), 0.00001);
    float2 direction = axis * rsqrt(lengthSquared);
    float along = saturate(dot(sourceUV - _Root.xy, axis) / lengthSquared);
    alongOut = along;
    float weight = pow(max(smoothstep(_RootLock, 1.0, along), 0.0001), _BendPower);

    float sinAngle, cosAngle;
    sincos(radians(_FlowAngle), sinAngle, cosAngle);
    float2x2 flowRotation = float2x2(cosAngle, -sinAngle, sinAngle, cosAngle);
    direction = mul(flowRotation, direction);
    float time = flameClockOut;
    float2 relative = sourceUV - _Root.xy;
    float across = dot(relative, float2(-direction.y, direction.x));
    float distance = dot(relative, direction);
    float2 noiseUV = float2(_Phase * 0.37 + 0.173, distance * _NoiseScale.y - time);
    float2 coarse = tex2D(_DisplacementTex, noiseUV).rg * 2.0 - 1.0;
    float2 fine = tex2D(_DisplacementTex, noiseUV * 2.07
        + float2(across * _NoiseScale.x + 0.31, 0.67 - time * 0.37)).rg * 2.0 - 1.0;
    float2 displacement = (coarse + fine * _DetailStrength) / (1.0 + _DetailStrength);
    float2 uv = sourceUV + mul(flowRotation, displacement * _Displacement.xy) * weight;
    if (_Breakup > 0.001)
    {
        float inverseLength = rsqrt(lengthSquared);
        float2 breakupUV = float2(across * inverseLength * _BreakupScale.x,
            distance * inverseLength * _BreakupScale.y - time * 2.2);
        breakupUV += float2(_Phase * 0.43, _Phase * 0.19);
        float2 tear = tex2D(_DisplacementTex, breakupUV).rg * 2.0 - 1.0;
        tear = clamp(tear * 2.5, -1.0, 1.0);
        float loose = smoothstep(_RootLock + 0.04, 0.65, along);
        uv += mul(flowRotation, tear * _Displacement.xy) * (_Breakup * loose * 0.65);
    }
    return uv;
}

//火焰层叠加电浆脉络与明暗层次增强，非火焰实体保持原画；消散边缘燃起锐利紫白电裂纹。
half4 sampleFlame(float2 sourceUV)
{
    float along, flameTime;
    float2 uv = displacedUV(sourceUV, along, flameTime);
    float inside = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
    half4 c = tex2D(_MainTex, uv * _MainTex_ST.xy + _MainTex_ST.zw) * _Color;
    c.a *= inside;

    //仅对动态火焰图层叠加内部电浆脉冲与深墨外缘反差，不改变盔甲和星光原貌。
    if (max(abs(_Displacement.x), abs(_Displacement.y)) >= 0.000001 && c.a > 0.002)
    {
        float4 atlas = tex2D(_NoiseAtlasTex, float2(uv.x * 2.4 + _Phase * 0.31, uv.y * 2.8 - flameTime * 0.72));
        float luma = dot(c.rgb, half3(0.299, 0.587, 0.114));
        float vein = smoothstep(0.42, 0.88, atlas.g) * (0.35 + 0.65 * along);
        float corePulse = smoothstep(0.32, 0.85, luma) * (0.75 + 0.45 * atlas.r);
        //亮心进入 HDR 区间触发 Layer 28 辉光，外沿低透明处加深暗紫墨感。
        float rimDark = (1.0 - smoothstep(0.18, 0.68, c.a)) * (0.45 + 0.55 * atlas.b);
        c.rgb = lerp(c.rgb, c.rgb * half3(0.38, 0.22, 0.55), rimDark * 0.55);
        c.rgb += (c.rgb * 0.45 + half3(0.45, 0.22, 0.95)) * vein * 0.52;
        c.rgb += half3(0.85, 0.72, 1.15) * corePulse * vein * 0.58;
    }

    if (_PhaseDissolve > 0.00001)
    {
        float field = phaseField(sourceUV);
        float4 crack = tex2D(_NoiseAtlasTex, sourceUV * 4.2 + float2(0.0, -flameTime * 0.35));
        float mask = smoothstep(_PhaseDissolve - 0.022, _PhaseDissolve + 0.022, field);
        float burnBand = (1.0 - smoothstep(0.012, 0.095, abs(field - _PhaseDissolve))) * saturate(_PhaseDissolve * 16.0);
        float innerChar = (1.0 - smoothstep(0.03, 0.15, field - _PhaseDissolve)) * saturate(_PhaseDissolve * 14.0);
        half3 burnCol = lerp(half3(0.72, 0.18, 1.55), half3(1.9, 1.55, 2.6), saturate(burnBand * (0.7 + 0.6 * crack.g)));
        c.rgb = lerp(c.rgb, c.rgb * 0.18 + half3(0.05, 0.01, 0.12), innerChar * 0.65);
        c.rgb = lerp(c.rgb, burnCol, saturate(burnBand * 1.15));
        c.a *= mask;
    }
    return c;
}

//保留原图颜色与透明边缘，光束图层沿用原画的加色混合。
half4 frag(v2f i) : SV_Target
{
    half4 c = sampleFlame(i.uv);
    return half4(c.rgb * c.a, c.a * (1.0 - _Additive));
}

//只有实体层的足够实心像素写入深度，空白和柔边不遮挡场景。
half4 fragDepth(v2f i) : SV_Target
{
    clip(sampleFlame(i.uv).a - 0.65);
    return 0;
}
