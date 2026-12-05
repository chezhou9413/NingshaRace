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
    vec4 _Color; // @default = vec4(0.7, 0.38, 1, 1) @color
    float _Distortion; // @default = 0.65
    float _EffectTime; // @default = 0
    float _Glow; // @default = 1.2
    float _Intensity; // @default = 1
    float _Mode; // @default = 0
    float _Progress; // @default = 0
    vec4 _SecondaryColor; // @default = vec4(0.45, 0.86, 1, 1) @color
    float _Seed; // @default = 0
};


#line 67
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(0.7, 0.38, 1, 1) @color
    float _Distortion; // @default = 0.65
    float _EffectTime; // @default = 0
    float _Glow; // @default = 1.2
    float _Intensity; // @default = 1
    float _Mode; // @default = 0
    float _Progress; // @default = 0
    vec4 _SecondaryColor; // @default = vec4(0.45, 0.86, 1, 1) @color
    float _Seed; // @default = 0
    float _RimUnitySrgb_DisplacementTex; // @default = 1
    float _RimUnitySrgb_NoiseAtlasTex; // @default = 1
    float _RimUnitySrgb_PolarVfxTex; // @default = 1
    float _RimUnitySrgb_SlashPatternTex; // @default = 1
}RU_Material_0;

#line 78
layout(binding = 1, set = 2)
uniform sampler2D _DisplacementTex; // @default = gray


#line 80



#line 89
layout(binding = 3, set = 2)
uniform sampler2D _NoiseAtlasTex; // @default = gray


#line 91



#line 111
layout(binding = 7, set = 2)
uniform sampler2D _SlashPatternTex; // @default = gray


#line 113



#line 100
layout(binding = 5, set = 2)
uniform sampler2D _PolarVfxTex; // @default = gray


#line 102



#line 14946 1
float saturate_0(float x_0)
{

#line 14954
    return clamp(x_0, 0.0, 1.0);
}


#line 82 0
vec4 RU_tex2D_DisplacementTex_0(vec2 uv_0)
{

#line 82
    return (RU_SampleLinear(texture(_DisplacementTex, (vec2(uv_0.x, 1.0 - uv_0.y))), RU_Material_0._RimUnitySrgb_DisplacementTex));
}


#line 93
vec4 RU_tex2D_NoiseAtlasTex_0(vec2 uv_1)
{

#line 93
    return (RU_SampleLinear(texture(_NoiseAtlasTex, (vec2(uv_1.x, 1.0 - uv_1.y))), RU_Material_0._RimUnitySrgb_NoiseAtlasTex));
}


#line 115
vec4 RU_tex2D_SlashPatternTex_0(vec2 uv_2)
{

#line 115
    return (RU_SampleLinear(texture(_SlashPatternTex, (vec2(uv_2.x, 1.0 - uv_2.y))), RU_Material_0._RimUnitySrgb_SlashPatternTex));
}


#line 133
struct v2f_0
{
    vec4 vertex_0;
    vec2 uv_3;
    vec4 color_0;
};


