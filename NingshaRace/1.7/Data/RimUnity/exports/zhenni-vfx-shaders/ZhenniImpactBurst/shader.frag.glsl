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
    vec4 _Color; // @default = vec4(0.58, 0.12, 1, 1) @color
    float _Distortion; // @default = 0.8
    float _EffectTime; // @default = 0
    float _Intensity; // @default = 1
    float _Mode; // @default = 0
    float _Progress; // @default = 0
    vec4 _SecondaryColor; // @default = vec4(0.38, 0.78, 1, 1) @color
    float _Seed; // @default = 0
};


#line 66
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(0.58, 0.12, 1, 1) @color
    float _Distortion; // @default = 0.8
    float _EffectTime; // @default = 0
    float _Intensity; // @default = 1
    float _Mode; // @default = 0
    float _Progress; // @default = 0
    vec4 _SecondaryColor; // @default = vec4(0.38, 0.78, 1, 1) @color
    float _Seed; // @default = 0
    float _RimUnitySrgb_NoiseAtlasTex; // @default = 1
    float _RimUnitySrgb_PolarVfxTex; // @default = 1
    float _RimUnitySrgb_SlashPatternTex; // @default = 1
}RU_Material_0;

#line 76
layout(binding = 1, set = 2)
uniform sampler2D _NoiseAtlasTex; // @default = gray


#line 78



#line 87
layout(binding = 3, set = 2)
uniform sampler2D _PolarVfxTex; // @default = gray


#line 89



#line 98
layout(binding = 5, set = 2)
uniform sampler2D _SlashPatternTex; // @default = gray


#line 100



#line 14946 1
float saturate_0(float x_0)
{

#line 14954
    return clamp(x_0, 0.0, 1.0);
}


#line 80 0
vec4 RU_tex2D_NoiseAtlasTex_0(vec2 uv_0)
{

#line 80
    return (RU_SampleLinear(texture(_NoiseAtlasTex, (vec2(uv_0.x, 1.0 - uv_0.y))), RU_Material_0._RimUnitySrgb_NoiseAtlasTex));
}


#line 91
vec4 RU_tex2D_PolarVfxTex_0(vec2 uv_1)
{

#line 91
    return (RU_SampleLinear(texture(_PolarVfxTex, (vec2(uv_1.x, 1.0 - uv_1.y))), RU_Material_0._RimUnitySrgb_PolarVfxTex));
}


#line 118
struct v2f_0
{
    vec4 vertex_0;
    vec2 uv_2;
    vec3 localNormal_0;
    vec3 localPos_0;
    vec4 color_0;
};


