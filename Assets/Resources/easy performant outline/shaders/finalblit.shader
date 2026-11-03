Shader "Hidden/FinalBlit" {
	Properties {
	}
    // Reconstructed against EPOOutline.OutlineEffect and BlitUtility's retained contract.
    SubShader
    {
        Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Stencil { Ref [_OutlineRef] Comp [_Comparison] Pass [_Operation] ReadMask [_ReadMask] }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex EPOBoundsVert
            #pragma fragment EPOFinalFrag
            #pragma multi_compile_instancing
            #pragma multi_compile __ USE_INFO_BUFFER
            #pragma multi_compile __ INFO_BUFFER_STAGE
            #include "Assets/Shader/CGIncludes/PortOutline.cginc"
            
            ENDCG
        }
    }
}