#line 133
vec4 trail_0(v2f_0 i_0)
{

#line 133
    float _S1 = i_0.uv_3.x;

#line 133
    float across_0 = _S1 * 2.0 - 1.0;

#line 133
    float distU_0 = i_0.uv_3.y;

#line 133
    float fadeAge_0 = saturate_0(i_0.color_0.w);

#line 133
    vec4 atlas_0 = RU_tex2D_NoiseAtlasTex_0(vec2(_S1 * 1.14999997615814209, distU_0 * 0.85000002384185791 - RU_Material_0._EffectTime * 2.90000009536743164));

#line 133
    float _S2 = abs(across_0);

#line 133
    vec4 pat_0 = RU_tex2D_SlashPatternTex_0(vec2(saturate_0(_S2), distU_0 * 1.10000002384185791 - RU_Material_0._EffectTime * 3.09999990463256836));

#line 133
    float _S3 = atlas_0.x;

#line 133
    float x_1 = across_0 - ((RU_tex2D_DisplacementTex_0(vec2(distU_0 * 0.94999998807907104 - RU_Material_0._EffectTime * 2.40000009536743164, across_0 * 0.55000001192092896 + RU_Material_0._Seed * 0.37000000476837158)).xy * 2.0 - 1.0).x * 0.14000000059604645 + (_S3 - 0.5) * 0.15000000596046448) * RU_Material_0._Distortion;

#line 133
    float ax_0 = abs(x_1);

#line 133
    float _S4 = pat_0.y;

#line 133
    float inkEnv_0 = (1.0 - RU_CompatSmoothstep(0.44999998807907104, 0.94999998807907104, ax_0)) * RU_CompatSmoothstep(mix(0.8399999737739563, 0.11999999731779099, fadeAge_0), mix(0.95999997854232788, 0.2800000011920929, fadeAge_0), atlas_0.z * 0.55000001192092896 + _S4 * 0.44999998807907104 + (1.0 - ax_0) * 0.34999999403953552);

#line 133
    float _S5 = - x_1 * x_1;

#line 133
    float core_0 = (exp2((_S5 * 88.0))) * (0.77999997138977051 + 0.31999999284744263 * _S3);

#line 133
    float ribbonFlame_0 = (exp2((_S5 * (8.5 + _S4 * 8.0)))) * (0.55000001192092896 + 0.60000002384185791 * _S4);

#line 133
    float plasmaVein_0 = (exp2((_S5 * 20.0))) * atlas_0.y * (0.60000002384185791 + 0.5 * pat_0.z);

#line 133
    float halo_0 = (exp2((- across_0 * across_0 * 4.0))) * (1.0 - RU_CompatSmoothstep(0.75, 1.0, _S2));

#line 133
    vec3 violet_0 = mix(RU_Linear(RU_Material_0._Color).xyz * 1.04999995231628418, RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.25, vec3(saturate_0(plasmaVein_0 * 0.69999998807907104 + core_0 * 0.34999999403953552)));

#line 133
    float fade_0 = fadeAge_0 * RU_Linear(RU_Material_0._Color).w * (1.0 - RU_CompatSmoothstep(0.77999997138977051, 1.0, _S2));

#line 133
    return vec4((mix(vec3(0.01499999966472387, 0.00400000018998981, 0.05000000074505806) * inkEnv_0 * 0.92000001668930054, violet_0 * (0.69999998807907104 + 0.44999998807907104 * _S3), vec3(saturate_0(ribbonFlame_0 * 1.04999995231628418))) + violet_0 * (halo_0 * RU_Material_0._Glow * 0.20000000298023224 + plasmaVein_0 * (0.94999998807907104 + RU_Material_0._Glow * 0.34999999403953552)) + mix(RU_Linear(RU_Material_0._SecondaryColor).xyz, vec3(1.0, 0.94999998807907104, 1.0), vec3(0.72000002861022949)) * (1.85000002384185791 + RU_Material_0._Glow * 0.64999997615814209) * core_0) * (RU_Material_0._Intensity * i_0.color_0.xyz) * saturate_0(inkEnv_0 + ribbonFlame_0 + core_0 + halo_0 * 0.44999998807907104) * fade_0, saturate_0(inkEnv_0 * 0.8399999737739563 * (1.0 - saturate_0(core_0 + plasmaVein_0 * 0.55000001192092896) * 0.68000000715255737) + ribbonFlame_0 * 0.2199999988079071) * fade_0);
}


#line 133
vec4 coreBeam_0(v2f_0 i_1)
{

#line 133
    float _S6 = i_1.uv_3.x;

#line 133
    float across_1 = _S6 * 2.0 - 1.0;

#line 133
    float distU_1 = i_1.uv_3.y;

#line 133
    vec4 atlas_1 = RU_tex2D_NoiseAtlasTex_0(vec2(_S6 * 1.20000004768371582, distU_1 * 1.35000002384185791 - RU_Material_0._EffectTime * 4.80000019073486328));

#line 133
    float ax_1 = abs(across_1 + (atlas_1.x - 0.5) * 0.07999999821186066 * RU_Material_0._Distortion);

#line 133
    float _S7 = - ax_1 * ax_1;

#line 133
    float darkBorder_0 = (exp2((_S7 * 10.0))) * (1.0 - RU_CompatSmoothstep(0.55000001192092896, 0.98000001907348633, ax_1));

#line 133
    float needle_0 = (exp2((_S7 * 110.0)));

#line 133
    float _S8 = atlas_1.y;

#line 133
    float slipstream_0 = (exp2((_S7 * 18.0))) * (0.44999998807907104 + 0.69999998807907104 * RU_tex2D_SlashPatternTex_0(vec2(saturate_0(abs(across_1)), distU_1 * 1.5 - RU_Material_0._EffectTime * 5.19999980926513672)).w + 0.40000000596046448 * _S8);

#line 133
    float fade_1 = saturate_0(i_1.color_0.w) * RU_Linear(RU_Material_0._Color).w;

#line 133
    return vec4((vec3(0.01400000043213367, 0.00400000018998981, 0.04800000041723251) * darkBorder_0 + mix(RU_Linear(RU_Material_0._Color).xyz * 1.04999995231628418, RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.29999995231628418, vec3(saturate_0(_S8 * 0.60000002384185791 + slipstream_0 * 0.44999998807907104))) * slipstream_0 + mix(RU_Linear(RU_Material_0._SecondaryColor).xyz, vec3(1.0, 0.95999997854232788, 1.0), vec3(0.75999999046325684)) * (2.0 + RU_Material_0._Glow * 0.60000002384185791) * needle_0) * (RU_Material_0._Intensity * i_1.color_0.xyz) * saturate_0(darkBorder_0 + slipstream_0 + needle_0) * fade_1, saturate_0(darkBorder_0 * 0.81999999284744263 * (1.0 - saturate_0(needle_0 + slipstream_0 * 0.34999999403953552))) * fade_1);
}


#line 104
vec4 RU_tex2D_PolarVfxTex_0(vec2 uv_4)
{

#line 104
    return (RU_SampleLinear(texture(_PolarVfxTex, (vec2(uv_4.x, 1.0 - uv_4.y))), RU_Material_0._RimUnitySrgb_PolarVfxTex));
}