#line 118
vec4 modeCrossFlash_0(v2f_0 i_0)
{

#line 118
    float t_0 = saturate_0(RU_Material_0._Progress);

#line 118
    float r_0 = length(i_0.uv_2 * 2.0 - 1.0);

#line 118
    if((i_0.color_0.y) > 0.5)
    {

#line 118
        float _S1 = i_0.uv_2.x;

#line 118
        float along_0 = i_0.uv_2.y;

#line 118
        vec4 n_0 = RU_tex2D_NoiseAtlasTex_0(vec2(_S1 * 1.5 + RU_Material_0._Seed, along_0 * 2.20000004768371582 - RU_Material_0._EffectTime * 4.0));

#line 118
        float ends_0 = pow(max(saturate_0(sin(along_0 * 3.14159274101257324)), 0.00009999999747379), 0.55000001192092896);

#line 118
        float d_0 = (abs(_S1 * 2.0 - 1.0) + (n_0.x - 0.5) * 0.14000000059604645 * RU_Material_0._Distortion) / max(0.05999999865889549, ends_0 * mix(1.0, 0.2800000011920929, t_0));

#line 118
        float inkMask_0 = (1.0 - RU_CompatSmoothstep(0.68000000715255737, 1.01999998092651367, d_0)) * ends_0;

#line 118
        float razorCore_0 = (exp2((- d_0 * d_0 * 22.0))) * ends_0 * (1.0 - RU_CompatSmoothstep(0.15000000596046448, 0.85000002384185791, t_0));

#line 118
        float fade_0 = RU_CompatSmoothstep(0.0, 0.05000000074505806, t_0) * (1.0 - RU_CompatSmoothstep(0.34999999403953552, 1.0, t_0)) * RU_Linear(RU_Material_0._Color).w * i_0.color_0.w;

#line 118
        return vec4((mix(vec3(0.01200000010430813, 0.00300000002607703, 0.03799999877810478), mix(RU_Linear(RU_Material_0._Color).xyz * 1.04999995231628418, RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.14999997615814209, vec3(saturate_0(n_0.y * 0.69999998807907104 + (1.0 - d_0) * 0.30000001192092896))), vec3((1.0 - RU_CompatSmoothstep(0.2800000011920929, 0.68000000715255737, d_0)) * ends_0 * 0.92000001668930054)) + mix(RU_Linear(RU_Material_0._SecondaryColor).xyz, vec3(1.0, 0.93999999761581421, 1.0), vec3(0.72000002861022949)) * 1.85000002384185791 * razorCore_0) * RU_Material_0._Intensity * inkMask_0 * fade_0, saturate_0(inkMask_0 * 0.92000001668930054 * (1.0 - razorCore_0 * 0.64999997615814209)) * fade_0);
    }

#line 118
    float star_0 = pow(max(RU_tex2D_PolarVfxTex_0(i_0.uv_2).y, 0.00009999999747379), 1.45000004768371582) * (1.0 - RU_CompatSmoothstep(0.11999999731779099, 0.92000001668930054, t_0));

#line 118
    float corePin_0 = (exp2((- r_0 * r_0 * (48.0 + t_0 * 40.0)))) * (1.0 - RU_CompatSmoothstep(0.03999999910593033, 0.44999998807907104, t_0));

#line 118
    float voidRing_0 = (exp2((- RU_CompatPow2((r_0 - (0.14000000059604645 + t_0 * 0.41999998688697815)) / 0.06499999761581421)))) * (exp2((- t_0 * 16.0)));

#line 118
    float fade2_0 = (1.0 - RU_CompatSmoothstep(0.41999998688697815, 1.0, t_0)) * RU_Linear(RU_Material_0._Color).w * i_0.color_0.w;

#line 118
    float _S2 = 1.0 - corePin_0;

#line 118
    return vec4(mix(mix(RU_Linear(RU_Material_0._Color).xyz * 0.94999998807907104, RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.10000002384185791, vec3(saturate_0(star_0 * 0.60000002384185791 + RU_tex2D_NoiseAtlasTex_0(i_0.uv_2 * 2.20000004768371582 + vec2(RU_Material_0._Seed * 0.37000000476837158, - RU_Material_0._EffectTime * 1.60000002384185791)).y * 0.40000000596046448))) * star_0 * 1.04999995231628418 + mix(RU_Linear(RU_Material_0._SecondaryColor).xyz, vec3(1.0, 0.94999998807907104, 1.0), vec3(0.75)) * 2.09999990463256836 * (corePin_0 * 1.25 + star_0 * star_0 * 0.55000001192092896), vec3(0.00999999977648258, 0.0020000000949949, 0.03200000151991844), vec3(saturate_0(voidRing_0 * 0.92000001668930054 * _S2))) * RU_Material_0._Intensity * saturate_0(star_0 + corePin_0 + voidRing_0) * fade2_0, saturate_0(voidRing_0 * 0.89999997615814209 + star_0 * 0.25 * _S2) * fade2_0);
}


#line 102
vec4 RU_tex2D_SlashPatternTex_0(vec2 uv_3)
{

#line 102
    return (RU_SampleLinear(texture(_SlashPatternTex, (vec2(uv_3.x, 1.0 - uv_3.y))), RU_Material_0._RimUnitySrgb_SlashPatternTex));
}


