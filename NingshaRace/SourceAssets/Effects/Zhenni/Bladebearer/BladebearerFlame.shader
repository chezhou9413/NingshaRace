Shader "NingshaRace/Zhenni/Bladebearer/Flame"
{
    Properties
    {
        _MainTex ("火焰原图", 2D) = "white" {}
        _DisplacementTex ("循环置换图 RG", 2D) = "gray" {}
        _NoiseAtlasTex ("多通道无缝噪声图", 2D) = "gray" {}
        _Color ("颜色与透明度", Color) = (1, 1, 1, 1)
        _Additive ("光束叠加比例", Range(0, 1)) = 0
        _Displacement ("置换强度 XY", Vector) = (0.015, 0.004, 0, 0)
        _Root ("根部 UV", Vector) = (0.5, 0.1, 0, 0)
        _Tip ("尖端 UV", Vector) = (0.5, 0.9, 0, 0)
        _RootLock ("根部固定范围", Range(0, 0.5)) = 0.12
        _BendPower ("弯曲指数", Range(0.5, 3)) = 1.3
        _NoiseScale ("噪声缩放", Vector) = (0.5, 0.7, 0, 0)
        _Speed ("流动速度", Range(-5, 5)) = 0.9
        _FlowAngle ("流动方向角度", Range(-180, 180)) = 0
        _DetailStrength ("细节波动强度", Range(0, 1)) = 0.12
        _Breakup ("火苗破碎强度", Range(0, 1.5)) = 0
        _BreakupScale ("破碎缩放", Vector) = (1.8, 2.2, 0, 0)
        _Phase ("随机相位", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "BladebearerFlameCommon.cginc"
            ENDCG
        }
    }
    Fallback Off
}
