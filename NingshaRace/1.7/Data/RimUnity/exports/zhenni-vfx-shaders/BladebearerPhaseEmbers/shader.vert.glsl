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
layout(binding = 3, set = 2)
uniform sampler2D _MainTex; // @default = white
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


#line 130 0
layout(binding = 5, set = 2)
uniform sampler2D _NoiseAtlasTex; // @default = gray


#line 132



#line 108
layout(binding = 1, set = 2)
uniform sampler2D _DisplacementTex; // @default = gray


#line 110



#line 56
struct RU_MaterialData_0
{
    float _Additive;
    float _BendPower;
    float _BladebearerPreviewEnabled;
    float _BladebearerPreviewTime;
    float _Breakup;
    vec4 _BreakupScale;
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    float _DetailStrength;
    vec4 _Displacement;
    float _FlowAngle;
    vec4 _MainTex_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _NoiseScale;
    float _Phase;
    float _PhaseAge; // @default = 0
    float _PhaseAssemble; // @default = 0
    float _PhaseDissolve;
    float _PhaseDuration; // @default = 0.2
    float _PhaseInitial; // @default = 0
    float _PhaseLifetime; // @default = 0.9
    vec4 _Root;
    float _RootLock;
    float _Speed;
    vec4 _Time;
    vec4 _Tip;
};


#line 82
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{    float _BendPower;
    float _BladebearerPreviewEnabled;
    float _BladebearerPreviewTime;
    float _Breakup;
    vec4 _BreakupScale;
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    float _DetailStrength;
    vec4 _Displacement;
    float _FlowAngle;
    vec4 _NoiseScale;
    float _Phase;
    float _PhaseAge; // @default = 0
    float _PhaseAssemble; // @default = 0
    float _PhaseDuration; // @default = 0.2
    float _PhaseInitial; // @default = 0
    float _PhaseLifetime; // @default = 0.9
    vec4 _Root;
    float _RootLock;
    float _Speed;
    vec4 _Time;
    vec4 _Tip;
    float _RimUnitySrgb_DisplacementTex; // @default = 1
    float _RimUnitySrgb_MainTex; // @default = 1
    float _RimUnitySrgb_NoiseAtlasTex; // @default = 1
}RU_Material_0;

#line 15
struct RU_CameraData_0
{
    mat4 ViewProj_0;
};


#line 16
layout(binding = 0, std140) uniform block_RU_CameraData_0
{
    mat4 ViewProj_0;
}RU_Camera_0;

#line 17
struct RU_ObjectData_0
{
    mat4 model_0;
};


#line 18
layout(push_constant, std430) uniform block_RU_ObjectData_0
{
    mat4 model_0;
}RU_Object_0;

#line 14946 1
float saturate_0(float x_0)
{

#line 14954
    return clamp(x_0, 0.0, 1.0);
}


#line 137 0
vec4 RU_tex2Dlod_NoiseAtlasTex_0(vec4 uv_0)
{

#line 137
    return (RU_SampleLinear(textureLod(_NoiseAtlasTex, (vec2(uv_0.x, 1.0 - uv_0.y)), (uv_0.w)), RU_Material_0._RimUnitySrgb_NoiseAtlasTex));
}


#line 115
vec4 RU_tex2Dlod_DisplacementTex_0(vec4 uv_1)
{

#line 115
    return (RU_SampleLinear(textureLod(_DisplacementTex, (vec2(uv_1.x, 1.0 - uv_1.y)), (uv_1.w)), RU_Material_0._RimUnitySrgb_DisplacementTex));
}


#line 155
float phaseField_0(vec2 uv_2)
{

#line 155
    vec4 atlas_0 = RU_tex2Dlod_NoiseAtlasTex_0(vec4(uv_2 * vec2(2.59999990463256836, 3.40000009536743164) + vec2(0.17299999296665192, 0.41899999976158142), 0.0, 0.0));

#line 155
    return clamp(atlas_0.w * 0.46000000834465027 + atlas_0.z * 0.23999999463558197 + (1.0 - atlas_0.y) * 0.14000000059604645 + RU_tex2Dlod_DisplacementTex_0(vec4(uv_2 * vec2(4.19999980926513672, 5.09999990463256836) + vec2(0.31000000238418579, 0.73000001907348633), 0.0, 0.0)).xy.x * 0.07999999821186066 + saturate_0(uv_2.y) * 0.07999999821186066, 0.01999999955296516, 0.98000001907348633);
}


#line 23
vec4 UnityObjectToClipPos_0(vec4 p_0)
{

#line 23
    return ((((((p_0) * (transpose(RU_Object_0.model_0))))) * (transpose(RU_Camera_0.ViewProj_0))));
}


#line 23
layout(location = 1)
out vec2 entryPointParam_emberVert_source_0;


#line 23
layout(location = 5)
out vec2 entryPointParam_emberVert_uv_0;


#line 23
layout(location = 6)
out vec2 entryPointParam_emberVert_life_0;


#line 23
layout(location = 0) in vec4 v_vertex_0; // @vertex Position required


#line 23
layout(location = 1) in vec2 v_uv_0; // @vertex TexCoord0 optional


#line 23
layout(location = 5) in vec2 v_corner_0; // @vertex TexCoord1 optional


#line 159
struct emberOutput_0
{
    vec4 vertex_0;
    vec2 source_0;
    vec2 uv_3;
    vec2 life_0;
};