#line 118
vec4 modeShockRing_0(v2f_0 i_1)
{

#line 118
    float t_1 = saturate_0(RU_Material_0._Progress);

#line 118
    float radial_0 = i_1.uv_2.x;

#line 118
    float angleU_0 = i_1.uv_2.y;

#line 118
    vec4 n_1 = RU_tex2D_NoiseAtlasTex_0(vec2(angleU_0 * 3.0 + RU_Material_0._Seed * 0.31000000238418579, radial_0 * 1.79999995231628418 - RU_Material_0._EffectTime * 2.59999990463256836));

#line 118
    float rWarp_0 = saturate_0(radial_0 + (n_1.x - 0.5) * 0.11999999731779099 * RU_Material_0._Distortion);

#line 118
    float ringEnv_0 = RU_CompatSmoothstep(0.2800000011920929, 0.51999998092651367, rWarp_0) * (1.0 - RU_CompatSmoothstep(0.75999999046325684, 0.95999997854232788, rWarp_0));

#line 118
    float crest_0 = (exp2((- RU_CompatPow2((rWarp_0 - 0.6600000262260437) * 14.0))));

#line 118
    float _S3 = n_1.y;

#line 118
    float breakupField_0 = RU_tex2D_SlashPatternTex_0(vec2(radial_0, angleU_0 * 2.0 - RU_Material_0._EffectTime * 2.0)).y * 0.47999998927116394 + _S3 * 0.37000000476837158 + n_1.w * 0.15000000596046448;

#line 118
    float thresh_0 = mix(0.10000000149011612, 0.86000001430511475, pow(max(t_1, 0.00009999999747379), 0.92000001668930054));

#line 118
    float inkBand_0 = RU_CompatSmoothstep(thresh_0 - 0.18000000715255737, thresh_0 + 0.03999999910593033, breakupField_0 + crest_0 * 0.41999998688697815 + (exp2((- RU_CompatPow2((rWarp_0 - 0.75999999046325684) * 11.0)))) * (1.0 - crest_0 * 0.75) * 0.34999999403953552) * ringEnv_0;

#line 118
    float glowBand_0 = RU_CompatSmoothstep(thresh_0 - 0.01999999955296516, thresh_0 + 0.14000000059604645, breakupField_0 + crest_0 * 0.55000001192092896) * ringEnv_0;

#line 118
    float fade_1 = RU_CompatSmoothstep(0.0, 0.05000000074505806, t_1) * (1.0 - RU_CompatSmoothstep(0.62000000476837158, 1.0, t_1)) * RU_Linear(RU_Material_0._Color).w * i_1.color_0.w;

#line 118
    return vec4((mix(vec3(0.01200000010430813, 0.00300000002607703, 0.04199999943375587) * inkBand_0, mix(RU_Linear(RU_Material_0._Color).xyz * 0.85000002384185791, RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.04999995231628418, vec3(saturate_0(_S3 * 0.75 + crest_0 * 0.34999999403953552))), vec3(glowBand_0 * 0.87999999523162842)) + mix(RU_Linear(RU_Material_0._SecondaryColor).xyz, vec3(1.0, 0.94999998807907104, 1.0), vec3(0.64999997615814209)) * 1.64999997615814209 * crest_0 * glowBand_0 * (0.64999997615814209 + 0.64999997615814209 * _S3)) * (RU_Material_0._Intensity * i_1.color_0.xyz) * saturate_0(inkBand_0 + glowBand_0) * fade_1, saturate_0(inkBand_0 * 0.86000001430511475 * (1.0 - saturate_0(crest_0 * glowBand_0) * 0.55000001192092896) + glowBand_0 * 0.25) * fade_1);
}


