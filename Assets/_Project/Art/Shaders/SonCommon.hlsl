// Dữ liệu chung của một khu (AreaStage đẩy lên mỗi khung): trường khoảng cách địa hình, bản đồ sáng, gió, vết SON đi qua,
// và phép uốn nhẹ thế giới để mặt đất lượn tự nhiên mà va chạm vẫn là ô vuông.
#ifndef SON_COMMON
#define SON_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_SonField); TEXTURE2D(_SonLight); TEXTURE2D(_SonNoise);
float4 _SonArea;    // rộng, cao (u), độ uốn, 1 = có dữ liệu khu
float4 _SonWind;    // sức gió, thời gian, hướng, độ giật
float4 _SonPlayer;  // x, y (đã uốn), vx, vy
float4 _SonTrail[16]; // x, y, vận tốc ngang, sức còn lại
float4 _SonBurst[4];  // x, y, tuổi (s), sức
half4 _SonAmb, _SonSun, _SonFog, _SonRim, _SonSelf;
float4 _SonSunDir;

float SonWarpY(float x) { return _SonArea.z * (0.42 * sin(x * 0.131 + 1.3) + 0.24 * sin(x * 0.287 + 4.1) + 0.10 * sin(x * 0.61)); }
float SonWarpX(float y) { return _SonArea.z * (0.20 * sin(y * 0.21 + 0.7) + 0.10 * sin(y * 0.53 + 2.0)); }
float2 SonWarp(float2 p) { p.x += SonWarpX(p.y); p.y += SonWarpY(p.x); return p; }
float2 SonUnwarp(float2 p) { p.y -= SonWarpY(p.x); p.x -= SonWarpX(p.y); return p; }

half4 SonNoise(float2 p) { return SAMPLE_TEXTURE2D_LOD(_SonNoise, sampler_LinearRepeat, p, 0); }
/// R: khoảng cách tới mặt đất (âm = trong đất) · G: tới mép tường nền (âm = có tường) · B: độ thoáng
float4 SonField(float2 w) { float4 f = SAMPLE_TEXTURE2D_LOD(_SonField, sampler_LinearClamp, w / _SonArea.xy, 0); f.rg = f.rg * 32.0 - 16.0; return f; }
/// rgb: đèn · a: trời lọt tới
half4 SonLightAt(float2 w) { half4 l = SAMPLE_TEXTURE2D_LOD(_SonLight, sampler_LinearClamp, w / _SonArea.xy, 0); l.rgb *= 4.0; return l; }

/// Ánh sáng quanh SON: đốm Tàn Hỏa trước ngực soi nhẹ cảnh vật
half3 SonSelfLight(float2 p) { float2 d = p - _SonPlayer.xy - float2(0, 1.8); return _SonSelf.rgb * exp(-dot(d, d) / max(1.0, _SonSelf.a)); }

/// Ánh sáng phẳng cho sprite, cây cỏ
half3 SonLitAt(float2 w, float2 p)
{
    if (_SonArea.w < 0.5) return half3(1, 1, 1);
    half4 l = SonLightAt(w);
    return l.rgb + _SonAmb.rgb * (0.45 + 0.55 * l.a) + _SonSun.rgb * l.a * 0.62 + SonSelfLight(p);
}

/// Gió tại một điểm: nền lay chậm + cơn giật chạy ngang màn hình
float SonWindAt(float2 p)
{
    float t = _SonWind.y, d = _SonWind.z;
    float gust = SonNoise(float2((p.x - t * 9.0 * d) * 0.011, p.y * 0.008 + t * 0.013)).r;
    gust = smoothstep(0.42, 0.85, gust);
    float sway = sin(t * 1.7 + p.x * 0.35 + p.y * 0.2) * 0.35 + sin(t * 2.9 + p.x * 0.8) * 0.18;
    return _SonWind.x * (sway + d * (0.25 + gust * (1.5 + _SonWind.w)));
}

/// Lực SON gây ra lên cây cỏ quanh mình: đi qua thì rạp theo hướng chạy, lướt hay đáp đất thì bùng gió ra hai bên
float2 SonPush(float2 p, float radius)
{
    float2 f = 0;
    [loop] for (int i = 0; i < 16; i++)
    {
        float4 q = _SonTrail[i];
        if (q.w <= 0.001) continue;
        float2 d = p - q.xy; float k = saturate(1 - length(d * float2(1, 0.7)) / radius); k *= k * q.w;
        f.x += k * (clamp(q.z * 0.1, -1.6, 1.6) + sign(d.x) * 0.55);
        f.y -= k * 0.35;
    }
    [loop] for (int j = 0; j < 4; j++)
    {
        float4 q = _SonBurst[j];
        if (q.w <= 0.001) continue;
        float2 d = p - q.xy; float l = length(d), r = q.z * 26.0; float k = exp(-(l - r) * (l - r) * 0.12) * q.w * exp(-q.z * 2.6);
        f.x += k * sign(d.x) * 1.5;
    }
    return f;
}
#endif