#line 159
void main()
{

#line 159
    emberOutput_0 o_0;

#line 159
    float field_0 = phaseField_0(v_uv_0);

#line 159
    vec2 seed_0 = RU_tex2Dlod_DisplacementTex_0(vec4(v_uv_0 * 11.89999961853027344 + 0.73000001907348633, 0.0, 0.0)).xy;

#line 159
    float age_0;

#line 159
    if((RU_Material_0._PhaseAssemble) > 0.5)
    {

#line 159
        age_0 = (1.0 - field_0) * RU_Material_0._PhaseDuration - RU_Material_0._PhaseAge;

#line 159
    }
    else
    {

#line 159
        age_0 = RU_Material_0._PhaseAge - saturate_0((field_0 - RU_Material_0._PhaseInitial) / max(1.0 - RU_Material_0._PhaseInitial, 0.00100000004749745)) * RU_Material_0._PhaseDuration;

#line 159
    }

#line 159
    float lifetime_0;

#line 159
    if((RU_Material_0._PhaseAssemble) > 0.5)
    {

#line 159
        lifetime_0 = RU_Material_0._PhaseDuration;

#line 159
    }
    else
    {

#line 159
        lifetime_0 = RU_Material_0._PhaseLifetime * mix(0.64999997615814209, 1.04999995231628418, seed_0.x);

#line 159
    }

#line 159
    float _S1 = max(age_0, 0.0);

#line 159
    vec2 noise_0 = RU_tex2Dlod_DisplacementTex_0(vec4(v_uv_0 * 3.09999990463256836 + vec2(_S1 * 0.36000001430511475, - _S1 * 0.51999998092651367), 0.0, 0.0)).xy;

#line 159
    vec2 initialNoise_0 = RU_tex2Dlod_DisplacementTex_0(vec4(v_uv_0 * 3.09999990463256836, 0.0, 0.0)).xy;

#line 159
    vec2 radial_0 = v_uv_0 - 0.5;

#line 159
    vec2 _S2 = vec2(- radial_0.y, radial_0.x);

#line 159
    float shrink_0;

#line 159
    if((RU_Material_0._PhaseAssemble) > 0.5)
    {

#line 159
        shrink_0 = 0.94999998807907104;

#line 159
    }
    else
    {

#line 159
        shrink_0 = 0.41999998688697815;

#line 159
    }

#line 159
    vec2 swirl_0 = _S2 * (_S1 * shrink_0);

#line 159
    float _S3 = seed_0.x;

#line 159
    float _S4 = seed_0.y;

#line 159
    vec2 direction_0 = normalize(vec2(_S3 - 0.5, 0.23999999463558197 + _S4));

#line 159
    vec2 drift_0 = direction_0 * _S1 * 0.43999999761581421 + (noise_0 - initialNoise_0) * 0.41999998688697815 + swirl_0;

#line 159
    vec2 drift_1;

#line 159
    if((RU_Material_0._PhaseAssemble) > 0.5)
    {

#line 159
        drift_1 = drift_0 + radial_0 * _S1 * 1.45000004768371582;

#line 159
    }
    else
    {

#line 159
        drift_1 = drift_0;

#line 159
    }

#line 159
    vec2 velDir_0 = normalize(direction_0 + swirl_0 * 1.20000004768371582 + vec2(0.00009999999747379, 0.00009999999747379));

#line 159
    vec2 side_0 = vec2(- velDir_0.y, velDir_0.x);

#line 159
    float size_0 = mix(0.00419999985024333, 0.01150000002235174, _S3 * _S3);

#line 159
    if((RU_Material_0._PhaseAssemble) > 0.5)
    {

#line 159
        shrink_0 = mix(0.64999997615814209, 1.14999997615814209, saturate_0(age_0 / max(lifetime_0, 0.00100000004749745)));

#line 159
    }
    else
    {

#line 159
        shrink_0 = mix(1.14999997615814209, 0.25, saturate_0(age_0 / max(lifetime_0, 0.00100000004749745)));

#line 159
    }

#line 159
    vec2 corner_0 = (v_corner_0 - 0.5) * 2.0;

#line 159
    vec2 fragmentPosition_0 = v_vertex_0.xz + drift_1 + (side_0 * corner_0.x + velDir_0 * corner_0.y * mix(2.59999990463256836, 5.40000009536743164, _S4)) * size_0 * shrink_0;

#line 159
    o_0.vertex_0 = UnityObjectToClipPos_0(vec4(fragmentPosition_0.x, v_vertex_0.y, fragmentPosition_0.y, 1.0));

#line 159
    o_0.source_0 = v_uv_0;

#line 159
    o_0.uv_3 = v_corner_0;

#line 159
    float _S5 = RU_CompatSmoothstep(0.0, 0.04500000178813934, age_0);

#line 159
    float _S6 = _S5 * (1.0 - RU_CompatSmoothstep(lifetime_0 * 0.37999999523162842, lifetime_0, age_0));

#line 159
    float fade_0;

#line 159
    if((RU_Material_0._PhaseAssemble) > 0.5)
    {

#line 159
        fade_0 = RU_CompatSmoothstep(0.0, 0.03500000014901161, RU_Material_0._PhaseAge) * _S5;

#line 159
    }
    else
    {

#line 159
        fade_0 = _S6;

#line 159
    }

#line 159
    if((RU_Material_0._PhaseAssemble) < 0.5)
    {

#line 159
        fade_0 = fade_0 * step(RU_Material_0._PhaseInitial, field_0);

#line 159
    }
    else
    {

#line 159
    }

#line 159
    o_0.life_0 = vec2(fade_0, _S4);

#line 159
    emberOutput_0 _S7 = o_0;

#line 159
    gl_Position = o_0.vertex_0;

#line 159
    entryPointParam_emberVert_source_0 = _S7.source_0;

#line 159
    entryPointParam_emberVert_uv_0 = _S7.uv_3;

#line 159
    entryPointParam_emberVert_life_0 = _S7.life_0;

#line 159
    return;
}


// @rimunity-host-matrices 1

// @rimunity-linear-program 1