#line 118
vec4 modeBlastSpikes_0(v2f_0 i_2)
{

#line 118
    float across_0 = i_2.uv_2.x;

#line 118
    float along_1 = i_2.uv_2.y;

#line 118
    float bladeSeed_0 = i_2.color_0.x;

#line 118
    float _S4 = bladeSeed_0 * 0.07000000029802322;

#line 118
    float localT_0 = saturate_0((saturate_0(RU_Material_0._Progress) - _S4) / max(1.0 - _S4, 0.25));

#line 118
    float xCenter_0 = abs(across_0 * 2.0 - 1.0);

#line 118
    float taper_0 = mix(0.95999997854232788, 0.05999999865889549, pow(max(along_1, 0.00009999999747379), 0.69999998807907104));

#line 118
    float outerShape_0 = (1.0 - RU_CompatSmoothstep(taper_0 * 0.62000000476837158, taper_0, xCenter_0)) * RU_CompatSmoothstep(0.0, 0.07999999821186066, along_1) * (1.0 - RU_CompatSmoothstep(0.87999999523162842, 1.0, along_1));

#line 118
    float _S5 = localT_0 * 0.89999997615814209;

#line 118
    float _S6 = RU_tex2D_NoiseAtlasTex_0(vec2(across_0 * 1.39999997615814209 + bladeSeed_0 * 1.70000004768371582, along_1 * 1.79999995231628418 - RU_Material_0._EffectTime * 3.40000009536743164)).y;

#line 118
    float mask_0 = outerShape_0 * RU_CompatSmoothstep(_S5 - 0.41999998688697815, _S5 + 0.11999999731779099, along_1) * RU_CompatSmoothstep(mix(0.03999999910593033, 0.86000001430511475, localT_0), mix(0.18000000715255737, 0.98000001907348633, localT_0), RU_tex2D_SlashPatternTex_0(vec2(across_0, along_1 * 1.39999997615814209 - localT_0 * 1.5 + bladeSeed_0)).y * 0.51999998092651367 + _S6 * 0.47999998927116394 + (1.0 - xCenter_0) * 0.34999999403953552);

#line 118
    float spine_0 = (exp2((- RU_CompatPow2(xCenter_0 / max(taper_0 * 0.23999999463558197, 0.02999999932944775))))) * mask_0 * (0.60000002384185791 + 0.60000002384185791 * _S6);

#line 118
    float fade_2 = RU_CompatSmoothstep(0.0, 0.03999999910593033, localT_0) * (1.0 - RU_CompatSmoothstep(0.55000001192092896, 1.0, localT_0)) * RU_Linear(RU_Material_0._Color).w * i_2.color_0.w;

#line 118
    return vec4((mix(vec3(0.01400000043213367, 0.00300000002607703, 0.04500000178813934), mix(RU_Linear(RU_Material_0._Color).xyz * 0.87999999523162842, RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.14999997615814209, vec3(saturate_0(along_1 * 0.64999997615814209 + _S6 * 0.40000000596046448))), vec3((1.0 - RU_CompatSmoothstep(taper_0 * 0.2800000011920929, taper_0 * 0.68000000715255737, xCenter_0)) * outerShape_0 * 0.92000001668930054)) + mix(RU_Linear(RU_Material_0._SecondaryColor).xyz, vec3(1.0, 0.94999998807907104, 1.0), vec3(0.68000000715255737)) * 1.85000002384185791 * spine_0) * RU_Material_0._Intensity * mask_0 * fade_2, saturate_0(mask_0 * 0.89999997615814209 * (1.0 - spine_0 * 0.62000000476837158)) * fade_2);
}


