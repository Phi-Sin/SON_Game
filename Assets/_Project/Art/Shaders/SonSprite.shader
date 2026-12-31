// Sprite unlit có chớp màu (_Flash: rgb = màu chớp, a = độ mạnh) cho SON, quái, đạo cụ. Dựa trên Sprite-Unlit-Default của URP.
Shader "SON/Sprite"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Flash ("Flash", Color) = (1,1,1,0)
        _Lit ("Ăn sáng của khu", Range(0,1)) = 0
        _Haze ("Phủ sương của khu", Range(0,1)) = 0
        [Toggle] _Column ("Cột nhiều khúc: dời và ăn sáng theo từng đỉnh", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 10
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend [_Src] [_Dst], One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "SonCommon.hlsl"
            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment
            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };
            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Flash;
                float _Src;
                float _Dst;
                float _Lit;
                float _Haze;
                float _Column;
            CBUFFER_END
            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                if (_SonArea.w > 0.5)
                {
                    // cả hình dời theo điểm bám đất của nó nên không bị méo; ánh sáng lấy quanh thân
                    float3 w = TransformObjectToWorld(input.positionOS); float2 pv = float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13);
                    float2 at = w.xy;
                    if (_Column > 0.5) pv = at; // các khúc xếp chồng phải khớp nhau ở mối nối
                    float2 q = SonWarp(pv); w.xy += q - pv;
                    o.positionCS = TransformWorldToHClip(w);
                    half3 l = SonLitAt(_Column > 0.5 ? at : lerp(pv + float2(0, 1.6), at, 0.45), w.xy);
                    o.color.rgb *= lerp(half3(1, 1, 1), min(l * 0.86 + 0.16, 1.12), _Lit);
                }
                return o;
            }
            half4 UnlitFragment(Varyings input) : SV_Target
            {
                // pixel sắc cạnh ở mọi tỉ lệ phóng: chỉ làm mềm đúng một điểm ảnh màn hình ở ranh giới hai texel
                float2 ts; _MainTex.GetDimensions(ts.x, ts.y);
                float2 px = input.uv * ts, seam = floor(px + 0.5);
                input.uv = (seam + clamp((px - seam) / max(fwidth(px), 1e-4), -0.5, 0.5)) / ts;
                half4 c = CommonUnlitFragment(input, input.color);
                c.rgb = lerp(c.rgb, _Flash.rgb, _Flash.a);
                if (_SonArea.w > 0.5) c.rgb = lerp(c.rgb, _SonFog.rgb, _Haze);
                return c;
            }
            ENDHLSL
        }
    }
}
