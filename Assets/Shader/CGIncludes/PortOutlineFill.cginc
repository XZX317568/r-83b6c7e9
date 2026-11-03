#include "PortOutline.cginc"
float4 _PublicColor, _PublicGapColor, _PublicOuterColor, _PublicInnerColor;
float _PublicFresnelPower, _PublicFresnelMultiplier;
float _PublicHorizontalSize, _PublicVerticalSize, _PublicHorizontalGapSize, _PublicVerticalGapSize;
float _PublicHorizontalSoftness, _PublicVerticalSoftness, _PublicHorizontalSpeed, _PublicVerticalSpeed;
float _PublicAngle, _PublicSecondaryAlpha, _PublicSize, _PublicGapSize, _PublicSoftness, _PublicSpeed;
float2 EPOPatternUV(EPOVaryings i)
{
    float angle = radians(_PublicAngle);
    float2 p = EPOUV(i) * _ScreenParams.xy / 32;
    return mul(float2x2(cos(angle), -sin(angle), sin(angle), cos(angle)), p);
}
float4 EPOFillFrag(EPOVaryings i) : SV_Target
{
    EPOCutout(i); EPOBackMask(i);
#if defined(EPO_FILL_FRESNEL)
    float rim = saturate(pow(1 - saturate(abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world)))), max(_PublicFresnelPower, 0.001)) * _PublicFresnelMultiplier);
    return lerp(_PublicInnerColor, _PublicOuterColor, rim);
#elif defined(EPO_FILL_DOTS)
    float2 p = EPOPatternUV(i) / max(abs(float2(_PublicHorizontalSize, _PublicVerticalSize)), 0.001);
    p += _Time.y * float2(_PublicHorizontalSpeed, _PublicVerticalSpeed);
    float2 d = abs(frac(p) - 0.5) * 2;
    float2 gap = saturate(float2(_PublicHorizontalGapSize, _PublicVerticalGapSize));
    float2 soft = max(float2(_PublicHorizontalSoftness, _PublicVerticalSoftness), 0.001);
    float2 coverage = 1 - smoothstep(1 - gap - soft, 1 - gap, d);
    float4 c = _PublicColor; c.a *= lerp(_PublicSecondaryAlpha, 1, coverage.x * coverage.y); return c;
#elif defined(EPO_FILL_INTERLACED)
    float p = EPOPatternUV(i).y / max(abs(_PublicSize), 0.001) + _Time.y * _PublicSpeed;
    float d = abs(frac(p) - 0.5) * 2;
    float coverage = 1 - smoothstep(1 - saturate(_PublicGapSize) - max(_PublicSoftness * 0.25, 0.001), 1 - saturate(_PublicGapSize), d);
    return lerp(_PublicGapColor, _PublicColor, coverage);
#else
    return _PublicColor;
#endif
}