#line 118
vec4 modePlumeDome_0(v2f_0 i_3)
{

#line 118
    float t_2 = saturate_0(RU_Material_0._Progress);

#line 118
    float ndotv_0 = saturate_0(abs(normalize(i_3.localNormal_0 + vec3(0.0, 0.00009999999747379, 0.0)).y));

#line 118
    vec4 atlasA_0 = RU_tex2D_NoiseAtlasTex_0(i_3.uv_2 * vec2(3.0, 1.60000002384185791) + vec2(RU_Material_0._Seed * 0.40999999642372131, - RU_Material_0._EffectTime * 0.80000001192092896 - t_2 * 0.55000001192092896));

#line 118
    float _S7 = atlasA_0.z;

#line 118
    vec4 atlasB_0 = RU_tex2D_NoiseAtlasTex_0(i_3.uv_2 * vec2(5.19999980926513672, 2.79999995231628418) + vec2(- RU_Material_0._Seed * 0.28999999165534973 + (_S7 - 0.5) * 0.23999999463558197 * RU_Material_0._Distortion, - RU_Material_0._EffectTime * 1.35000002384185791 - t_2 * 0.94999998807907104));

#line 118
    float _S8 = atlasB_0.x;

#line 118
    float smokeField_0 = _S7 * 0.56000000238418579 + _S8 * 0.43999999761581421;

#line 118
    float crackVeins_0 = pow(max(RU_CompatSmoothstep(0.47999998927116394, 0.93999999761581421, saturate_0(atlasA_0.y * 0.55000001192092896 + atlasB_0.y * 0.72000002861022949)), 0.00009999999747379), 1.75);

#line 118
    float dissolve_0 = mix(0.05999999865889549, 0.92000001668930054, pow(max(t_2, 0.00009999999747379), 1.08000004291534424));

#line 118
    float _S9 = 1.0 - t_2;

#line 118
    float mask_1 = RU_CompatSmoothstep(dissolve_0 - 0.14000000059604645, dissolve_0 + 0.07999999821186066, smokeField_0 * 0.69999998807907104 + atlasB_0.w * 0.30000001192092896 + _S9 * 0.25999999046325684) * (0.30000001192092896 + 0.69999998807907104 * RU_CompatSmoothstep(0.03999999910593033, 0.31999999284744263, ndotv_0));

#line 118
    float heat_0 = pow(max(_S9, 0.00009999999747379), 1.64999997615814209);

#line 118
    float fissureGlow_0 = crackVeins_0 * (0.44999998807907104 + 0.85000002384185791 * heat_0);

#line 118
    float _S10 = 0.64999997615814209 * heat_0;

#line 118
    float rimGlow_0 = pow(max(1.0 - ndotv_0, 0.00009999999747379), 2.34999990463256836) * (0.34999999403953552 + 0.75 * _S8) * (0.44999998807907104 + _S10);

#line 118
    float fade_3 = RU_CompatSmoothstep(0.0, 0.03999999910593033, t_2) * (1.0 - RU_CompatSmoothstep(0.68000000715255737, 1.0, t_2)) * RU_Linear(RU_Material_0._Color).w * i_3.color_0.w;

#line 118
    return vec4((mix(mix(vec3(0.01200000010430813, 0.00400000018998981, 0.03599999845027924), RU_Linear(RU_Material_0._Color).xyz * 0.25999999046325684, vec3(saturate_0(smokeField_0 * 0.55000001192092896 + saturate_0(i_3.localPos_0.y * 1.25 + 0.10000000149011612) * 0.34999999403953552))), RU_Linear(RU_Material_0._Color).xyz * (0.55000001192092896 + _S10), vec3(saturate_0(rimGlow_0 * 0.85000002384185791 + crackVeins_0 * 0.5))) + mix(RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.35000002384185791, vec3(1.0, 0.93999999761581421, 1.0), vec3(0.47999998927116394)) * 1.75 * (fissureGlow_0 * 1.04999995231628418 + rimGlow_0 * 0.55000001192092896 + (exp2((- t_2 * 20.0))) * ndotv_0 * 0.75)) * (RU_Material_0._Intensity * i_3.color_0.xyz) * mask_1 * fade_3, saturate_0(mask_1 * mix(0.92000001668930054, 0.51999998092651367, saturate_0(fissureGlow_0 * 0.80000001192092896))) * fade_3);
}


