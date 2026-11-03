Shader "Hidden/TransparentBlit" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
	}
    // Reconstructed against EPOOutline.OutlineEffect and BlitUtility's retained contract.
    SubShader
    {
        Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex EPOVert
            #pragma fragment EPOTextureFrag
            #pragma multi_compile_instancing

            #include "Assets/Shader/CGIncludes/PortOutline.cginc"
            float4 EPOTextureFrag(EPOVaryings i) : SV_Target { return tex2D(_MainTex, i.uv); }
            ENDCG
        }
    }
}