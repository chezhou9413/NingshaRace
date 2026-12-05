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
float RU_CompatPow2(float x) {
    float result = float(1.0);
    x *= x;
    result *= x;
    return result;
}
float RU_CompatSmoothstep(float low, float high, float x) {
    if (low == high) return step(low, x);
    float t = clamp((x - low) / (high - low), 0.0, 1.0);
    return t * t * (3.0 - 2.0 * t);
}
vec2 RU_CompatPow2(vec2 x) {
    vec2 result = vec2(1.0);
    x *= x;
    result *= x;
    return result;
}
vec2 RU_CompatSmoothstep(vec2 low, vec2 high, vec2 x) {
    return vec2(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y));
}
vec2 RU_CompatSmoothstep(float low, float high, vec2 x) { return RU_CompatSmoothstep(vec2(low), vec2(high), x); }
vec3 RU_CompatPow2(vec3 x) {
    vec3 result = vec3(1.0);
    x *= x;
    result *= x;
    return result;
}
vec3 RU_CompatSmoothstep(vec3 low, vec3 high, vec3 x) {
    return vec3(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y), RU_CompatSmoothstep(low.z, high.z, x.z));
}
vec3 RU_CompatSmoothstep(float low, float high, vec3 x) { return RU_CompatSmoothstep(vec3(low), vec3(high), x); }
vec4 RU_CompatPow2(vec4 x) {
    vec4 result = vec4(1.0);
    x *= x;
    result *= x;
    return result;
}
vec4 RU_CompatSmoothstep(vec4 low, vec4 high, vec4 x) {
    return vec4(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y), RU_CompatSmoothstep(low.z, high.z, x.z), RU_CompatSmoothstep(low.w, high.w, x.w));
}
vec4 RU_CompatSmoothstep(float low, float high, vec4 x) { return RU_CompatSmoothstep(vec4(low), vec4(high), x); }


#line 56 0
struct RU_MaterialData_0
{
    float _Additive; // @default = 0.22
    vec4 _Color; // @default = vec4(0.59, 0.12, 1, 1) @color
    float _Glow; // @default = 0.9
    vec4 _SecondaryColor; // @default = vec4(0.68, 0.78, 1, 1) @color
    float _SlashDistortion; // @default = 0.75
    float _SlashTime; // @default = 0
};


#line 64
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{    vec4 _Color; // @default = vec4(0.59, 0.12, 1, 1) @color
    float _Glow; // @default = 0.9
    vec4 _SecondaryColor; // @default = vec4(0.68, 0.78, 1, 1) @color
    float _SlashDistortion; // @default = 0.75
    float _SlashTime; // @default = 0
    float _RimUnitySrgb_DisplacementTex; // @default = 1
    float _RimUnitySrgb_NoiseAtlasTex; // @default = 1
    float _RimUnitySrgb_SlashPatternTex; // @default = 1
}RU_Material_0;

#line 83
layout(binding = 3, set = 2)
uniform sampler2D _NoiseAtlasTex; // @default = gray


#line 85



#line 72
layout(binding = 1, set = 2)
uniform sampler2D _DisplacementTex; // @default = gray


#line 74



#line 94
layout(binding = 5, set = 2)
uniform sampler2D _SlashPatternTex; // @default = gray


#line 96



#line 14946 1
float saturate_0(float x_0)
{

#line 14954
    return clamp(x_0, 0.0, 1.0);
}


#line 112 0
struct v2f_0
{
    vec4 vertex_0;
    vec2 uv_0;
    vec4 color_0;
};