#line 118
vec4 modeGroundRune_0(v2f_0 i_4)
{

#line 118
    float t_3 = saturate_0(RU_Material_0._Progress);

#line 118
    vec2 p_0 = i_4.uv_2 * 2.0 - 1.0;

#line 118
    float r_1 = length(p_0);

#line 118
    float rot_0 = RU_Material_0._EffectTime * 0.44999998807907104 + RU_Material_0._Seed;

#line 118
    float s_0 = sin(rot_0);

#line 118
    float c_0 = cos(rot_0);

#line 118
    float _S11 = p_0.x;

#line 118
    float _S12 = p_0.y;

#line 118
    vec4 n_2 = RU_tex2D_NoiseAtlasTex_0(i_4.uv_2 * 2.20000004768371582 + vec2(RU_Material_0._Seed, - RU_Material_0._EffectTime * 0.34999999403953552));

#line 118
    float _S13 = t_3 * 3.0;

#line 118
    float cracks_0 = pow(max(RU_tex2D_PolarVfxTex_0(i_4.uv_2).z, 0.00009999999747379), 1.25) * (1.0 - RU_CompatSmoothstep(_S13, _S13 + 0.15999999642372131, r_1));

#line 118
    float rune_0 = pow(max(RU_tex2D_PolarVfxTex_0(vec2(_S11 * c_0 - _S12 * s_0, _S11 * s_0 + _S12 * c_0) * 0.5 + 0.5).w, 0.00009999999747379), 1.35000002384185791) * RU_CompatSmoothstep(0.0, 0.07000000029802322, t_3) * (1.0 - RU_CompatSmoothstep(0.41999998688697815, 0.93999999761581421, t_3));

#line 118
    float scorch_0 = (exp2((- r_1 * r_1 * 3.20000004768371582))) * (0.57999998331069946 + 0.41999998688697815 * n_2.z) * (1.0 - RU_CompatSmoothstep(0.55000001192092896, 1.0, t_3));

#line 118
    float heat_1 = pow(max(1.0 - t_3, 0.00009999999747379), 1.60000002384185791);

#line 118
    float fade_4 = (1.0 - RU_CompatSmoothstep(0.62000000476837158, 1.0, t_3)) * (1.0 - RU_CompatSmoothstep(0.87999999523162842, 1.0, r_1)) * RU_Linear(RU_Material_0._Color).w * i_4.color_0.w;

#line 118
    return vec4((vec3(0.00999999977648258, 0.00300000002607703, 0.02800000086426735) * scorch_0 + mix(RU_Linear(RU_Material_0._Color).xyz * 0.94999998807907104, mix(RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.20000004768371582, vec3(1.0, 0.93999999761581421, 1.0), vec3(0.5)) * 1.54999995231628418, vec3(heat_1 * saturate_0(cracks_0 * 1.20000004768371582))) * cracks_0 * 1.04999995231628418 + mix(RU_Linear(RU_Material_0._Color).xyz * 0.85000002384185791, RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.14999997615814209, vec3(0.44999998807907104 + 0.44999998807907104 * n_2.y)) * (0.85000002384185791 + heat_1 * 0.44999998807907104) * rune_0 * 0.81999999284744263) * (RU_Material_0._Intensity * i_4.color_0.xyz) * saturate_0(scorch_0 * 0.85000002384185791 + cracks_0 * 0.94999998807907104 + rune_0 * 0.85000002384185791) * fade_4, saturate_0(scorch_0 * 0.8399999737739563 * (1.0 - saturate_0(cracks_0 * heat_1 * 0.80000001192092896 + rune_0 * 0.44999998807907104) * 0.44999998807907104) + cracks_0 * 0.41999998688697815 + rune_0 * 0.25) * fade_4);
}


