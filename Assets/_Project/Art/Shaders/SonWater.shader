// Nước: _Kind 0 mặt nước cắt ngang (sóng do WaterSheet tính sẵn trong lưới), 1 thác đổ. Dùng cho nước trong, dịch độc, kim loại nóng chảy.
Shader "SON/Water"
{
    Properties
    {
        _Kind ("Kind", Float) = 0
        _Shallow ("Màu gần mặt", Color) = (0.4,0.9,0.85,0.55)
        _Body ("Màu dưới sâu", Color) = (0.04,0.2,0.28,0.9)
        _Foam ("Bọt", Color) = (0.9,1,1,1)
        _Self ("Tự sáng", Range(0,2)) = 0
        _Speed ("Tốc độ chảy", Float) = 1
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
            #include "SonCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Kind; half4 _Shallow, _Body, _Foam; float _Self, _Speed;
            CBUFFER_END
            // uv: x theo u thế giới, y = độ sâu dưới mặt (u) hoặc 0..1 dọc thác; uv2: x = bề rộng / bề sâu, y = độ dốc sóng
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; float2 k : TEXCOORD1; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float2 k : TEXCOORD1; float2 w : TEXCOORD2; };
            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.p);
                if (_Kind > 0.5) w.xy = SonWarp(w.xy);
                o.p = TransformWorldToHClip(w); o.uv = i.uv; o.k = i.k; o.w = w.xy; return o;
            }
            half4 frag(V i) : SV_Target
            {
                float t = _SonWind.y * _Speed;
                half3 l = _SonArea.w > 0.5 ? SonLitAt(SonUnwarp(i.w), i.w) : 1; l = lerp(l, 1, saturate(_Self));
                if (_Kind < 0.5)
                {
                    half ground = _SonArea.w > 0.5 ? smoothstep(-0.08, 0.06, SonField(SonUnwarp(i.w)).r) : 1;
                    float d = i.uv.y, D = max(0.05, i.k.x);
                    half n = SonNoise(float2(i.w.x * 0.05 + t * 0.02, i.w.y * 0.16 - t * 0.01)).r;
                    half c1 = SonNoise(float2(i.w.x * 0.07 + t * 0.03, i.w.y * 0.11 + t * 0.02)).a, c2 = SonNoise(float2(i.w.x * 0.06 - t * 0.026, i.w.y * 0.1 - t * 0.02)).a;
                    half caus = pow(saturate(1 - min(c1, c2) * 3.2), 3) * exp(-d * 0.35);
                    half4 c = lerp(_Shallow, _Body, saturate(d / min(D, 6.0) + (n - 0.5) * 0.35));
                    c.rgb *= l; c.rgb += _Foam.rgb * caus * 0.34 * (l + _Self);
                    // dải phản chiếu nằm ngang sát mặt
                    half st = SonNoise(float2(i.w.x * 0.018 + sin(i.w.y * 7 + t * 1.4) * 0.006, i.w.y * 0.7 - t * 0.02)).g;
                    c.rgb += (_SonSun.rgb * 0.6 + l * 0.3) * _Foam.rgb * smoothstep(0.55, 0.85, st) * exp(-d * 1.6) * 0.28;
                    half line1 = smoothstep(0.1, 0.03, d) * smoothstep(0.3, 0.62, st + 0.2) , slope = saturate(abs(i.k.y) * 1.4);
                    c.rgb = lerp(c.rgb, _Foam.rgb * (l * 0.7 + _Self * 0.4), line1 * (0.4 + 0.6 * slope));
                    c.a = lerp(c.a, 1, line1 * 0.85) * ground;
                    return c;
                }
                float u = i.uv.x, W = i.k.x, H = i.k.y, y = i.uv.y * H; // y: từ đỉnh xuống
                float v = log(1 + y * 0.0133) * 75 - t * 9; // nước rơi nhanh dần; thời gian không được nhân với y, kẻo chơi lâu vân nước bị xé ngang
                half s = SonNoise(float2(i.w.x * 0.075 + 0.13, v * 0.0052)).r * 0.55 + SonNoise(float2(i.w.x * 0.17 + 0.6, v * 0.011 + 0.4)).r * 0.45;
                float e = (abs(u - 0.5) * 2 - 1) * W * 0.5 + (SonNoise(float2(u * 0.12, v * 0.012)).g - 0.35) * 0.9;
                half a = smoothstep(0.05, -0.35, e) * smoothstep(0, 0.6, y);
                half foam = smoothstep(0.5, 0.78, s) + smoothstep(2.6, 0, H - y) * (0.4 + 0.6 * s) + smoothstep(-0.5, 0, e) * 0.4;
                half4 c = lerp(_Body, _Shallow, saturate(s * 1.6 - 0.25)); c.rgb = lerp(c.rgb, _Foam.rgb, saturate(foam) * 0.8) * (l * 0.95 + _Self * 0.5);
                c.a = a * lerp(_Shallow.a, 1, saturate(foam) * 0.7); return c;
            }
            ENDHLSL
        }
    }
}
