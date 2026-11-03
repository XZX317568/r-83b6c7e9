Shader "UI/ScratchReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Prize", 2D) = "white" {}
        _CoverTex ("Cover", 2D) = "white" {}
        _MaskTex ("Mask", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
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
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "CGIncludes/PortUI.cginc"
            sampler2D _MainTex, _CoverTex, _MaskTex;
            fixed4 frag(PortUIVaryings i) : SV_Target
            {
                fixed4 prize = tex2D(_MainTex, i.uv);
                fixed4 cover = tex2D(_CoverTex, i.uv);
                fixed reveal = saturate(tex2D(_MaskTex, i.uv).r);
                return PortUIClip(lerp(cover, prize, reveal) * i.color, i);
            }
            ENDCG
        }
    }
}
