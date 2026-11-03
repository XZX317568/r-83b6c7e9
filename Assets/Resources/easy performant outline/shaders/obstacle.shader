Shader "Hidden/Obstacle" {
	Properties {
	}
    // Reconstructed against EPOOutline.OutlineEffect and BlitUtility's retained contract.
    SubShader
    {
        Cull [_Cull] ZTest [_ZTest] ZWrite Off
        
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex EPOVert
            #pragma fragment EPOOutlineFrag
            #pragma multi_compile_instancing

            #include "Assets/Shader/CGIncludes/PortOutline.cginc"
            
            ENDCG
        }
    }
}