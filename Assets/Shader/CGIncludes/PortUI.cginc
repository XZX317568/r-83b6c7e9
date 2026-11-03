#ifndef IOS_PORT_UI_INCLUDED
#define IOS_PORT_UI_INCLUDED
#include "UnityCG.cginc"
#include "UnityUI.cginc"
struct PortUIInput { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
struct PortUIVaryings { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 local : TEXCOORD1; float4 screen : TEXCOORD2; };
fixed4 _Color;
float4 _MainTex_ST;
float4 _ClipRect;
PortUIVaryings PortUIVert(PortUIInput v)
{
    PortUIVaryings o;
    o.local = v.vertex;
    o.vertex = UnityObjectToClipPos(v.vertex);
    o.screen = ComputeGrabScreenPos(o.vertex);
    o.uv = TRANSFORM_TEX(v.uv, _MainTex);
    o.color = v.color * _Color;
    return o;
}
fixed4 PortUIClip(fixed4 c, PortUIVaryings i)
{
#ifdef UNITY_UI_CLIP_RECT
    c.a *= UnityGet2DClipping(i.local.xy, _ClipRect);
#endif
#ifdef UNITY_UI_ALPHACLIP
    clip(c.a - 0.001);
#endif
    return c;
}
#endif
