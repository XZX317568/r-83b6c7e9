Shader "Hidden/EPO/Fill/Basic/Dots" {
	Properties {
		_PublicColor ("Color", Vector) = (1,0,0,1)
		_PublicHorizontalSize ("Horizontal size", Float) = 1
		_PublicVerticalSize ("Vertical size", Float) = 1
		_PublicHorizontalGapSize ("Horizontal gap size", Range(-1, 1)) = 0.5
		_PublicVerticalGapSize ("Vertical gap size", Range(-1, 1)) = 0.5
		_PublicHorizontalSoftness ("Horizontal softness", Range(0, 1)) = 0.2
		_PublicVerticalSoftness ("Vertical softness", Range(0, 1)) = 0.2
		_PublicHorizontalSpeed ("Horizontal speed", Float) = 1
		_PublicVerticalSpeed ("Vertical speed", Float) = 1
		_PublicAngle ("Angle", Range(0, 360)) = 0
		_PublicSecondaryAlpha ("Secondary alpha", Range(0, 1)) = 0.2
	}
    // Reconstructed against EPOOutline.OutlineEffect and BlitUtility's retained contract.
    SubShader
    {
        Cull [_Cull] ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Stencil { Ref [_FillRef] Comp Equal Pass Zero }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex EPOVert
            #pragma fragment EPOFillFrag
            #pragma multi_compile_instancing
            #pragma multi_compile __ USE_CUTOUT
            #pragma multi_compile __ TEXARRAY_CUTOUT
            #pragma multi_compile __ BACK_OBSTACLE_RENDERING BACK_MASKING_RENDERING
            #define EPO_FILL_DOTS
            #include "Assets/Shader/CGIncludes/PortOutlineFill.cginc"
            
            ENDCG
        }
    }
}