#line 118
vec4 modeMachCone_0(v2f_0 i_5)
{

#line 118
    float t_4 = saturate_0(RU_Material_0._Progress);

#line 118
    float around_0 = i_5.uv_2.x;

#line 118
    float along_2 = i_5.uv_2.y;

#line 118
    float fresnel_0 = pow(max(1.0 - saturate_0(abs(normalize(i_5.localNormal_0 + vec3(0.0, 0.00009999999747379, 0.0)).y)), 0.00009999999747379), 1.64999997615814209);

#line 118
    float noseRim_0 = (exp2((- RU_CompatPow2((along_2 - 0.11999999731779099) * 12.0))));

#line 118
    float _S14 = RU_tex2D_NoiseAtlasTex_0(vec2(around_0 * 3.0 + RU_Material_0._Seed * 0.30000001192092896, along_2 * 2.20000004768371582 - RU_Material_0._EffectTime * 4.40000009536743164)).y * 0.44999998807907104;

#line 118
    float windNeedles_0 = (RU_tex2D_SlashPatternTex_0(vec2(along_2, around_0 * 2.0 - RU_Material_0._EffectTime * 3.59999990463256836 + RU_Material_0._Seed)).w * 0.72000002861022949 + _S14) * RU_CompatSmoothstep(0.03999999910593033, 0.23999999463558197, along_2) * (1.0 - RU_CompatSmoothstep(0.64999997615814209, 0.98000001907348633, along_2));

#line 118
    float fade_5 = RU_CompatSmoothstep(0.0, 0.07000000029802322, t_4) * (1.0 - RU_CompatSmoothstep(0.55000001192092896, 1.0, t_4)) * RU_Linear(RU_Material_0._Color).w * i_5.color_0.w;

#line 118
    float rimEnergy_0 = saturate_0(noseRim_0 * 0.85000002384185791 + fresnel_0 * windNeedles_0 * 0.85000002384185791);

#line 118
    float mask_2 = RU_CompatSmoothstep(0.0, 0.07999999821186066, along_2) * (1.0 - RU_CompatSmoothstep(0.72000002861022949, 1.0, along_2)) * RU_CompatSmoothstep(mix(0.11999999731779099, 0.85000002384185791, t_4), mix(0.31999999284744263, 0.98000001907348633, t_4), windNeedles_0 + noseRim_0 * 0.64999997615814209 + fresnel_0 * 0.41999998688697815);

#line 118
    return vec4((mix(vec3(0.01499999966472387, 0.00400000018998981, 0.05000000074505806), mix(RU_Linear(RU_Material_0._Color).xyz * 0.87999999523162842, RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.14999997615814209, vec3(saturate_0(fresnel_0 * 0.64999997615814209 + _S14))), vec3(saturate_0(windNeedles_0 * 0.75 + fresnel_0 * 0.55000001192092896))) + mix(RU_Linear(RU_Material_0._SecondaryColor).xyz, vec3(1.0, 0.94999998807907104, 1.0), vec3(0.64999997615814209)) * 1.64999997615814209 * rimEnergy_0) * (RU_Material_0._Intensity * i_5.color_0.xyz) * mask_2 * fade_5, saturate_0(mask_2 * 0.72000002861022949 * (1.0 - rimEnergy_0 * 0.55000001192092896)) * fade_5);
}


#line 118
vec4 modePhaseRift_0(v2f_0 i_6)
{

#line 118
    float t_5 = saturate_0(RU_Material_0._Progress);

#line 118
    float across_1 = i_6.uv_2.x * 2.0 - 1.0;

#line 118
    float along_3 = i_6.uv_2.y;

#line 118
    vec4 n_3 = RU_tex2D_NoiseAtlasTex_0(vec2(across_1 * 1.20000004768371582 + RU_Material_0._Seed, along_3 * 2.59999990463256836 - RU_Material_0._EffectTime * 4.19999980926513672));

#line 118
    float ends_1 = pow(max(saturate_0(sin(along_3 * 3.14159274101257324)), 0.00009999999747379), 0.60000002384185791);

#line 118
    float d_1 = abs(across_1 + (n_3.x - 0.5) * 0.2199999988079071 * RU_Material_0._Distortion) / max(0.07000000029802322, ends_1 * (0.30000001192092896 + 0.6600000262260437 * (RU_CompatSmoothstep(0.0, 0.14000000059604645, t_5) * (1.0 - RU_CompatSmoothstep(0.31999999284744263, 1.0, t_5)))));

#line 118
    float voidCore_0 = 1.0 - RU_CompatSmoothstep(0.41999998688697815, 0.62000000476837158, d_1);

#line 118
    float _S15 = n_3.y;

#line 118
    float electricEdge_0 = (exp2((- RU_CompatPow2((d_1 - 0.68000000715255737) * 9.0)))) * (0.64999997615814209 + 0.64999997615814209 * _S15);

#line 118
    float _S16 = 1.0 - voidCore_0;

#line 118
    float outerAura_0 = (exp2((- RU_CompatPow2((d_1 - 0.81999999284744263) * 3.79999995231628418)))) * (0.44999998807907104 + 0.55000001192092896 * RU_tex2D_SlashPatternTex_0(vec2(saturate_0(abs(across_1)), along_3 * 2.0 - RU_Material_0._EffectTime * 3.5)).y) * (1.0 - RU_CompatSmoothstep(0.94999998807907104, 1.45000004768371582, d_1)) * _S16;

#line 118
    float fade_6 = RU_CompatSmoothstep(0.0, 0.05000000074505806, t_5) * (1.0 - RU_CompatSmoothstep(0.75, 1.0, t_5)) * RU_Linear(RU_Material_0._Color).w * i_6.color_0.w * ends_1;

#line 118
    return vec4((vec3(0.00499999988824129, 0.00100000004749745, 0.01600000075995922) * voidCore_0 + mix(RU_Linear(RU_Material_0._Color).xyz * 1.04999995231628418, RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.25, vec3(_S15)) * outerAura_0 * 0.94999998807907104 + mix(RU_Linear(RU_Material_0._SecondaryColor).xyz, vec3(1.0, 0.93999999761581421, 1.0), vec3(0.68000000715255737)) * 1.75 * electricEdge_0) * mix(1.0, RU_Material_0._Intensity, _S16) * i_6.color_0.xyz * saturate_0(voidCore_0 + electricEdge_0 + outerAura_0) * fade_6, saturate_0(voidCore_0 * 0.97000002861022949 + outerAura_0 * 0.55000001192092896 + electricEdge_0 * 0.2199999988079071) * fade_6);
}


