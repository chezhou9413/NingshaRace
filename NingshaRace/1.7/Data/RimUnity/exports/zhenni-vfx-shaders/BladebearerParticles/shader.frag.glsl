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
    float _BloomCapture; // @default = 0
    float _BloomIntensity; // @default = 0.9
    float _BloomThreshold; // @default = 0.5
    vec4 _Color; // @default = vec4(0.7, 0.4, 1, 1) @color
};


#line 63
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    float _Additive; // @default = 0
    float _BloomCapture; // @default = 0
    float _BloomIntensity; // @default = 0.9
    float _BloomThreshold; // @default = 0.5
    vec4 _Color; // @default = vec4(0.7, 0.4, 1, 1) @color
}RU_Material_0;

#line 14946 1
float saturate_0(float x_0)
{

#line 14954
    return clamp(x_0, 0.0, 1.0);
}


#line 74 0
struct v2f_0
{
    vec4 vertex_0;
    vec2 uv_0;
    vec4 color_0;
};


#line 74
vec4 spark_0(v2f_0 i_0)
{

#line 74
    float _S1 = i_0.uv_0.x;

#line 74
    bool shard_0 = _S1 > 1.5;

#line 74
    float u_0;

#line 74
    if(shard_0)
    {

#line 74
        u_0 = _S1 - 2.0;

#line 74
    }
    else
    {

#line 74
        u_0 = _S1;

#line 74
    }

#line 74
    float along_0 = saturate_0(i_0.uv_0.y);

#line 74
    if(shard_0)
    {

#line 74
        float y_0 = (along_0 - 0.55000001192092896) * 2.0;

#line 74
        float _S2 = abs((u_0 - 0.5) * 2.0) * 1.35000002384185791;

#line 74
        if(y_0 > 0.0)
        {

#line 74
            u_0 = y_0 * 1.45000004768371582;

#line 74
        }
        else
        {

#line 74
            u_0 = - y_0 * 0.72000002861022949;

#line 74
        }

#line 74
        float profile_0 = _S2 + u_0;

#line 74
        float _S3 = max((fwidth((profile_0))), 0.07999999821186066);

#line 74
        float _S4 = - profile_0 * profile_0;

#line 74
        return vec4(mix(mix(vec3(0.02999999932944775, 0.00800000037997961, 0.09000000357627869), RU_Linear(RU_Material_0._Color).xyz * 1.25, vec3(RU_CompatSmoothstep(0.15000000596046448, 0.64999997615814209, 1.0 - profile_0))), vec3(1.0, 0.93999999761581421, 1.0) * (2.59999990463256836 + RU_Material_0._BloomIntensity * 0.89999997615814209), vec3(saturate_0((exp2((_S4 * 6.5))) * 1.20000004768371582))) * i_0.color_0.xyz, saturate_0(1.0 - RU_CompatSmoothstep(0.87999999523162842 - _S3, 0.87999999523162842 + _S3, profile_0) + (exp2((_S4 * 2.0))) * 0.31999999284744263) * i_0.color_0.w * RU_Linear(RU_Material_0._Color).w);
    }

#line 74
    float across_0 = (u_0 - 0.5) * 2.0 - sin(along_0 * 5.0) * (1.0 - along_0) * 0.15999999642372131;

#line 74
    float edge_0 = abs(across_0) / max(pow(max(saturate_0(sin(along_0 * 3.14159274101257324)), 0.00009999999747379), 0.62000000476837158) * mix(0.2199999988079071, 1.04999995231628418, along_0), 0.00100000004749745);

#line 74
    float _S5 = max((fwidth((edge_0))), 0.10000000149011612);

#line 74
    float ends_0 = RU_CompatSmoothstep(0.0, 0.10000000149011612, along_0) * (1.0 - RU_CompatSmoothstep(0.81999999284744263, 1.0, along_0));

#line 74
    float _S6 = along_0 - 0.68000000715255737;

#line 74
    return vec4(mix(mix(vec3(0.05999999865889549, 0.01499999966472387, 0.15999999642372131), RU_Linear(RU_Material_0._Color).xyz * 1.14999997615814209, vec3(RU_CompatSmoothstep(0.07999999821186066, 0.55000001192092896, along_0))), vec3(1.0, 0.92000001668930054, 1.0) * (2.20000004768371582 + RU_Material_0._BloomIntensity * 0.85000002384185791), vec3(saturate_0((exp2((- across_0 * across_0 * 22.0 - _S6 * _S6 * 30.0))) * 1.10000002384185791))) * i_0.color_0.xyz, saturate_0((1.0 - RU_CompatSmoothstep(1.0 - _S5, 1.0 + _S5, edge_0)) * ends_0 + (exp2((- edge_0 * edge_0 * 2.40000009536743164))) * 0.2800000011920929 * ends_0) * i_0.color_0.w * RU_Linear(RU_Material_0._Color).w);
}


#line 74
layout(location = 0)
out vec4 entryPointParam_frag_0;


#line 74
layout(location = 1) in vec2 i_uv_0; // @vertex TexCoord0 optional


#line 74
layout(location = 2) in vec4 i_color_0; // @vertex Color optional


#line 74
void RU_SourceMain()
{

#line 74
    v2f_0 _S7 = v2f_0(gl_FragCoord, i_uv_0, i_color_0);

#line 74
    vec4 c_0 = spark_0(_S7);

#line 74
    float _S8 = max(c_0.x, max(c_0.y, c_0.z));

#line 74
    if((RU_Material_0._BloomCapture) < 0.5)
    {

#line 74
        float _S9 = c_0.w;

#line 74
        entryPointParam_frag_0 = vec4(c_0.xyz * _S9, _S9 * mix(0.75, 0.15999999642372131, saturate_0(_S8 * 0.44999998807907104 + RU_Material_0._Additive * 0.5)));

#line 74
        return;
    }

#line 74
    float _S10 = max(RU_Material_0._BloomThreshold * 0.5, 0.00009999999747379);

#line 74
    float soft_0 = clamp(_S8 - RU_Material_0._BloomThreshold + _S10, 0.0, 2.0 * _S10);

#line 74
    float _S11 = c_0.w;

#line 74
    entryPointParam_frag_0 = vec4(c_0.xyz * _S11 * (max(_S8 - RU_Material_0._BloomThreshold, soft_0 * soft_0 / (4.0 * _S10)) / max(_S8, 0.00009999999747379)) * RU_Material_0._BloomIntensity, _S11 * (1.0 - RU_Material_0._Additive));

#line 74
    return;
}


// @rimunity-host-matrices 1

void main() { RU_SourceMain(); entryPointParam_frag_0.rgb = RU_Encode(entryPointParam_frag_0.rgb); }

// @rimunity-linear-program 1
