// Cây cỏ, dây leo, cờ, xích: hình trong atlas, uốn theo gió và theo SON. COLOR.a = độ mềm; TEXCOORD1 = gốc xoay (x,y), pha, cao (âm = vật treo).
Shader "SON/Flora"
{
    Properties
    {
        [MainTexture] _BaseMap ("Atlas", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Lit ("Ăn sáng của khu", Range(0,1)) = 1
        _Haze ("Phủ sương", Range(0,1)) = 0
        _Fade ("Độ đậm", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "SonCommon.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; float _Lit, _Haze, _Fade;
            CBUFFER_END
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; float4 piv : TEXCOORD1; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half3 c : TEXCOORD1; float3 near : TEXCOORD2; };
            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.p); float2 pv = i.piv.xy;
                float h = i.piv.w, k = saturate((w.y - pv.y) / h), soft = i.c.a * 4.0; // 0 ở gốc, 1 ở ngọn
                float2 tip = lerp(pv, w.xy, 0.7);
                float a = SonWindAt(pv + float2(i.piv.z, 0)) * 0.1 + sin(_SonWind.y * (3.1 + i.piv.z) + i.piv.z * 40 + w.x * 0.5) * 0.02 * _SonWind.x;
                float2 push = abs(w.z) < 3.0 ? SonPush(tip, 3.4) : 0;
                a = clamp(a * soft + push.x * 0.8 * min(1, soft * 1.6), -1.15, 1.15) * k * (0.45 + 0.55 * k);
                // xoay quanh gốc để không bị kéo dài
                float s, c; sincos(h < 0 ? -a : a, s, c); float2 d = w.xy - pv; d = float2(d.x * c + d.y * s, -d.x * s + d.y * c);
                w.xy = SonWarp(pv) + d;
                o.p = TransformWorldToHClip(w); o.uv = i.uv;
                // vật tiền cảnh mờ đi quanh SON để không che mất lúc chơi
                float3 cam = _WorldSpaceCameraPos; float k2 = (w.z - cam.z) / -cam.z; o.near = float3(w.xy - (cam.xy + (_SonPlayer.xy + float2(0, 1.8) - cam.xy) * k2), w.z < -3 ? 1 : 0);
                half3 l = lerp(half3(1, 1, 1), SonLitAt(pv + float2(0, h * 0.4), w.xy), _Lit);
                o.c = i.c.rgb * _BaseColor.rgb * l * (0.82 + 0.3 * k); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                t.rgb = lerp(t.rgb * i.c, _SonFog.rgb, _Haze); t.a *= _Fade * _BaseColor.a * lerp(1, smoothstep(2.0, 6.5, length(i.near.xy)) * 0.86 + 0.14, i.near.z); return t;
            }
            ENDHLSL
        }
    }
}
