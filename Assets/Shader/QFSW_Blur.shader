Shader "QFSW/Blur"
{
    Properties
    {
        _Color ("Main Color", Color) = (1,1,1,1)
        _OverlayColor ("Overlay Color", Color) = (1,1,1,1)
        _MainTex ("Tint Color (RGB)", 2D) = "white" {}
        _Radius ("Radius", Range(0,20)) = 1
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        GrabPass { "_PortBlurBackground" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex PortUIVert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "CGIncludes/PortUI.cginc"
            sampler2D _MainTex, _PortBlurBackground;
            float4 _PortBlurBackground_TexelSize;
            fixed4 _OverlayColor;
            float _Radius;
            fixed4 frag(PortUIVaryings i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                float2 d = abs(_PortBlurBackground_TexelSize.xy) * _Radius;
                fixed4 blur = tex2D(_PortBlurBackground, uv) * 4;
                blur += (tex2D(_PortBlurBackground, uv + float2(d.x,0)) + tex2D(_PortBlurBackground, uv - float2(d.x,0))
                       + tex2D(_PortBlurBackground, uv + float2(0,d.y)) + tex2D(_PortBlurBackground, uv - float2(0,d.y))) * 2;
                blur += tex2D(_PortBlurBackground, uv + d) + tex2D(_PortBlurBackground, uv - d)
                      + tex2D(_PortBlurBackground, uv + float2(d.x,-d.y)) + tex2D(_PortBlurBackground, uv + float2(-d.x,d.y));
                blur /= 16;
                fixed4 tint = tex2D(_MainTex, i.uv) * i.color;
                fixed3 color = lerp(blur.rgb * tint.rgb, _OverlayColor.rgb, _OverlayColor.a);
                return PortUIClip(fixed4(color, tint.a), i);
            }
            ENDCG
        }
    }
}
