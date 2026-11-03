Shader "Hidden/Edge dilate" {
	Properties {
	}
    // Reconstructed against EPOOutline.OutlineEffect and BlitUtility's retained contract.
    SubShader
    {
        Cull [_Cull] ZTest [_ZTest] ZWrite Off
        Stencil { Ref [_OutlineRef] Comp NotEqual Pass Replace }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex EPOBoundsVert
            #pragma fragment EPOOutlineFrag
            #pragma multi_compile_instancing
            #pragma multi_compile __ USE_CUTOUT
            #pragma multi_compile __ TEXARRAY_CUTOUT
            #pragma multi_compile __ BACK_OBSTACLE_RENDERING BACK_MASKING_RENDERING
            #include "Assets/Shader/CGIncludes/PortOutline.cginc"
            
            ENDCG
        }
    }
}