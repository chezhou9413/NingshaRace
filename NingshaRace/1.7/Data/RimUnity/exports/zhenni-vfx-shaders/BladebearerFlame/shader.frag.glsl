#version 450
vec3 RU_Decode(vec3 c) {
    return mix(pow(max((c + 0.055) / 1.055, vec3(0.0)), vec3(2.4)), c / 12.92, lessThanEqual(c, vec3(0.04045)));
}
vec3 RU_Encode(vec3 c) {
    return mix(1.055 * pow(max(c, vec3(0.0)), vec3(1.0 / 2.4)) - 0.055, c * 12.92, lessThanEqual(c, vec3(0.0031308)));
}
vec4 RU_Linear(vec4 c) { return vec4(RU_Decode(c.rgb), c.a); }
vec3 RU_Linear(vec3 c) { return RU_Decode(c); }
vec2 RU_Linear(vec2 c) { return RU_Decode(vec3(c, 0.0)).xy; }
float RU_Linear(float c) { return RU_Decode(vec3(c)).x; }
vec4 RU_SampleLinear(vec4 c, float srgb) { return srgb > 0.5 ? RU_Linear(c) : c; }
float RU_CompatSmoothstep(float low, float high, float x) {
    if (low == high) return step(low, x);
    float t = clamp((x - low) / (high - low), 0.0, 1.0);
    return t * t * (3.0 - 2.0 * t);
}
vec2 RU_CompatSmoothstep(vec2 low, vec2 high, vec2 x) {
    return vec2(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y));
}
vec2 RU_CompatSmoothstep(float low, float high, vec2 x) { return RU_CompatSmoothstep(vec2(low), vec2(high), x); }
vec3 RU_CompatSmoothstep(vec3 low, vec3 high, vec3 x) {
    return vec3(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y), RU_CompatSmoothstep(low.z, high.z, x.z));
}
vec3 RU_CompatSmoothstep(float low, float high, vec3 x) { return RU_CompatSmoothstep(vec3(low), vec3(high), x); }
vec4 RU_CompatSmoothstep(vec4 low, vec4 high, vec4 x) {
    return vec4(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y), RU_CompatSmoothstep(low.z, high.z, x.z), RU_CompatSmoothstep(low.w, high.w, x.w));
}
vec4 RU_CompatSmoothstep(float low, float high, vec4 x) { return RU_CompatSmoothstep(vec4(low), vec4(high), x); }


#line 56 0
struct RU_MaterialData_0
{
    float _Additive; // @default = 0
    float _BendPower; // @default = 1.3
    float _BladebearerPreviewEnabled;
    float _BladebearerPreviewTime;
    float _Breakup; // @default = 0
    vec4 _BreakupScale; // @default = vec4(1.8, 2.2, 0, 0)
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    float _DetailStrength; // @default = 0.12
    vec4 _Displacement; // @default = vec4(0.015, 0.004, 0, 0)
    float _FlowAngle; // @default = 0
    vec4 _MainTex_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _NoiseScale; // @default = vec4(0.5, 0.7, 0, 0)
    float _Phase; // @default = 0
    float _PhaseDissolve;
    vec4 _Root; // @default = vec4(0.5, 0.1, 0, 0)
    float _RootLock; // @default = 0.12
    float _Speed; // @default = 0.9
    vec4 _Time;
    vec4 _Tip; // @default = vec4(0.5, 0.9, 0, 0)
};


#line 77
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    float _Additive; // @default = 0
    float _BendPower; // @default = 1.3
    float _BladebearerPreviewEnabled;
    float _BladebearerPreviewTime;
    float _Breakup; // @default = 0
    vec4 _BreakupScale; // @default = vec4(1.8, 2.2, 0, 0)
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    float _DetailStrength; // @default = 0.12
    vec4 _Displacement; // @default = vec4(0.015, 0.004, 0, 0)
    float _FlowAngle; // @default = 0
    vec4 _MainTex_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _NoiseScale; // @default = vec4(0.5, 0.7, 0, 0)
    float _Phase; // @default = 0
    float _PhaseDissolve;
    vec4 _Root; // @default = vec4(0.5, 0.1, 0, 0)
    float _RootLock; // @default = 0.12
    float _Speed; // @default = 0.9
    vec4 _Time;
    vec4 _Tip; // @default = vec4(0.5, 0.9, 0, 0)
    float _RimUnitySrgb_DisplacementTex; // @default = 1
    float _RimUnitySrgb_MainTex; // @default = 1
    float _RimUnitySrgb_NoiseAtlasTex; // @default = 1
}RU_Material_0;

