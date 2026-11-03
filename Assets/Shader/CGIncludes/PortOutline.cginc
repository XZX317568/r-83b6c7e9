// Compatibility implementation for the retained EPOOutline command-buffer renderer.
// Geometry passes use mesh UVs; postprocess passes draw expanded bounds, not a screen quad.
#ifndef PORT_OUTLINE_INCLUDED
#define PORT_OUTLINE_INCLUDED
#include "UnityCG.cginc"
struct EPOInput { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct EPOVaryings { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float4 screen : TEXCOORD1; float3 world : TEXCOORD2; float3 normal : TEXCOORD3; };
float4 _EPOColor, _CutoutTexture_ST, _CutoutMask;
float _CutoutThreshold, _TextureIndex, _EffectSize;
float2 _Scale, _Shift;
sampler2D _MainTex, _InfoBuffer;
float4 _MainTex_TexelSize;
#ifdef TEXARRAY_CUTOUT
UNITY_DECLARE_TEX2DARRAY(_CutoutTexture);
#else
sampler2D _CutoutTexture;
#endif
EPOVaryings EPOVert(EPOInput v)
{
    UNITY_SETUP_INSTANCE_ID(v);
    EPOVaryings o;
    o.vertex = UnityObjectToClipPos(v.vertex);
    o.screen = ComputeScreenPos(o.vertex);
    o.uv = v.uv;
    o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.normal = UnityObjectToWorldNormal(v.normal);
    return o;
}
EPOVaryings EPOBoundsVert(EPOInput v)
{
    EPOVaryings o = EPOVert(v);
    // BlitUtility supplies eight corners with outward normals and per-object matrices.
    // Keep both faces coincident for flat sprites; the stencil increments prevent double writes.
    float2 direction = mul((float3x3)UNITY_MATRIX_V, o.normal).xy;
    o.vertex.xy += sign(direction) * _EffectSize * o.vertex.w / _ScreenParams.xy;
    o.screen = ComputeScreenPos(o.vertex);
    return o;
}
float2 EPOUV(EPOVaryings i) { return i.screen.xy / i.screen.w; }
void EPOCutout(EPOVaryings i)
{
#ifdef USE_CUTOUT
    float2 uv = i.uv * _CutoutTexture_ST.xy + _CutoutTexture_ST.zw;
    #ifdef TEXARRAY_CUTOUT
    float4 cutout = UNITY_SAMPLE_TEX2DARRAY(_CutoutTexture, float3(uv, _TextureIndex));
    #else
    float4 cutout = tex2D(_CutoutTexture, uv);
    #endif
    clip(dot(cutout, _CutoutMask) - _CutoutThreshold);
#endif
}
void EPOBackMask(EPOVaryings i)
{
#if defined(BACK_OBSTACLE_RENDERING) || defined(BACK_MASKING_RENDERING)
    float kind = tex2D(_InfoBuffer, EPOUV(i)).b;
    #ifdef BACK_OBSTACLE_RENDERING
    clip(0.1 - kind);
    #else
    clip(0.5 - kind);
    #endif
#endif
}
float4 EPOOutlineFrag(EPOVaryings i) : SV_Target
{
    EPOCutout(i); EPOBackMask(i);
    return _EPOColor;
}
float4 EPOMaskFrag(EPOVaryings i) : SV_Target { EPOCutout(i); return 0; }
float4 EPOCopyFrag(EPOVaryings i) : SV_Target
{
    float4 c = tex2D(_MainTex, EPOUV(i));
#ifdef EDGE_MASK
    // Mark empty areas only; they must remain writable wherever an outline can expand.
    clip(0.001 - c.a);
#endif
    return c;
}
float4 EPOFinalFrag(EPOVaryings i) : SV_Target
{
    float2 uv = EPOUV(i);
    float4 c = tex2D(_MainTex, uv);
#ifdef USE_INFO_BUFFER
    c.a *= 1 - step(0.1, tex2D(_InfoBuffer, uv).b);
#endif
    return c;
}
float EPOSize(float2 uv, bool blur)
{
#ifdef USE_INFO_BUFFER
    float4 info = tex2D(_InfoBuffer, uv);
    return blur ? info.g : info.r;
#else
    return 1;
#endif
}
float4 EPODilateFrag(EPOVaryings i) : SV_Target
{
    float2 uv = EPOUV(i);
    float2 delta = _Shift * abs(_MainTex_TexelSize.xy) * EPOSize(uv, false);
    float4 best = tex2D(_MainTex, uv);
    // Select a whole color/metadata sample, not independent channel maxima.
    // Base is a 5-tap max filter; higher quality fills fractional gaps in the same radius.
    #if defined(ULTRA_QUALITY_DILATE)
    #define EPO_STEPS 8
    #elif defined(HIGH_QUALITY_DILATE)
    #define EPO_STEPS 4
    #else
    #define EPO_STEPS 2
    #endif
    [unroll] for (int n = -EPO_STEPS; n <= EPO_STEPS; n++)
    {
        float4 c = tex2D(_MainTex, uv + delta * (2.0 * n / EPO_STEPS));
        if (c.a > best.a) best = c;
    }
    return best;
}
float4 EPOBlurFrag(EPOVaryings i) : SV_Target
{
    float2 uv = EPOUV(i);
    float2 delta = _Shift * abs(_MainTex_TexelSize.xy) * EPOSize(uv, true);
    #if defined(GAUSSIAN13X13)
    #define EPO_RADIUS 6
    #elif defined(GAUSSIAN9X9)
    #define EPO_RADIUS 4
    #else
    #define EPO_RADIUS 2
    #endif
    float4 total = 0; float weights = 0;
    [unroll] for (int n = -EPO_RADIUS; n <= EPO_RADIUS; n++)
    {
        #if defined(BOX_BLUR)
        float weight = 1;
        #elif defined(ANISOTROPIC_BLUR)
        float weight = EPO_RADIUS + 1 - abs(n);
        #else
        float sigma = max(1, EPO_RADIUS * 0.5);
        float weight = exp(-n * n / (2 * sigma * sigma));
        #endif
        float4 c = tex2D(_MainTex, uv + delta * n);
        total += float4(c.rgb * c.a, c.a) * weight;
        weights += weight;
    }
    return float4(total.rgb / max(total.a, 0.00001), total.a / weights);
}
#endif
