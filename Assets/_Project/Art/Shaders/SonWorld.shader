// Vật liệu chung cho địa hình, nền cuộn và quầng sáng của chương chơi: unlit, màu đỉnh, trộn alpha hoặc cộng.
// Thứ tự vẽ do sortingOrder quyết định (không ghi depth).
Shader "SON/World"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend [_Src] [_Dst]
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Src;
                float _Dst;
            CBUFFER_END
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; o.c = i.c * _BaseColor; return o; }
            half4 frag(V i) : SV_Target { half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); return t * i.c; }
            ENDHLSL
        }
    }
}