#line 98
layout(binding = 1, set = 2)
uniform sampler2D _DisplacementTex; // @default = gray


#line 100



#line 109
layout(binding = 3, set = 2)
uniform sampler2D _MainTex; // @default = white


#line 111



#line 120
layout(binding = 5, set = 2)
uniform sampler2D _NoiseAtlasTex; // @default = gray


#line 122



#line 14946 1
float saturate_0(float x_0)
{

#line 14954
    return clamp(x_0, 0.0, 1.0);
}


#line 102 0
vec4 RU_tex2D_DisplacementTex_0(vec2 uv_0)
{

#line 102
    return (RU_SampleLinear(texture(_DisplacementTex, (vec2(uv_0.x, 1.0 - uv_0.y))), RU_Material_0._RimUnitySrgb_DisplacementTex));
}


#line 145
vec2 displacedUV_0(vec2 sourceUV_0, out float alongOut_0, out float flameClockOut_0)
{

#line 145
    alongOut_0 = 0.0;

#line 145
    flameClockOut_0 = mix(RU_Material_0._Time.y, RU_Material_0._BladebearerPreviewTime, RU_Material_0._BladebearerPreviewEnabled) * RU_Material_0._Speed + RU_Material_0._Phase;

#line 145
    if((max(abs(RU_Material_0._Displacement.x), abs(RU_Material_0._Displacement.y))) < 9.99999997475242708e-07)
    {

#line 145
        return sourceUV_0;
    }

#line 145
    vec2 axis_0 = RU_Material_0._Tip.xy - RU_Material_0._Root.xy;

#line 145
    float _S1 = max(dot(axis_0, axis_0), 0.00000999999974738);

#line 145
    float _S2 = (inversesqrt((_S1)));

#line 145
    vec2 direction_0 = axis_0 * _S2;

#line 145
    float along_0 = saturate_0(dot(sourceUV_0 - RU_Material_0._Root.xy, axis_0) / _S1);

#line 145
    alongOut_0 = along_0;

#line 145
    float _S3 = radians(RU_Material_0._FlowAngle);

#line 145
    float sinAngle_0 = sin(_S3);

#line 145
    float cosAngle_0 = cos(_S3);

#line 145
    mat2 flowRotation_0 = mat2(cosAngle_0, - sinAngle_0, sinAngle_0, cosAngle_0);

#line 145
    vec2 direction_1 = (((direction_0) * (flowRotation_0)));

#line 145
    float time_0 = flameClockOut_0;

#line 145
    vec2 relative_0 = sourceUV_0 - RU_Material_0._Root.xy;

#line 145
    float across_0 = dot(relative_0, vec2(- direction_1.y, direction_1.x));

#line 145
    float distance_0 = dot(relative_0, direction_1);

#line 145
    vec2 noiseUV_0 = vec2(RU_Material_0._Phase * 0.37000000476837158 + 0.17299999296665192, distance_0 * RU_Material_0._NoiseScale.y - flameClockOut_0);

#line 145
    vec2 uv_1 = sourceUV_0 + ((((RU_tex2D_DisplacementTex_0(noiseUV_0).xy * 2.0 - 1.0 + (RU_tex2D_DisplacementTex_0(noiseUV_0 * 2.06999993324279785 + vec2(across_0 * RU_Material_0._NoiseScale.x + 0.31000000238418579, 0.67000001668930054 - flameClockOut_0 * 0.37000000476837158)).xy * 2.0 - 1.0) * RU_Material_0._DetailStrength) / (1.0 + RU_Material_0._DetailStrength) * RU_Material_0._Displacement.xy) * (flowRotation_0))) * pow(max(RU_CompatSmoothstep(RU_Material_0._RootLock, 1.0, along_0), 0.00009999999747379), RU_Material_0._BendPower);

#line 145
    vec2 uv_2;

#line 145
    if((RU_Material_0._Breakup) > 0.00100000004749745)
    {

#line 145
        uv_2 = uv_1 + (((clamp((RU_tex2D_DisplacementTex_0(vec2(across_0 * _S2 * RU_Material_0._BreakupScale.x, distance_0 * _S2 * RU_Material_0._BreakupScale.y - time_0 * 2.20000004768371582) + vec2(RU_Material_0._Phase * 0.43000000715255737, RU_Material_0._Phase * 0.18999999761581421)).xy * 2.0 - 1.0) * 2.5, vec2(-1.0), vec2(1.0)) * RU_Material_0._Displacement.xy) * (flowRotation_0))) * (RU_Material_0._Breakup * RU_CompatSmoothstep(RU_Material_0._RootLock + 0.03999999910593033, 0.64999997615814209, along_0) * 0.64999997615814209);

#line 145
    }
    else
    {

#line 145
        uv_2 = uv_1;

#line 145
    }

#line 145
    return uv_2;
}