#line 118
layout(location = 0)
out vec4 entryPointParam_frag_0;


#line 118
layout(location = 1) in vec2 i_uv_0; // @vertex TexCoord0 optional


#line 118
layout(location = 5) in vec3 i_localNormal_0; // @vertex TexCoord1 optional


#line 118
layout(location = 6) in vec3 i_localPos_0; // @vertex TexCoord2 optional


#line 118
layout(location = 2) in vec4 i_color_0; // @vertex Color optional


#line 118
void RU_SourceMain()
{

#line 118
    if((RU_Material_0._Mode) < 0.5)
    {

#line 118
        v2f_0 _S17 = v2f_0(gl_FragCoord, i_uv_0, i_localNormal_0, i_localPos_0, i_color_0);

#line 118
        entryPointParam_frag_0 = modeCrossFlash_0(_S17);

#line 118
        return;
    }

#line 118
    if((RU_Material_0._Mode) < 1.5)
    {

#line 118
        v2f_0 _S18 = v2f_0(gl_FragCoord, i_uv_0, i_localNormal_0, i_localPos_0, i_color_0);

#line 118
        entryPointParam_frag_0 = modeShockRing_0(_S18);

#line 118
        return;
    }

#line 118
    if((RU_Material_0._Mode) < 2.5)
    {

#line 118
        v2f_0 _S19 = v2f_0(gl_FragCoord, i_uv_0, i_localNormal_0, i_localPos_0, i_color_0);

#line 118
        entryPointParam_frag_0 = modeBlastSpikes_0(_S19);

#line 118
        return;
    }

#line 118
    if((RU_Material_0._Mode) < 3.5)
    {

#line 118
        v2f_0 _S20 = v2f_0(gl_FragCoord, i_uv_0, i_localNormal_0, i_localPos_0, i_color_0);

#line 118
        entryPointParam_frag_0 = modePlumeDome_0(_S20);

#line 118
        return;
    }

#line 118
    if((RU_Material_0._Mode) < 4.5)
    {

#line 118
        v2f_0 _S21 = v2f_0(gl_FragCoord, i_uv_0, i_localNormal_0, i_localPos_0, i_color_0);

#line 118
        entryPointParam_frag_0 = modeGroundRune_0(_S21);

#line 118
        return;
    }

#line 118
    if((RU_Material_0._Mode) < 5.5)
    {

#line 118
        v2f_0 _S22 = v2f_0(gl_FragCoord, i_uv_0, i_localNormal_0, i_localPos_0, i_color_0);

#line 118
        entryPointParam_frag_0 = modeMachCone_0(_S22);

#line 118
        return;
    }

#line 118
    v2f_0 _S23 = v2f_0(gl_FragCoord, i_uv_0, i_localNormal_0, i_localPos_0, i_color_0);

#line 118
    entryPointParam_frag_0 = modePhaseRift_0(_S23);

#line 118
    return;
}


// @rimunity-host-matrices 1

void main() { RU_SourceMain(); entryPointParam_frag_0.rgb = RU_Encode(entryPointParam_frag_0.rgb); }

// @rimunity-linear-program 1
