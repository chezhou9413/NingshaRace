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
layout(binding = 5, set = 2)
uniform sampler2D _SlashPatternTex; // @default = gray
layout(binding = 3, set = 2)
uniform sampler2D _PolarVfxTex; // @default = gray
layout(binding = 1, set = 2)
uniform sampler2D _NoiseAtlasTex; // @default = gray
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


#line 15 0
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
vec4 UnityObjectToClipPos_0(vec4 p_0)
{

#line 23
    return ((((((p_0) * (transpose(RU_Object_0.model_0))))) * (transpose(RU_Camera_0.ViewProj_0))));
}


#line 118
layout(location = 1)
out vec2 entryPointParam_vert_uv_0;


#line 3338 1
layout(location = 5)
out vec3 entryPointParam_vert_localNormal_0;


#line 3338
layout(location = 6)
out vec3 entryPointParam_vert_localPos_0;


#line 3338
layout(location = 2)
out vec4 entryPointParam_vert_color_0;


#line 3338
layout(location = 0) in vec4 v_vertex_0; // @vertex Position required


#line 3338
layout(location = 3) in vec3 v_normal_0; // @vertex Normal optional


#line 3338
layout(location = 1) in vec2 v_uv_0; // @vertex TexCoord0 optional


#line 3338
layout(location = 2) in vec4 v_color_0; // @vertex Color optional


#line 118 0
struct v2f_0
{
    vec4 vertex_0;
    vec2 uv_0;
    vec3 localNormal_0;
    vec3 localPos_0;
    vec4 color_0;
};


#line 118
void main()
{

#line 118
    v2f_0 o_0;

#line 118
    o_0.vertex_0 = UnityObjectToClipPos_0(v_vertex_0);

#line 118
    o_0.uv_0 = v_uv_0;

#line 118
    o_0.localNormal_0 = v_normal_0;

#line 118
    o_0.localPos_0 = v_vertex_0.xyz;

#line 118
    o_0.color_0 = v_color_0;

#line 118
    v2f_0 _S1 = o_0;

#line 118
    gl_Position = o_0.vertex_0;

#line 118
    entryPointParam_vert_uv_0 = _S1.uv_0;

#line 118
    entryPointParam_vert_localNormal_0 = _S1.localNormal_0;

#line 118
    entryPointParam_vert_localPos_0 = _S1.localPos_0;

#line 118
    entryPointParam_vert_color_0 = _S1.color_0;

#line 118
    return;
}


// @rimunity-host-matrices 1

// @rimunity-linear-program 1