#line 113
vec4 RU_tex2D_MainTex_0(vec2 uv_3)
{

#line 113
    return (RU_SampleLinear(texture(_MainTex, (vec2(uv_3.x, 1.0 - uv_3.y))), RU_Material_0._RimUnitySrgb_MainTex));
}


#line 124
vec4 RU_tex2D_NoiseAtlasTex_0(vec2 uv_4)
{

#line 124
    return (RU_SampleLinear(texture(_NoiseAtlasTex, (vec2(uv_4.x, 1.0 - uv_4.y))), RU_Material_0._RimUnitySrgb_NoiseAtlasTex));
}

vec4 RU_tex2Dlod_NoiseAtlasTex_0(vec4 uv_5)
{

#line 127
    return (RU_SampleLinear(textureLod(_NoiseAtlasTex, (vec2(uv_5.x, 1.0 - uv_5.y)), (uv_5.w)), RU_Material_0._RimUnitySrgb_NoiseAtlasTex));
}


#line 105
vec4 RU_tex2Dlod_DisplacementTex_0(vec4 uv_6)
{

#line 105
    return (RU_SampleLinear(textureLod(_DisplacementTex, (vec2(uv_6.x, 1.0 - uv_6.y)), (uv_6.w)), RU_Material_0._RimUnitySrgb_DisplacementTex));
}


#line 145
float phaseField_0(vec2 uv_7)
{

#line 145
    vec4 atlas_0 = RU_tex2Dlod_NoiseAtlasTex_0(vec4(uv_7 * vec2(2.59999990463256836, 3.40000009536743164) + vec2(0.17299999296665192, 0.41899999976158142), 0.0, 0.0));

#line 145
    return clamp(atlas_0.w * 0.46000000834465027 + atlas_0.z * 0.23999999463558197 + (1.0 - atlas_0.y) * 0.14000000059604645 + RU_tex2Dlod_DisplacementTex_0(vec4(uv_7 * vec2(4.19999980926513672, 5.09999990463256836) + vec2(0.31000000238418579, 0.73000001907348633), 0.0, 0.0)).xy.x * 0.07999999821186066 + saturate_0(uv_7.y) * 0.07999999821186066, 0.01999999955296516, 0.98000001907348633);
}