#line 112
vec4 spark_0(v2f_0 i_0)
{

#line 112
    float along_0 = saturate_0(i_0.uv_0.y);

#line 112
    float across_0 = (i_0.uv_0.x - 0.5) * 2.0 - sin(along_0 * 5.19999980926513672 + i_0.color_0.x * 3.09999990463256836) * (1.0 - along_0) * 0.15999999642372131;

#line 112
    float edge_0 = abs(across_0) / max(pow(max(saturate_0(sin(along_0 * 3.14159274101257324)), 0.00009999999747379), 0.55000001192092896) * mix(0.18000000715255737, 1.04999995231628418, along_0), 0.00100000004749745);

#line 112
    float _S1 = max((fwidth((edge_0))), 0.10000000149011612);

#line 112
    float body_0 = 1.0 - RU_CompatSmoothstep(1.0 - _S1, 1.0 + _S1, edge_0);

#line 112
    float ends_0 = RU_CompatSmoothstep(0.0, 0.09000000357627869, along_0) * (1.0 - RU_CompatSmoothstep(0.8399999737739563, 1.0, along_0));

#line 112
    float _S2 = along_0 - 0.72000002861022949;

#line 112
    float head_0 = (exp2((- across_0 * across_0 * 28.0 - _S2 * _S2 * 34.0)));

#line 112
    float alpha_0 = saturate_0(body_0 * ends_0 + (exp2((- edge_0 * edge_0 * 2.40000009536743164))) * 0.25 * ends_0) * saturate_0(i_0.color_0.w) * RU_Linear(RU_Material_0._Color).w;

#line 112
    return vec4(mix(mix(vec3(0.02500000037252903, 0.00600000005215406, 0.07000000029802322), mix(RU_Linear(RU_Material_0._Color).xyz * 0.85000002384185791, RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.14999997615814209, vec3(RU_CompatSmoothstep(0.25, 0.85000002384185791, along_0))), vec3(RU_CompatSmoothstep(0.07999999821186066, 0.44999998807907104, along_0) * body_0)), vec3(1.0, 0.92000001668930054, 1.0) * (1.54999995231628418 + RU_Material_0._Glow * 0.55000001192092896), vec3(saturate_0(head_0 * 1.10000002384185791))) * i_0.color_0.xyz * alpha_0, alpha_0 * mix(0.87999999523162842, 0.25, saturate_0(head_0 * 0.89999997615814209)));
}


#line 87
vec4 RU_tex2D_NoiseAtlasTex_0(vec2 uv_1)
{

#line 87
    return (RU_SampleLinear(texture(_NoiseAtlasTex, (vec2(uv_1.x, 1.0 - uv_1.y))), RU_Material_0._RimUnitySrgb_NoiseAtlasTex));
}


#line 76
vec4 RU_tex2D_DisplacementTex_0(vec2 uv_2)
{

#line 76
    return (RU_SampleLinear(texture(_DisplacementTex, (vec2(uv_2.x, 1.0 - uv_2.y))), RU_Material_0._RimUnitySrgb_DisplacementTex));
}


#line 98
vec4 RU_tex2D_SlashPatternTex_0(vec2 uv_3)
{

#line 98
    return (RU_SampleLinear(texture(_SlashPatternTex, (vec2(uv_3.x, 1.0 - uv_3.y))), RU_Material_0._RimUnitySrgb_SlashPatternTex));
}