#line 133
vec4 chargeHalo_0(v2f_0 i_2)
{

#line 133
    float t_0 = saturate_0(RU_Material_0._Progress);

#line 133
    vec2 p_0 = i_2.uv_3 * 2.0 - 1.0;

#line 133
    float r_0 = length(p_0);

#line 133
    float _S9 = p_0.y;

#line 133
    float _S10 = p_0.x;

#line 133
    float rot_0 = - RU_Material_0._EffectTime * 1.64999997615814209 + RU_Material_0._Seed;

#line 133
    float s_0 = sin(rot_0);

#line 133
    float c_0 = cos(rot_0);

#line 133
    vec4 suction_0 = RU_tex2D_NoiseAtlasTex_0(vec2(((atan((_S9),(_S10))) + 3.14159274101257324) / 6.28318548202514648 * 4.0, r_0 * 1.79999995231628418 + RU_Material_0._EffectTime * 2.40000009536743164));

#line 133
    float _S11 = suction_0.y;

#line 133
    float wisps_0 = RU_CompatSmoothstep(0.55000001192092896, 0.92000001668930054, suction_0.x * 0.60000002384185791 + _S11 * 0.60000002384185791) * RU_CompatSmoothstep(0.14000000059604645, 0.37999999523162842, r_0) * (1.0 - RU_CompatSmoothstep(0.72000002861022949, 0.95999997854232788, r_0));

#line 133
    float rune_0 = pow(max(RU_tex2D_PolarVfxTex_0(vec2(_S10 * c_0 - _S9 * s_0, _S10 * s_0 + _S9 * c_0) * 0.5 + 0.5).w, 0.00009999999747379), 1.35000002384185791) * RU_CompatSmoothstep(0.11999999731779099, 0.85000002384185791, t_0);

#line 133
    float _S12 = - r_0 * r_0;

#line 133
    float centerOrb_0 = (exp2((_S12 * (68.0 - t_0 * 18.0)))) * (0.44999998807907104 + 0.75 * t_0);

#line 133
    float darkWell_0 = (exp2((_S12 * 12.0))) * (1.0 - centerOrb_0 * 0.85000002384185791) * 0.64999997615814209;

#line 133
    float fade_2 = RU_CompatSmoothstep(0.0, 0.11999999731779099, t_0) * (1.0 - RU_CompatSmoothstep(0.87999999523162842, 1.0, r_0)) * RU_Linear(RU_Material_0._Color).w * i_2.color_0.w;

#line 133
    return vec4((vec3(0.01200000010430813, 0.00300000002607703, 0.04199999943375587) * darkWell_0 + mix(RU_Linear(RU_Material_0._Color).xyz * 0.94999998807907104, RU_Linear(RU_Material_0._SecondaryColor).xyz * 1.25, vec3(saturate_0(t_0 * 0.55000001192092896 + _S11 * 0.44999998807907104))) * (wisps_0 * 0.72000002861022949 + rune_0 * 0.94999998807907104) + mix(RU_Linear(RU_Material_0._SecondaryColor).xyz, vec3(1.0, 0.94999998807907104, 1.0), vec3(0.72000002861022949)) * (1.64999997615814209 + RU_Material_0._Glow * 0.44999998807907104) * (pow(max(RU_tex2D_PolarVfxTex_0(i_2.uv_3).y, 0.00009999999747379), 1.54999995231628418) * RU_CompatSmoothstep(0.34999999403953552, 1.0, t_0) * 0.85000002384185791 + centerOrb_0 * 1.14999997615814209)) * (RU_Material_0._Intensity * i_2.color_0.xyz) * fade_2, saturate_0(darkWell_0 * 0.75 + rune_0 * 0.34999999403953552 + wisps_0 * 0.25) * fade_2);
}


#line 133
layout(location = 0)
out vec4 entryPointParam_frag_0;


#line 133
layout(location = 1) in vec2 i_uv_0; // @vertex TexCoord0 optional


#line 133
layout(location = 2) in vec4 i_color_0; // @vertex Color optional


#line 133
void RU_SourceMain()
{

#line 133
    if((RU_Material_0._Mode) < 0.5)
    {

#line 133
        v2f_0 _S13 = v2f_0(gl_FragCoord, i_uv_0, i_color_0);

#line 133
        entryPointParam_frag_0 = trail_0(_S13);

#line 133
        return;
    }

#line 133
    if((RU_Material_0._Mode) < 1.5)
    {

#line 133
        v2f_0 _S14 = v2f_0(gl_FragCoord, i_uv_0, i_color_0);

#line 133
        entryPointParam_frag_0 = coreBeam_0(_S14);

#line 133
        return;
    }

#line 133
    v2f_0 _S15 = v2f_0(gl_FragCoord, i_uv_0, i_color_0);

#line 133
    entryPointParam_frag_0 = chargeHalo_0(_S15);

#line 133
    return;
}


// @rimunity-host-matrices 1

void main() { RU_SourceMain(); entryPointParam_frag_0.rgb = RU_Encode(entryPointParam_frag_0.rgb); }

// @rimunity-linear-program 1
