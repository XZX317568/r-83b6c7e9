Shader "Hidden/EPO/Fill/Basic/Interlaced" {
	Properties {
		_PublicColor ("Color", Vector) = (1,0,0,1)
		_PublicGapColor ("Gap color", Vector) = (1,0,0,0.2)
		_PublicSize ("Size", Float) = 1
		_PublicGapSize ("Gap size", Range(-1, 1)) = 0.2
		_PublicSoftness ("Softness", Range(0, 3)) = 0.75
		_PublicSpeed ("Speed", Float) = 1
		_PublicAngle ("Angle", Range(0, 360)) = 0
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
            #define EPO_FILL_INTERLACED
            #include "Assets/Shader/CGIncludes/PortOutlineFill.cginc"
            
            ENDCG
        }
    }
}