#line 112
vec4 primarySlash_0(v2f_0 i_1)
{

#line 112
    float u_0 = saturate_0(i_1.uv_0.x - 2.0);

#line 112
    float v_0 = i_1.uv_0.y;

#line 112
    float ageAlpha_0 = saturate_0(i_1.color_0.w);

#line 112
    vec2 flowUv_0 = vec2(u_0 * 1.14999997615814209, v_0 * 2.09999990463256836 - RU_Material_0._SlashTime * 2.59999990463256836);

#line 112
    vec2 disp_0 = (RU_tex2D_DisplacementTex_0(flowUv_0 * 1.35000002384185791).xy * 2.0 - 1.0) * (0.06499999761581421 * RU_Material_0._SlashDistortion);

#line 112
    float _S3 = RU_tex2D_NoiseAtlasTex_0(flowUv_0).x;

#line 112
    float _S4 = _S3 - 0.5;

#line 112
    vec4 slashPat_0 = RU_tex2D_SlashPatternTex_0(vec2(saturate_0(u_0 + disp_0.x + _S4 * 0.08500000089406967 * RU_Material_0._SlashDistortion), v_0 * 1.85000002384185791 - RU_Material_0._SlashTime * 2.20000004768371582 + disp_0.y));

#line 112
    vec4 detailAtlas_0 = RU_tex2D_NoiseAtlasTex_0(vec2(u_0 * 2.20000004768371582 - RU_Material_0._SlashTime * 0.60000002384185791, v_0 * 3.79999995231628418 - RU_Material_0._SlashTime * 4.19999980926513672));

#line 112
    float _S5 = detailAtlas_0.w;

#line 112
    float erosionField_0 = slashPat_0.y * 0.57999998331069946 + _S3 * 0.27000001072883606 + _S5 * 0.15000000596046448;

#line 112
    float radialMask_0 = RU_CompatSmoothstep(0.03999999910593033, 0.23999999463558197, u_0) * (1.0 - RU_CompatSmoothstep(0.9100000262260437, 0.99500000476837158, u_0));

#line 112
    float dissolveThresh_0 = mix(0.86000001430511475, 0.05999999865889549, pow(max(ageAlpha_0, 0.00009999999747379), 0.72000002861022949));

#line 112
    float _S6 = slashPat_0.x;

#line 112
    float inkMask_0 = RU_CompatSmoothstep(dissolveThresh_0 - 0.18000000715255737, dissolveThresh_0 + 0.02999999932944775, erosionField_0 * 0.93999999761581421 + _S6 * 0.40000000596046448) * radialMask_0;

#line 112
    float flameMask_0 = RU_CompatSmoothstep(dissolveThresh_0 - 0.01999999955296516, dissolveThresh_0 + 0.11999999731779099, erosionField_0 * 0.72000002861022949 + _S6 * 0.51999998092651367) * radialMask_0;

#line 112
    float leadingCrest_0 = (exp2((- RU_CompatPow2((u_0 - 0.87000000476837158 + _S4 * 0.02800000086426735) * 24.0)))) * (0.72000002861022949 + 0.34999999403953552 * _S6) * RU_CompatSmoothstep(0.15999999642372131, 0.62000000476837158, ageAlpha_0);

#line 112
    float speedStreaks_0 = RU_CompatSmoothstep(0.47999998927116394, 0.89999997615814209, _S6) * RU_CompatSmoothstep(0.18000000715255737, 0.80000001192092896, u_0) * (1.0 - RU_CompatSmoothstep(0.86000001430511475, 0.95999997854232788, u_0));

#line 112
    float veins_0 = pow(max(saturate_0(slashPat_0.z * 0.62000000476837158 + detailAtlas_0.y * 0.51999998092651367), 0.00009999999747379), 1.35000002384185791) * flameMask_0 * RU_CompatSmoothstep(0.2199999988079071, 0.87999999523162842, u_0);

#line 112
    float emberCrumbs_0 = RU_CompatSmoothstep(0.77999997138977051, 0.93999999761581421, _S5) * RU_CompatSmoothstep(dissolveThresh_0 - 0.23999999463558197, dissolveThresh_0 + 0.01999999955296516, erosionField_0) * radialMask_0 * (1.0 - flameMask_0);

#line 112
    return vec4((mix(vec3(0.01400000043213367, 0.00300000002607703, 0.04600000008940697) * inkMask_0, RU_Linear(RU_Material_0._Color).xyz * 0.47999998927116394, vec3(flameMask_0 * 0.86000001430511475)) + mix(RU_Linear(RU_Material_0._Color).xyz * 0.94999998807907104, RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.12000000476837158, vec3(saturate_0(speedStreaks_0 * 0.55000001192092896 + veins_0 * 0.64999997615814209))) * (speedStreaks_0 * 0.57999998331069946 + veins_0 * (0.94999998807907104 + RU_Material_0._Glow * 0.34999999403953552)) * flameMask_0 + mix(RU_Linear(RU_Material_0._SecondaryColor).xyz, vec3(1.0, 0.93999999761581421, 1.0), vec3(0.69999998807907104)) * (1.64999997615814209 + RU_Material_0._Glow * 0.55000001192092896) * (leadingCrest_0 * 1.14999997615814209 + veins_0 * veins_0 * 0.44999998807907104 + emberCrumbs_0 * 0.75)) * mix(vec3(1.0, 1.0, 1.0), i_1.color_0.xyz, vec3(0.55000001192092896)) * (saturate_0(inkMask_0 * 0.94999998807907104 + flameMask_0 * 0.44999998807907104 + leadingCrest_0 * 0.5 + emberCrumbs_0 * 0.64999997615814209) * RU_Linear(RU_Material_0._Color).w), saturate_0(inkMask_0 * 0.89999997615814209 * (1.0 - saturate_0(leadingCrest_0 + veins_0 * 0.55000001192092896 + emberCrumbs_0) * 0.47999998927116394) + flameMask_0 * 0.41999998688697815) * RU_Linear(RU_Material_0._Color).w);
}


#line 112
vec4 inkUnderSweep_0(v2f_0 i_2)
{

#line 112
    float u_1 = saturate_0(i_2.uv_0.x - 4.0);

#line 112
    float v_1 = i_2.uv_0.y;

#line 112
    vec4 smoke_0 = RU_tex2D_NoiseAtlasTex_0(vec2(u_1 * 1.39999997615814209, v_1 * 1.89999997615814209 - RU_Material_0._SlashTime * 1.70000004768371582));

#line 112
    float shape_0 = RU_CompatSmoothstep(0.02999999932944775, 0.2800000011920929, u_1) * (1.0 - RU_CompatSmoothstep(0.81999999284744263, 0.99000000953674316, u_1));

#line 112
    float maskField_0 = smoke_0.z * 0.55000001192092896 + RU_tex2D_SlashPatternTex_0(vec2(u_1, v_1 * 1.60000002384185791 - RU_Material_0._SlashTime * 1.89999997615814209)).y * 0.44999998807907104;

#line 112
    float thresh_0 = mix(0.87999999523162842, 0.11999999731779099, pow(max(saturate_0(i_2.color_0.w), 0.00009999999747379), 0.75));

#line 112
    float _S7 = thresh_0 + 0.05000000074505806;

#line 112
    float alpha_1 = RU_CompatSmoothstep(thresh_0 - 0.14000000059604645, thresh_0 + 0.07999999821186066, maskField_0) * shape_0 * RU_Linear(RU_Material_0._Color).w * 0.92000001668930054;

#line 112
    return vec4((vec3(0.00999999977648258, 0.0020000000949949, 0.03200000151991844) + RU_Linear(RU_Material_0._Color).xyz * (0.11999999731779099 * smoke_0.x + 0.44999998807907104 * (RU_CompatSmoothstep(thresh_0 - 0.05999999865889549, _S7, maskField_0) * (1.0 - RU_CompatSmoothstep(_S7, thresh_0 + 0.2199999988079071, maskField_0)) * shape_0))) * alpha_1, alpha_1);
}


