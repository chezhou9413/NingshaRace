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
layout(set = 2, binding = 3) uniform sampler2D _UiMaskAtlas;
layout(binding = 1, set = 2)
uniform sampler2D _MainTex; // @default = white
layout(std430, set = 2, binding = 5) readonly buffer _UiRectMasks { vec4 rows[]; } rectangles;
layout(std430, set = 2, binding = 4) readonly buffer _UiMaskRegions { vec4 rows[]; } regions;
layout(std430, set = 2, binding = 2) readonly buffer _UiMasks { vec4 rows[]; } masks;


#line 15 0
struct RU_FrameData_0
{
    vec4 sunDirection_0;
    mat4 worldToCamera_0;
    mat4 viewProj_0;
};


#line 16
layout(binding = 1, std140) uniform block_RU_FrameData_0
{
    vec4 sunDirection_0;
    mat4 worldToCamera_0;
    mat4 viewProj_0;
}RU_Frame_0;

#line 43
struct RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
};


#line 46
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color

    float _UiMaskCount; // @default = 0.0
    float _UiRectMaskCount; // @default = 0.0
    float _RimUnitySrgb_MainTex; // @default = 1
    float _RimUnitySrgb_UiMaskAtlas; // @default = 1
}RU_Material_0;

#line 19
vec4 UnityObjectToClipPos_0(vec4 p_0)
{

#line 19
    return (((p_0) * (transpose(RU_Frame_0.viewProj_0))));
}


#line 61
layout(location = 1)
out vec2 entryPointParam_vert_texcoord_0;


#line 61
layout(location = 2)
out vec4 entryPointParam_vert_color_0;


#line 61
layout(location = 0) in vec4 v_vertex_0; // @vertex Position required


#line 61
layout(location = 1) in vec2 v_texcoord_0; // @vertex TexCoord0 optional


#line 61
layout(location = 2) in vec4 v_color_0; // @vertex Color optional


#line 61
struct v2f_0
{
    vec4 vertex_0;
    vec2 texcoord_0;
    vec4 color_0;
};


#line 61
void main()
{

#line 61
    v2f_0 o_0;

#line 61
    o_0.vertex_0 = UnityObjectToClipPos_0(v_vertex_0);

#line 61
    o_0.texcoord_0 = v_texcoord_0;

#line 61
    o_0.color_0 = v_color_0 * RU_Linear(RU_Material_0._Color);

#line 61
    v2f_0 _S1 = o_0;

#line 61
    gl_Position = o_0.vertex_0;

#line 61
    entryPointParam_vert_texcoord_0 = _S1.texcoord_0;

#line 61
    entryPointParam_vert_color_0 = _S1.color_0;

#line 61
    return;
}


// @rimunity-host-matrices 1

// @rimunity-linear-program 1
