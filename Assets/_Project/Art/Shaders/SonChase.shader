// Thứ đuổi theo trong năm Thử Thách Đền: một tấm che khung hình, phần nằm sau mép _SonChase.x (theo hướng yz) bị nuốt.
// _Kind 0 bão từ · 1 gai · 2 sập hang · 3 nước xoáy · 4 dung nham · 5 màn sáng trong cổng đá (dùng uv, không theo mép)
Shader "SON/Chase"
{
    Properties
    {
        _BaseColor ("Thân", Color) = (0.1,0.12,0.2,0.96)
        _Hot ("Mép", Color) = (0.6,0.8,1,1)
        _Kind ("Kind", Float) = 0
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
                half4 _BaseColor, _Hot; float _Kind;
            CBUFFER_END
            float4 _SonChase; // mép, hướng x, hướng y, bật
            struct V { float4 p : SV_POSITION; float2 w : TEXCOORD0; float2 uv : TEXCOORD1; };
            V vert(float3 p : POSITION, float2 uv : TEXCOORD0) { V o; float3 w = TransformObjectToWorld(p); o.p = TransformWorldToHClip(w); o.w = w.xy; o.uv = uv; return o; }

            float H(float2 p) { return frac(sin(dot(p, float2(41.3, 289.1))) * 43758.5); }
            /// x: khoảng cách tới tâm ô gần nhất, y: hiệu tới ô thứ hai (mép ô), z: số ngẫu nhiên của ô
            float3 Cells(float2 p)
            {
                float2 b = floor(p); float3 r = float3(9, 9, 0);
                [unroll] for (int j = -1; j <= 1; j++) [unroll] for (int i = -1; i <= 1; i++)
                {
                    float2 c = b + float2(i, j); float h = H(c); float2 q = c + 0.2 + 0.6 * float2(h, H(c + 7.7)) - p; float d = dot(q, q);
                    if (d < r.x) { r.y = r.x; r.x = d; r.z = h; } else if (d < r.y) r.y = d;
                }
                r.xy = sqrt(r.xy); return float3(r.x, r.y - r.x, r.z);
            }

            half4 frag(V i) : SV_Target
            {
                float t = _SonWind.y;
                if (_Kind > 4.5)
                {
                    float2 q = (i.uv - float2(0.5, 0.42)) * float2(1, 1.25); float r = length(q) * 2, a = atan2(q.y, q.x);
                    half n = SonNoise(float2(a * 0.32 + r * 0.5 - t * 0.05, r * 0.35 - t * 0.09)).r, m = SonNoise(float2(a * 0.16 - t * 0.03, r * 0.7 + t * 0.07)).g;
                    half k = saturate(1 - r), s = smoothstep(0.42, 0.8, n * 0.6 + m * 0.5 + k * 0.25);
                    return half4(lerp(_BaseColor.rgb, _Hot.rgb, s) * (0.8 + k), smoothstep(0, 0.35, k) * (0.45 + 0.5 * s));
                }
                float2 d = _SonChase.yz, w = i.w; float s = _SonChase.x - dot(w, d), v = dot(w, float2(-d.y, d.x));
                if (_SonChase.w < 0.5 || s < -9) discard;
                half3 c; half a;
                if (_Kind < 0.5)
                {
                    float n = SonNoise(float2(v * 0.021, t * 0.16)).r * 7 + SonNoise(float2(v * 0.09, t * 0.4)).g * 3 - 5; s += n;
                    half f = SonNoise(float2(w.x * 0.018 - t * 0.55, w.y * 0.045 + sin(t * 0.7) * 0.05)).r * 0.6 + SonNoise(float2(w.x * 0.05 - t * 1.1, w.y * 0.11)).g * 0.4;
                    half rim = exp(-abs(s - 0.6) * 0.42);
                    c = lerp(_BaseColor.rgb, _Hot.rgb * 0.34, smoothstep(0.4, 0.85, f)) + _Hot.rgb * rim * (0.35 + 0.5 * f);
                    // tia sét: vệt mảnh dọc theo mép, chớp ngắt quãng
                    float k = floor(t * 9); float bolt = s - 3 - (SonNoise(float2(v * 0.045 + k * 0.37, k * 0.13)).r - 0.5) * 16;
                    c += half3(0.8, 0.9, 1) * exp(-abs(bolt) * 5) * step(0.52, H(float2(k, 3))) * 2.2;
                    a = smoothstep(-2.2, 2.6, s + f * 2.4) * _BaseColor.a;
                }
                else if (_Kind < 1.5)
                {
                    // dây gai: hai lớp gân chồng nhau, vươn ngọn ra trước mép
                    float reach = 5 * SonNoise(float2(v * 0.05, t * 0.07)).r + 3.5 * SonNoise(float2(v * 0.17, t * 0.11)).g - 3;
                    float2 q = float2(s * 0.05 - t * 0.02, v * 0.05); half r1 = 1 - abs(SonNoise(q).r * 2 - 1), r2 = 1 - abs(SonNoise(q * 2.1 + 0.37).g * 2 - 1);
                    half vine = max(smoothstep(0.72, 0.86, r1), smoothstep(0.78, 0.9, r2)), core = max(smoothstep(0.88, 0.98, r1), smoothstep(0.92, 0.99, r2) * 0.7);
                    float e = s + reach; half solid = smoothstep(1.5, 7, e);
                    c = lerp(_BaseColor.rgb * 0.55, _BaseColor.rgb * 1.5 + 0.03, vine) + _Hot.rgb * core * (0.25 + 0.75 * exp(-max(0, e - 1) * 0.22));
                    a = saturate(max(solid, vine * smoothstep(-1.5, 0.8, e)));
                }
                else if (_Kind < 2.5)
                {
                    // đá lở: các tảng to rơi xuống, khe giữa các tảng đầy bụi
                    float2 q = w; q.y += t * (d.y < -0.5 ? 0.0 : 7.0); q += (SonNoise(w * 0.05).rg - 0.5) * 2; float3 r = Cells(q * 0.23 + float2(0, s * 0.0));
                    float e = s + (r.z - 0.5) * 7 + sin(v * 0.4 + t * 6) * 0.3; half rock = smoothstep(0.02, 0.1, r.y), top = saturate(1 - r.x * 1.3);
                    half dust = smoothstep(-6, 3, s + SonNoise(float2(v * 0.03, w.y * 0.02 + t * 0.12)).r * 9 - 3) * 0.6;
                    half3 stone = _BaseColor.rgb * (0.55 + 0.9 * top + 0.3 * r.z);
                    half on = smoothstep(0, 0.5, e) * lerp(0.75, 1, rock);
                    c = lerp(_Hot.rgb * 0.75, lerp(_BaseColor.rgb * 0.35, stone, rock), on); a = saturate(max(on, dust));
                }
                else
                {
                    bool lava = _Kind > 3.5; float wob = lava ? 0.7 : 1.15;
                    float e = s + (sin(v * 0.23 + t * 1.9) * 0.55 + sin(v * 0.57 - t * 2.7) * 0.28 + (SonNoise(float2(v * 0.03, t * 0.08)).r - 0.5) * 2.4) * wob;
                    if (lava)
                    {
                        float2 q = w * 0.16 + float2(t * 0.12, -t * 0.2) + (SonNoise(w * 0.03 + t * 0.02).rg - 0.5) * 1.6; float3 r = Cells(q);
                        half crack = 1 - smoothstep(0.03, 0.22, r.y), heat = exp(-max(0, e) * 0.16);
                        c = lerp(_BaseColor.rgb * (0.7 + 0.5 * r.z), _Hot.rgb, saturate(crack * (0.55 + heat) + heat * 0.75)) + half3(1, 0.85, 0.45) * exp(-abs(e) * 1.6) * 1.2;
                        a = smoothstep(-0.12, 0.2, e); half g = exp(-max(0, -e) * 0.5) * 0.4; c = lerp(_Hot.rgb, c, a); a = max(a, g);
                    }
                    else
                    {
                        half n1 = SonNoise(w * 0.035 + float2(t * 0.07, -t * 0.05)).r, n2 = SonNoise(w * 0.06 - float2(t * 0.05, t * 0.09)).g; half web = smoothstep(0.78, 0.98, 1 - abs(n1 - n2) * 2.4);
                        c = lerp(_BaseColor.rgb * 1.9, _BaseColor.rgb, saturate(e * 0.07)) + _Hot.rgb * web * 0.3 * exp(-max(0, e) * 0.09);
                        half foam = smoothstep(0.5, 0.72, SonNoise(float2(v * 0.09 + t * 0.1, e * 0.13 - t * 0.12)).r + exp(-max(0, e) * 0.7) * 0.55);
                        c = lerp(c, half3(0.86, 0.97, 1), foam * exp(-max(0, e) * 0.8)); a = smoothstep(-0.1, 0.25, e) * _BaseColor.a;
                    }
                }
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
