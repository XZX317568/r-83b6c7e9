Shader "Hidden/ClearStencil" {
	Properties {
	}
    // Reconstructed against EPOOutline.OutlineEffect and BlitUtility's retained contract.
    SubShader
    {
        Cull Off ZTest Always ZWrite Off ColorMask 0
        Stencil { Ref 0 Comp Always Pass Zero }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex EPOBoundsVert
            #pragma fragment EPOMaskFrag
            #pragma multi_compile_instancing

            #include "Assets/Shader/CGIncludes/PortOutline.cginc"
            
            ENDCG
        }
    }
}