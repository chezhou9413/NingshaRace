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
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color

    float _UiMaskCount; // @default = 0.0
    float _UiRectMaskCount; // @default = 0.0
    float _RimUnitySrgb_MainTex; // @default = 1
    float _RimUnitySrgb_UiMaskAtlas; // @default = 1
}RU_Material_0;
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


#line 49 0
layout(binding = 1, set = 2)
uniform sampler2D _MainTex; // @default = white


#line 51



#line 14961 1
vec3 saturate_0(vec3 x_0)
{

#line 14969
    return clamp(x_0, vec3(0.0), vec3(1.0));
}


#line 14946
float saturate_1(float x_1)
{

#line 14954
    return clamp(x_1, 0.0, 1.0);
}


#line 53 0
vec4 RU_tex2D_MainTex_0(vec2 uv_0)
{

#line 53
    return (RU_SampleLinear(texture(_MainTex, (vec2(uv_0.x, 1.0 - uv_0.y))), RU_Material_0._RimUnitySrgb_MainTex));
}


#line 1098 2
layout(location = 0)
out vec4 entryPointParam_frag_0;


#line 1098
layout(location = 1) in vec2 i_texcoord_0; // @vertex TexCoord0 optional


#line 1098
layout(location = 2) in vec4 i_color_0; // @vertex Color optional


