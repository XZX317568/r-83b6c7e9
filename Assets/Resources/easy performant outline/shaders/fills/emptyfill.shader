Shader "Hidden/EPO/Fill/Utils/Empty fill" {
	Properties {
	}
    // Reconstructed against EPOOutline.OutlineEffect and BlitUtility's retained contract.
    SubShader
    {
        Cull [_Cull] ZTest [_ZTest] ZWrite Off ColorMask 0
        Stencil { Ref [_FillRef] Comp Equal Pass Zero }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex EPOVert
            #pragma fragment EPOMaskFrag
            #pragma multi_compile_instancing
            #pragma multi_compile __ USE_CUTOUT
            #pragma multi_compile __ TEXARRAY_CUTOUT
            #pragma multi_compile __ BACK_OBSTACLE_RENDERING BACK_MASKING_RENDERING
            #include "Assets/Shader/CGIncludes/PortOutline.cginc"
            
            ENDCG
        }
    }
}