#line 145
vec4 sampleFlame_0(vec2 sourceUV_1)
{

#line 145
    float along_1;

#line 145
    float flameTime_0;

#line 145
    vec2 uv_8 = displacedUV_0(sourceUV_1, along_1, flameTime_0);

#line 145
    float _S4 = uv_8.x;

#line 145
    float _S5 = uv_8.y;

#line 145
    float inside_0 = step(0.0, _S4) * step(_S4, 1.0) * step(0.0, _S5) * step(_S5, 1.0);

#line 145
    vec4 c_0 = RU_tex2D_MainTex_0(uv_8 * RU_Material_0._MainTex_ST.zwxy.xy + RU_Material_0._MainTex_ST.zwxy.zw) * RU_Linear(RU_Material_0._Color);

#line 145
    c_0[3] = c_0[3] * inside_0;

#line 145
    bool _S6;

#line 145
    if((max(abs(RU_Material_0._Displacement.x), abs(RU_Material_0._Displacement.y))) >= 9.99999997475242708e-07)
    {

#line 145
        _S6 = (c_0.w) > 0.0020000000949949;

#line 145
    }
    else
    {

#line 145
        _S6 = false;

#line 145
    }

#line 145
    if(_S6)
    {

#line 145
        vec4 atlas_1 = RU_tex2D_NoiseAtlasTex_0(vec2(_S4 * 2.40000009536743164 + RU_Material_0._Phase * 0.31000000238418579, _S5 * 2.79999995231628418 - flameTime_0 * 0.72000002861022949));

#line 145
        float vein_0 = RU_CompatSmoothstep(0.41999998688697815, 0.87999999523162842, atlas_1.y) * (0.34999999403953552 + 0.64999997615814209 * along_1);

#line 145
        float corePulse_0 = RU_CompatSmoothstep(0.31999999284744263, 0.85000002384185791, dot(c_0.xyz, vec3(0.29899999499320984, 0.58700001239776611, 0.11400000005960464))) * (0.75 + 0.44999998807907104 * atlas_1.x);

#line 145
        c_0.xyz = mix(c_0.xyz, c_0.xyz * vec3(0.37999999523162842, 0.2199999988079071, 0.55000001192092896), vec3((1.0 - RU_CompatSmoothstep(0.18000000715255737, 0.68000000715255737, c_0.w)) * (0.44999998807907104 + 0.55000001192092896 * atlas_1.z) * 0.55000001192092896));

#line 145
        c_0.xyz = c_0.xyz + (c_0.xyz * 0.44999998807907104 + vec3(0.44999998807907104, 0.2199999988079071, 0.94999998807907104)) * vein_0 * 0.51999998092651367;

#line 145
        c_0.xyz = c_0.xyz + vec3(0.85000002384185791, 0.72000002861022949, 1.14999997615814209) * corePulse_0 * vein_0 * 0.57999998331069946;

#line 145
    }

#line 145
    if((RU_Material_0._PhaseDissolve) > 0.00000999999974738)
    {

#line 145
        float field_0 = phaseField_0(sourceUV_1);

#line 145
        float mask_0 = RU_CompatSmoothstep(RU_Material_0._PhaseDissolve - 0.02199999988079071, RU_Material_0._PhaseDissolve + 0.02199999988079071, field_0);

#line 145
        float burnBand_0 = (1.0 - RU_CompatSmoothstep(0.01200000010430813, 0.0949999988079071, abs(field_0 - RU_Material_0._PhaseDissolve))) * saturate_0(RU_Material_0._PhaseDissolve * 16.0);

#line 145
        vec3 burnCol_0 = mix(vec3(0.72000002861022949, 0.18000000715255737, 1.54999995231628418), vec3(1.89999997615814209, 1.54999995231628418, 2.59999990463256836), vec3(saturate_0(burnBand_0 * (0.69999998807907104 + 0.60000002384185791 * RU_tex2D_NoiseAtlasTex_0(sourceUV_1 * 4.19999980926513672 + vec2(0.0, - flameTime_0 * 0.34999999403953552)).y))));

#line 145
        c_0.xyz = mix(c_0.xyz, c_0.xyz * 0.18000000715255737 + vec3(0.05000000074505806, 0.00999999977648258, 0.11999999731779099), vec3((1.0 - RU_CompatSmoothstep(0.02999999932944775, 0.15000000596046448, field_0 - RU_Material_0._PhaseDissolve)) * saturate_0(RU_Material_0._PhaseDissolve * 14.0) * 0.64999997615814209));

#line 145
        c_0.xyz = mix(c_0.xyz, burnCol_0, vec3(saturate_0(burnBand_0 * 1.14999997615814209)));

#line 145
        c_0[3] = c_0[3] * mask_0;

#line 145
    }

#line 145
    return c_0;
}


#line 145
layout(location = 0)
out vec4 entryPointParam_frag_0;


#line 145
layout(location = 1) in vec2 i_uv_0; // @vertex TexCoord0 optional


#line 145
void RU_SourceMain()
{

#line 145
    vec4 c_1 = sampleFlame_0(i_uv_0);

#line 145
    float _S7 = c_1.w;

#line 145
    entryPointParam_frag_0 = vec4(c_1.xyz * _S7, _S7 * (1.0 - RU_Material_0._Additive));

#line 145
    return;
}


// @rimunity-host-matrices 1

void main() { RU_SourceMain(); entryPointParam_frag_0.rgb = RU_Encode(entryPointParam_frag_0.rgb); }

// @rimunity-linear-program 1