#line 61 0
void ruUiOriginalMain()
{

#line 61
    vec4 texCol_0 = RU_tex2D_MainTex_0(i_texcoord_0);

#line 61
    vec3 albedo_0 = texCol_0.xyz;

#line 61
    const vec3 _S1 = vec3(0.29899999499320984, 0.58700001239776611, 0.11400000005960464);

#line 61
    float texLum_0 = dot(albedo_0, _S1);

#line 61
    vec2 gridPos_0 = i_texcoord_0 * vec2(5.0, 2.0);

#line 61
    vec2 cellOrigin_0 = floor(gridPos_0);

#line 61
    vec2 localUv_0 = fract(gridPos_0);

#line 61
    vec2 p_0 = localUv_0 - vec2(0.5, 0.5);

#line 61
    float _S2 = p_0.x;

#line 61
    float _S3 = abs(_S2);

#line 61
    float _S4 = p_0.y;

#line 61
    float _S5 = abs(_S4);

#line 61
    float l1_0 = (_S3 + _S5) / 0.46000000834465027;

#line 61
    float edgeDist_0 = saturate_1(1.0 - l1_0);

#line 61
    vec2 rawBevelDir_0 = vec2(_S2 / (_S3 + 0.02800000086426735), _S4 / (_S5 + 0.02800000086426735));

#line 61
    const vec2 keyDir_0 = vec2(-0.56000000238418579, 0.82849997282028198);

#line 61
    float numeralMask_0 = saturate_1(RU_CompatSmoothstep(0.54000002145767212, 0.81999999284744263, max(texLum_0, max(albedo_0.x, max(albedo_0.y, albedo_0.z)) * 0.92000001668930054)) * (1.0 - RU_CompatSmoothstep(0.69999998807907104, 0.92000001668930054, l1_0)));

#line 61
    float bodyMask_0 = 1.0 - numeralMask_0;

#line 61
    vec3 vCol_0 = i_color_0.xyz;

#line 61
    float vLum_0 = dot(vCol_0, _S1);

#line 61
    float lightStrength_0 = saturate_1(mix(vLum_0, max(vCol_0.x, max(vCol_0.y, vCol_0.z)), 0.34999999403953552));

#line 61
    float lightRoot_0 = sqrt(lightStrength_0 + 0.00000999999974738);

#line 61
    float activeFace_0 = saturate_1(lightStrength_0 * 10.0);

#line 61
    float shadowFactor_0 = (1.0 - lightStrength_0) * activeFace_0;

#line 61
    vec3 rawChroma_0 = clamp(vCol_0 / max(vLum_0, 0.00100000004749745), vec3(0.74000000953674316, 0.74000000953674316, 0.74000000953674316), vec3(1.29999995231628418, 1.29999995231628418, 1.29999995231628418));

#line 61
    const vec3 _S6 = vec3(1.0, 1.0, 1.0);

#line 61
    vec3 _S7 = vec3(numeralMask_0);

#line 61
    const vec3 colOchreGold_0 = vec3(0.86000001430511475, 0.67000001668930054, 0.37999999523162842);

#line 61
    const vec3 colBoneWhite_0 = vec3(0.94999998807907104, 0.9100000262260437, 0.82999998331069946);

#line 61
    const vec3 colTurquoise_0 = vec3(0.36000001430511475, 0.72000002861022949, 0.72000002861022949);

#line 61
    float along_0 = dot(p_0, vec2(0.91350001096725464, 0.40669998526573181));

#line 61
    float across_0 = dot(p_0, vec2(-0.40669998526573181, 0.91350001096725464));

#line 61
    float brushedWave_0 = sin(across_0 * 74.0 + along_0 * 4.19999980926513672) * 0.47999998927116394 + sin(across_0 * 128.0 - along_0 * 6.80000019073486328 + 1.37000000476837158) * 0.23999999463558197 + sin(across_0 * 36.0 + along_0 * 2.09999990463256836 + 2.41000008583068848) * 0.2800000011920929;

#line 61
    float sheenCenter_0 = mix(-0.18000000715255737, 0.15999999642372131, lightStrength_0);

#line 61
    float sheenD1_0 = (along_0 - sheenCenter_0) * 4.19999980926513672;

#line 61
    float sheenD2_0 = (along_0 + sheenCenter_0 * 0.64999997615814209 + 0.11999999731779099) * 6.5;

#line 61
    float _S8 = RU_CompatSmoothstep(0.01999999955296516, 0.14000000059604645, edgeDist_0);

#line 61
    float brushWeight_0 = bodyMask_0 * _S8 * activeFace_0;

#line 61
    const vec2 sampleOffset_0 = keyDir_0 * 0.0044999998062849;

#line 61
    const vec2 _S9 = vec2(0.00999999977648258, 0.00999999977648258);

#line 61
    const vec2 _S10 = vec2(0.99000000953674316, 0.99000000953674316);

#line 61
    const vec2 _S11 = vec2(0.20000000298023224, 0.5);

#line 61
    float reliefSlope_0 = dot(RU_tex2D_MainTex_0((cellOrigin_0 + clamp(localUv_0 - sampleOffset_0, _S9, _S10)) * _S11).xyz, _S1) - dot(RU_tex2D_MainTex_0((cellOrigin_0 + clamp(localUv_0 + sampleOffset_0, _S9, _S10)) * _S11).xyz, _S1);

#line 61
    float bevelDot_0 = dot(rawBevelDir_0 * (inversesqrt((dot(rawBevelDir_0, rawBevelDir_0) + 0.00000999999974738))), keyDir_0);

#line 61
    float bevelWarmRaw_0 = saturate_1(bevelDot_0);

#line 61
    float bevelCoolRaw_0 = saturate_1(- bevelDot_0);

#line 61
    float bevelBand_0 = (1.0 - RU_CompatSmoothstep(0.02500000037252903, 0.11500000208616257, edgeDist_0)) * RU_CompatSmoothstep(0.0, 0.01400000043213367, edgeDist_0);

#line 61
    float crestDelta_0 = (edgeDist_0 - 0.03200000151991844) / 0.01799999922513962;

#line 61
    float bevelCrest_0 = exp(- (crestDelta_0 * crestDelta_0));

#line 61
    float creaseDelta_0 = (edgeDist_0 - 0.10499999672174454) / 0.02199999988079071;

#line 61
    float warmRoot_0 = sqrt(bevelWarmRaw_0 + 0.00000999999974738);

#line 61
    vec3 litColor_0 = ((mix(albedo_0, vec3(texLum_0, texLum_0, texLum_0) * vec3(1.02999997138977051, 0.99000000953674316, 0.93999999761581421), vec3(0.07999999821186066 * bodyMask_0)) * mix(mix(_S6, rawChroma_0, vec3(0.44999998807907104)), mix(_S6, rawChroma_0, vec3(0.10000000149011612)), _S7) * mix(mix(0.23999999463558197, 1.05999994277954102, mix(lightStrength_0, lightRoot_0, 0.34000000357627869)) * activeFace_0, mix(0.46000000834465027, 1.03999996185302734, mix(lightStrength_0, lightRoot_0, 0.44999998807907104)) * activeFace_0, numeralMask_0) + mix(vec3(0.18000000715255737, 0.33000001311302185, 0.36000001430511475), vec3(0.25999999046325684, 0.23000000417232513, 0.34000000357627869), vec3(RU_CompatSmoothstep(0.0, 1.0, 0.5 - _S4))) * (0.14000000059604645 * shadowFactor_0 * bodyMask_0 * (0.55000001192092896 + 0.44999998807907104 * texLum_0))) * (1.0 + brushedWave_0 * 0.03799999877810478 * brushWeight_0 * (0.44999998807907104 + 0.55000001192092896 * lightStrength_0)) + mix(vec3(0.46000000834465027, 0.68000000715255737, 0.68999999761581421), colOchreGold_0, vec3(RU_CompatSmoothstep(0.2199999988079071, 0.85000002384185791, lightStrength_0))) * ((exp(- (sheenD1_0 * sheenD1_0)) + exp(- (sheenD2_0 * sheenD2_0)) * 0.34999999403953552) * (0.72000002861022949 + 0.2800000011920929 * brushedWave_0) * (0.03999999910593033 + 0.10999999940395355 * lightStrength_0) * brushWeight_0) + mix(colOchreGold_0, colBoneWhite_0, _S7) * (RU_CompatSmoothstep(0.03999999910593033, 0.23999999463558197, reliefSlope_0) * _S8 * (mix(0.14000000059604645, 0.2199999988079071, numeralMask_0) * (0.34999999403953552 + 0.64999997615814209 * lightStrength_0) * activeFace_0)) + colTurquoise_0 * (RU_CompatSmoothstep(0.07999999821186066, 0.2800000011920929, - reliefSlope_0) * _S8 * bodyMask_0 * (0.03999999910593033 + 0.05000000074505806 * shadowFactor_0) * activeFace_0)) * mix(_S6, mix(mix(vec3(0.86000001430511475, 1.03999996185302734, 1.12000000476837158), vec3(0.98000001907348633, 0.93000000715255737, 1.13999998569488525), vec3(0.30000001192092896)), vec3(1.12000000476837158, 1.03999996185302734, 0.87999999523162842), vec3(saturate_1(bevelDot_0 * 0.5 + 0.5))), vec3((1.0 - RU_CompatSmoothstep(0.02999999932944775, 0.2800000011920929, edgeDist_0)) * bodyMask_0 * activeFace_0 * 0.44999998807907104)) * (1.0 - exp(- (creaseDelta_0 * creaseDelta_0)) * 0.09000000357627869 * bodyMask_0) + (colOchreGold_0 * (bevelWarmRaw_0 * warmRoot_0 * bevelBand_0 * 0.23999999463558197) + colBoneWhite_0 * (bevelWarmRaw_0 * bevelWarmRaw_0 * warmRoot_0 * bevelCrest_0 * 0.2199999988079071)) * ((0.30000001192092896 + 0.69999998807907104 * lightStrength_0) * activeFace_0) + (mix(colTurquoise_0, vec3(0.46000000834465027, 0.37000000476837158, 0.57999998331069946), vec3(saturate_1(0.23999999463558197 + 0.2199999988079071 * shadowFactor_0 - 0.18000000715255737 * _S2))) * ((bevelCoolRaw_0 * sqrt(bevelCoolRaw_0 + 0.00000999999974738) * 0.85000002384185791 + (1.0 - abs(bevelDot_0)) * 0.25) * bevelBand_0 * 0.20000000298023224) + vec3(0.2800000011920929, 0.56000000238418579, 0.63999998569488525) * (bevelCoolRaw_0 * bevelCoolRaw_0 * bevelCrest_0 * 0.11999999731779099)) * ((0.47999998927116394 + 0.51999998092651367 * shadowFactor_0) * activeFace_0);

#line 61
    entryPointParam_frag_0 = vec4(saturate_0(litColor_0 / (_S6 + max(litColor_0 - vec3(0.92000001668930054, 0.92000001668930054, 0.92000001668930054), vec3(0.0, 0.0, 0.0)) * 0.44999998807907104)), texCol_0.w * i_color_0.w);

#line 61
    return;
}


