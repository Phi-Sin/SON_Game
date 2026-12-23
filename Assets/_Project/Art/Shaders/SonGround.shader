// Địa hình vẽ theo trường khoảng cách: mép đất lượn và sứt mẻ tự nhiên, khối phồng ở rìa, càng sâu càng chìm vào tối, mặt trên phủ rêu cỏ.
// Một tấm che khung hình cho mỗi lớp; _Kind: 0 khối đất, 1 tường nền, 2 mảng đá tối phía trước.
Shader "SON/Ground"
{
    Properties
    {
        [MainTexture] _BaseMap ("Chất liệu (A = độ cao)", 2D) = "gray" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Kind ("Kind", Float) = 0
        _Grow ("Nở thêm (u)", Float) = 0
        _Rough ("Độ nham nhở mép", Float) = 0.5
        _Bump ("Độ nổi", Float) = 3
        _Fall ("Độ chìm vào tối", Float) = 0.42
        _Deep ("Màu sâu trong đất", Color) = (0.03,0.03,0.06,1)
        _CoverA ("Rêu tối", Color) = (0.1,0.2,0.08,1)
        _CoverB ("Rêu sáng", Color) = (0.6,0.8,0.3,1)
        _Cover ("Bề dày rêu (u)", Float) = 0.6
        _Ember ("Than hồng trong khe", Color) = (0,0,0,1)
        _Haze ("Phủ sương", Range(0,1)) = 0
        _Reach ("Tường nền bám quanh đất (u)", Float) = 5
        _Tile ("Cỡ chất liệu (u)", Float) = 32
        _Gloss ("Độ bóng", Range(0,2)) = 0.35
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
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor, _Deep, _CoverA, _CoverB, _Ember;
                float _Kind, _Grow, _Rough, _Bump, _Fall, _Cover, _Haze, _Reach, _Tile, _Gloss;
            CBUFFER_END
            struct V { float4 p : SV_POSITION; float2 w : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; float3 w = TransformObjectToWorld(p); o.p = TransformWorldToHClip(w); o.w = w.xy; return o; }
            half Hgt(float2 uv) { return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a; }

            half4 frag(V i) : SV_Target
            {
                float2 p = i.w, w = SonUnwarp(p);
                float px = max(length(fwidth(i.w)), 1e-3) * 0.75;
                float4 f = SonField(w);
                bool wall = _Kind > 0.5 && _Kind < 1.5;
                half4 n1 = SonNoise(w * 0.021), n2 = SonNoise(w * 0.083 + 0.37), n3 = SonNoise(w * 0.27);
                float raw = wall ? max(f.g, f.r - _Reach - (n1.r - 0.5) * 9.0) : f.r;
                if (raw - _Grow > _Rough + 0.6) discard;
                float e = 0.45; // hướng ra ngoài khối
                float2 g;
                if (wall) { float4 a = SonField(w + float2(e, 0)), b = SonField(w + float2(0, e)); g = float2(max(a.g, a.r - _Reach), max(b.g, b.r - _Reach)) - max(f.g, f.r - _Reach); }
                else g = float2(SonField(w + float2(e, 0)).r - SonField(w - float2(e, 0)).r, SonField(w + float2(0, e)).r - SonField(w - float2(0, e)).r) * 0.5;
                g /= max(length(g), 1e-3);
                float up = saturate(g.y * 1.6 - 0.5);
                // mép: mặt đi được giữ gần như phẳng, vách và mặt dưới lởm chởm
                float rag = (n2.r - 0.5) * 1.5 + (n3.b - 0.5) * 0.16;
                float d = raw - _Grow + rag * _Rough * lerp(1.0, _Kind < 0.5 && _Grow < 0.1 ? 0.12 : 0.8, up) - (wall ? 0 : 0.05);
                if (_Kind > 1.5) d += (n1.g - 0.5) * 4.0;
                half alpha = saturate(0.5 - d / px);
                if (alpha <= 0.003) discard;

                float2 uv = w / _Tile;
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                half3 alb = t.rgb * lerp(0.72, 1.28, SonNoise(w * 0.013 + 0.2).g) * _BaseColor.rgb;
                float s = 1.4 / 1024.0;
                float2 hn = (t.a - float2(Hgt(uv + float2(s, 0)), Hgt(uv + float2(0, s)))) * _Bump;
                // phồng ở rìa
                float k = saturate(1 + d / (wall ? 0.7 : 1.5));
                float3 N = normalize(float3(g * k * k * 1.35 + hn, 0.62));

                float depth = max(0, -d);
                // rêu, cỏ, bụi phủ mặt trên, rủ xuống theo nhiễu
                float thick = _Cover * (0.35 + n2.g * 1.15 + pow(saturate(n3.r * 1.35 - 0.35), 2) * 1.5) * saturate(0.35 + n1.b * 1.3);
                half cov = _Cover > 0.01 ? smoothstep(0.0, 0.16, thick * smoothstep(0.1, 0.62, g.y + hn.y * 0.15) - depth) : 0;
                if (cov > 0)
                {
                    half ln = SonNoise(w * float2(0.9, 0.42)).b * 0.55 + SonNoise(w * float2(2.3, 1.1)).b * 0.45;
                    half3 cc = lerp(_CoverA.rgb, _CoverB.rgb, saturate(ln * 1.5 - 0.35 + (0.35 - depth) * 0.7));
                    alb = lerp(alb, cc, cov); N = normalize(lerp(N, float3(g * k, 0.55) + float3((ln - 0.5) * 0.9, 0.35, 0), cov * 0.8));
                }

                float2 outside = w + g * (depth + 0.9);
                half4 lm = wall ? SonLightAt(w) : SonLightAt(outside);
                half2 lg = half2(dot(SonLightAt(outside + float2(1.6, 0)).rgb, 0.33), dot(SonLightAt(outside + float2(0, 1.6)).rgb, 0.33)) - dot(lm.rgb, 0.33);
                float3 Ld = normalize(float3(lg * 7.0, 0.45));
                half3 L = _SonSunDir.xyz;
                half sky = lm.a;
                half3 c = alb * (_SonAmb.rgb * (0.42 + 0.58 * sky) * (0.72 + 0.4 * N.y));
                c += alb * _SonSun.rgb * sky * (saturate(dot(N, L)) * 1.25);
                c += alb * lm.rgb * (0.35 + saturate(dot(N, Ld)) * 1.05);
                c += alb * SonSelfLight(p) * (0.4 + 0.6 * N.z);
                // ánh bóng: đá ẩm, kim loại bắt sáng ở gờ
                float3 H1 = normalize(L + float3(0, 0, 1)), H2 = normalize(Ld + float3(0, 0, 1));
                half gl = pow(saturate(t.a * 1.25), 2) * _Gloss * (1 - cov * 0.8);
                c += gl * (_SonSun.rgb * sky * pow(saturate(dot(N, H1)), 26) + lm.rgb * pow(saturate(dot(N, H2)), 22)) * 0.55;
                half crack = smoothstep(0.24, 0.02, t.a) * smoothstep(0.5, 0.78, n1.r + n2.b * 0.25);
                c += _Ember.rgb * crack * (0.65 + 0.35 * sin(_SonWind.y * 1.3 + n1.g * 20));

                if (wall)
                {
                    float near = saturate(f.r / 3.4);
                    c *= lerp(0.24, 1.0, near) * lerp(1.0, 0.72, saturate(depth * 0.12));
                    c += _SonRim.rgb * smoothstep(-0.28, -0.02, d) * (0.25 + 0.4 * sky);
                }
                else
                {
                    float fade = exp(-max(0, depth - 0.35) * _Fall);
                    c = lerp(_Deep.rgb * (0.7 + 0.6 * t.a), c, fade);
                    float rim = smoothstep(-0.2, -0.02, d) * saturate(max(0.12 + dot(g, L.xy) * 0.95, _Kind < 0.5 ? 0.7 * saturate(abs(g.x) * 1.5 - 0.4) : 0)); // vách đứng luôn có viền để thấy chỗ bám
                    c += _SonRim.rgb * rim * (0.32 + 0.68 * sky) * (_Kind > 1.5 ? 0.16 : 0.85);
                }
                c = lerp(c, _SonFog.rgb, _Haze);
                return half4(c, alpha);
            }
            ENDHLSL
        }
    }
}
