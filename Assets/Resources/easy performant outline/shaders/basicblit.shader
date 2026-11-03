Shader "Hidden/BasicBlit" {
	Properties {
	}
    // Reconstructed against EPOOutline.OutlineEffect and BlitUtility's retained contract.
    SubShader
    {
        Cull Off ZTest Always ZWrite Off ColorMask [_ColorMask]
        Stencil { Ref [_Ref] Comp [_Comparison] Pass [_Operation] }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex EPOBoundsVert
            #pragma fragment EPOCopyFrag
            #pragma multi_compile_instancing
            #pragma multi_compile __ USE_INFO_BUFFER
            #pragma multi_compile __ INFO_BUFFER_STAGE
            #pragma multi_compile __ EDGE_MASK
            #include "Assets/Shader/CGIncludes/PortOutline.cginc"
            
            ENDCG
        }
    }
}