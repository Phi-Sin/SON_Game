// Không khí: sương trôi (_Kind 0) và tia sáng xiên (_Kind 1). Một tấm che khung hình cho mỗi lớp.
Shader "SON/Air"
{
    Properties
    {
        _BaseColor ("Màu", Color) = (1,1,1,0.3)
        _Kind ("Kind", Float) = 0
        _Scale ("Cỡ", Float) = 0.02
        _Speed ("Trôi", Float) = 0.4
        _Par ("Bám theo camera", Float) = 0
        _Low ("Dồn xuống dưới", Float) = 0.6
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha [_Dst]
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "SonCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; float _Kind, _Scale, _Speed, _Par, _Low, _Dst;
            CBUFFER_END
            struct V { float4 p : SV_POSITION; float2 w : TEXCOORD0; float2 uv : TEXCOORD1; };
            V vert(float3 p : POSITION, float2 uv : TEXCOORD0) { V o; float3 w = TransformObjectToWorld(p); o.p = TransformWorldToHClip(w); o.w = w.xy; o.uv = uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float t = _SonWind.y; float2 q = i.w - _WorldSpaceCameraPos.xy * _Par;
                half4 lm = _SonArea.w > 0.5 ? SonLightAt(SonUnwarp(i.w)) : half4(0, 0, 0, 1);
                if (_Kind < 0.5)
                {
                    float2 a = q * float2(_Scale * 0.45, _Scale) + float2(-t * _Speed * _Scale, t * 0.004);
                    half n = SonNoise(a).r * 0.6 + SonNoise(a * 2.3 + float2(-t * _Speed * _Scale * 0.8, 0.3)).g * 0.4;
                    half k = smoothstep(0.3, 0.86, n) * lerp(1, saturate(1.15 - i.uv.y * 1.25), _Low);
                    // sương dạt ra khi SON lao qua
                    float2 d = i.w - _SonPlayer.xy; k *= 1 - 0.5 * exp(-dot(d, d) * 0.03) * saturate(length(_SonPlayer.zw) * 0.05);
                    half3 c = _BaseColor.rgb * (0.75 + 0.5 * lm.a) + lm.rgb * 0.4;
                    return half4(c, k * _BaseColor.a);
                }
                float2 L = normalize(_SonSunDir.xy + float2(0, 1e-3)); float u = dot(q, float2(L.y, -L.x));
                half b = SonNoise(float2(u * _Scale, 0.13 + t * 0.006)).r * 0.62 + SonNoise(float2(u * _Scale * 3.1 + 0.4, 0.71 - t * 0.011)).g * 0.38;
                b = smoothstep(0.52, 0.86, b);
                half dust = 0.72 + 0.56 * SonNoise(q * 0.045 + float2(-t * 0.01, t * 0.014)).r;
                half fall = smoothstep(-0.1, 0.55, i.uv.y) * smoothstep(1.25, 0.8, i.uv.y);
                return half4(_BaseColor.rgb, saturate(b * dust * fall * _BaseColor.a * lerp(0.12, 1, smoothstep(0.08, 0.7, lm.a))));
            }
            ENDHLSL
        }
    }
}
