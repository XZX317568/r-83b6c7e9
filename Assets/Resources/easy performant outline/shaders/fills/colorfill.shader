Shader "Hidden/EPO/Fill/Basic/Color fill" {
	Properties {
		_PublicColor ("Color", Vector) = (1,0,0,0.2)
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
            #include "Assets/Shader/CGIncludes/PortOutlineFill.cginc"
            
            ENDCG
        }
    }
}