#line 112
vec4 outerQiArc_0(v2f_0 i_3)
{

#line 112
    float u_2 = saturate_0(i_3.uv_0.x - 6.0);

#line 112
    float v_2 = i_3.uv_0.y;

#line 112
    vec4 n_0 = RU_tex2D_NoiseAtlasTex_0(vec2(u_2 * 2.0, v_2 * 3.20000004768371582 - RU_Material_0._SlashTime * 4.5));

#line 112
    float _S8 = n_0.y;

#line 112
    float arcLine_0 = (exp2((- RU_CompatPow2((u_2 - 0.34000000357627869 + (n_0.x - 0.5) * 0.10999999940395355) * 20.0)))) * (0.44999998807907104 + 0.55000001192092896 * _S8);

#line 112
    float intensity_0 = saturate_0(RU_CompatSmoothstep(0.5, 0.89999997615814209, RU_tex2D_SlashPatternTex_0(vec2(u_2, v_2 * 2.40000009536743164 - RU_Material_0._SlashTime * 3.79999995231628418)).w * 0.64999997615814209 + _S8 * 0.55000001192092896) * (RU_CompatSmoothstep(0.05000000074505806, 0.25999999046325684, u_2) * (1.0 - RU_CompatSmoothstep(0.72000002861022949, 0.99000000953674316, u_2))) * 0.75 + arcLine_0 * 0.94999998807907104) * pow(max(saturate_0(i_3.color_0.w), 0.00009999999747379), 1.20000004768371582);

#line 112
    return vec4(mix(RU_Linear(RU_Material_0._Color).xyz * 0.94999998807907104, mix(RU_Linear(RU_Material_0._SecondaryColor).xyz, vec3(1.0, 0.94999998807907104, 1.0), vec3(0.55000001192092896)), vec3(saturate_0(arcLine_0 + _S8 * 0.5))) * (1.04999995231628418 + RU_Material_0._Glow * 0.55000001192092896) * intensity_0 * RU_Linear(RU_Material_0._Color).w, intensity_0 * 0.2199999988079071 * RU_Linear(RU_Material_0._Color).w);
}


#line 112
layout(location = 0)
out vec4 entryPointParam_frag_0;


#line 112
layout(location = 1) in vec2 i_uv_0; // @vertex TexCoord0 optional


#line 112
layout(location = 2) in vec4 i_color_0; // @vertex Color optional


#line 112
void RU_SourceMain()
{

#line 112
    if((i_uv_0.x) < 1.5)
    {

#line 112
        v2f_0 _S9 = v2f_0(gl_FragCoord, i_uv_0, i_color_0);

#line 112
        entryPointParam_frag_0 = spark_0(_S9);

#line 112
        return;
    }

#line 112
    if((i_uv_0.x) < 3.5)
    {

#line 112
        v2f_0 _S10 = v2f_0(gl_FragCoord, i_uv_0, i_color_0);

#line 112
        entryPointParam_frag_0 = primarySlash_0(_S10);

#line 112
        return;
    }

#line 112
    if((i_uv_0.x) < 5.5)
    {

#line 112
        v2f_0 _S11 = v2f_0(gl_FragCoord, i_uv_0, i_color_0);

#line 112
        entryPointParam_frag_0 = inkUnderSweep_0(_S11);

#line 112
        return;
    }

#line 112
    v2f_0 _S12 = v2f_0(gl_FragCoord, i_uv_0, i_color_0);

#line 112
    entryPointParam_frag_0 = outerQiArc_0(_S12);

#line 112
    return;
}


// @rimunity-host-matrices 1

void main() { RU_SourceMain(); entryPointParam_frag_0.rgb = RU_Encode(entryPointParam_frag_0.rgb); }

// @rimunity-linear-program 1