// @rimunity-host-matrices 1

layout(std430, set = 2, binding = 2) readonly buffer _UiMasks { vec4 rows[]; } masks;
layout(set = 2, binding = 3) uniform sampler2D _UiMaskAtlas;
layout(std430, set = 2, binding = 4) readonly buffer _UiMaskRegions { vec4 rows[]; } regions;
//图集内按原图的环绕和过滤规则取样，避免相邻区域串色。
ivec2 maskTexel(ivec2 p, ivec2 size, int wrap)
{
    if (wrap == 0) return (p % size + size) % size;
    if (wrap == 2) { p = (p % (size * 2) + size * 2) % (size * 2); return min(p, size * 2 - 1 - p); }
    if (wrap == 3) p = max(p, -p - 1);
    return clamp(p, ivec2(0), size - 1);
}
float maskAlpha(int i, vec2 uv)
{
    ivec4 r = ivec4(regions.rows[i * 2]);
    vec4 options = regions.rows[i * 2 + 1];
    int wrap = int(options.y);
    vec2 p = uv * vec2(r.zw) - 0.5;
    if (options.x < 0.5) return texelFetch(_UiMaskAtlas, r.xy + maskTexel(ivec2(floor(p + 0.5)), r.zw, wrap), 0).a;
    ivec2 b = ivec2(floor(p)); vec2 f = fract(p);
    float a = texelFetch(_UiMaskAtlas, r.xy + maskTexel(b, r.zw, wrap), 0).a;
    float c = texelFetch(_UiMaskAtlas, r.xy + maskTexel(b + ivec2(1, 0), r.zw, wrap), 0).a;
    float d = texelFetch(_UiMaskAtlas, r.xy + maskTexel(b + ivec2(0, 1), r.zw, wrap), 0).a;
    float e = texelFetch(_UiMaskAtlas, r.xy + maskTexel(b + ivec2(1, 1), r.zw, wrap), 0).a;
    return mix(mix(a, c, f.x), mix(d, e, f.x), f.y);
}
//GUI 没有 Stencil 附件，按每层 Mask 的字形透明覆盖率裁切。
float slicedCoordinate(float p, float first, float last, float uvFirst, float uvLast)
{
    if (p < first) return p / max(first, 0.000001) * uvFirst;
    if (p > 1.0 - last) return 1.0 - (1.0 - p) / max(last, 0.000001) * uvLast;
    return uvFirst + (p - first) / max(1.0 - first - last, 0.000001) * (1.0 - uvFirst - uvLast);
}
void applyUiMasks()
{
    for (int i = 0; i < int(RU_Material_0._UiMaskCount); ++i)
    {
        vec3 p = vec3(gl_FragCoord.xy, 1.0);
        vec2 q = vec2(dot(masks.rows[i * 7].xyz, p), dot(masks.rows[i * 7 + 1].xyz, p)) / dot(masks.rows[i * 7 + 2].xyz, p);
        if (q.x < 0.0 || q.y < 0.0 || q.x > 1.0 || q.y > 1.0) discard;
        vec4 d = masks.rows[i * 7 + 4], b = masks.rows[i * 7 + 5];
        vec4 options = masks.rows[i * 7 + 6];
        if (options.x > 0.5)
        {
            if (options.y < 0.5 && q.x > d.x && q.x < 1.0 - d.z && q.y > d.y && q.y < 1.0 - d.w) discard;
            q.x = slicedCoordinate(q.x, d.x, d.z, b.x, b.z);
            q.y = slicedCoordinate(q.y, d.y, d.w, b.y, b.w);
        }
        vec4 r = masks.rows[i * 7 + 3];
        vec2 t = q * r.zw + r.xy; t.y = 1.0 - t.y;
        float a = maskAlpha(i, t);
        if (a < 0.001) discard;
    }
}
//矩形裁切和羽化使用与 Mask 相同的屏幕到局部投影约定。
layout(std430, set = 2, binding = 5) readonly buffer _UiRectMasks { vec4 rows[]; } rectangles;
float rectCoverage()
{
    float coverage = 1.0;
    for (int i = 0; i < int(RU_Material_0._UiRectMaskCount); ++i)
    {
        vec3 p = vec3(gl_FragCoord.xy, 1.0);
        vec2 q = vec2(dot(rectangles.rows[i * 4].xyz, p), dot(rectangles.rows[i * 4 + 1].xyz, p)) / dot(rectangles.rows[i * 4 + 2].xyz, p);
        if (q.x < 0.0 || q.y < 0.0 || q.x > 1.0 || q.y > 1.0) discard;
        vec2 edge = min(q, 1.0 - q);
        vec2 softness = rectangles.rows[i * 4 + 3].xy;
        vec2 alpha = clamp(edge / max(softness, vec2(0.000001)), 0.0, 1.0);
        coverage *= alpha.x * alpha.y;
    }
    return coverage;
}

void RU_SourceMain() { applyUiMasks(); ruUiOriginalMain(); entryPointParam_frag_0.a *= rectCoverage(); }

void main() { RU_SourceMain(); entryPointParam_frag_0.rgb = RU_Encode(entryPointParam_frag_0.rgb); }

// @rimunity-linear-program 1
