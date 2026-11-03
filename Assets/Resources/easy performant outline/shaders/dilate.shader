Shader "Hidden/Dilate" {
	Properties {
	}
    // Reconstructed against EPOOutline.OutlineEffect and BlitUtility's retained contract.
    SubShader
    {
        Cull Off ZTest Always ZWrite Off
        Stencil { Ref [_Ref] Comp [_Comparison] Pass IncrWrap }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex EPOBoundsVert
            #pragma fragment EPODilateFrag
            #pragma multi_compile_instancing
            #pragma multi_compile __ USE_INFO_BUFFER
            #pragma multi_compile __ INFO_BUFFER_STAGE
            #pragma multi_compile BASE_QALITY_DILATE HIGH_QUALITY_DILATE ULTRA_QUALITY_DILATE
            #include "Assets/Shader/CGIncludes/PortOutline.cginc"
            
            ENDCG
        }
    }
}