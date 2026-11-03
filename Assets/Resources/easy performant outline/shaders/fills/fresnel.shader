Shader "Hidden/EPO/Fill/Basic/Fresnel" {
	Properties {
		_PublicOuterColor ("Outer color", Vector) = (1,0,0,1)
		_PublicInnerColor ("Inner color", Vector) = (0,1,0,1)
		_PublicFresnelPower ("Fresnel power", Float) = 2
		_PublicFresnelMultiplier ("Fresnel multipler", Float) = 1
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
            #define EPO_FILL_FRESNEL
            #include "Assets/Shader/CGIncludes/PortOutlineFill.cginc"
            
            ENDCG
        }
    }
}