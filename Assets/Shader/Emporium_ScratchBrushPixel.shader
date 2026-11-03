Shader "Emporium/ScratchBrushPixel"
{
    Properties
    {
        _Coord ("Coord", Vector) = (0,0,0,0)
        _Radius ("Radius", Float) = 10
        _TexSize ("TexSize", Vector) = (56,56,0,0)
        _EdgeSoftness ("Edge Softness", Float) = 2
        _BrushTex ("Brush Texture (optional)", 2D) = "white" {}
        _UseTexture ("Use Texture", Float) = 0
        _ScratchCount ("Number of Scratches", Float) = 3
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        // Drawing a new mark must never erase an existing mark in this RT.
        Blend One One
        BlendOp Max
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Coord, _TexSize;
            float _Radius, _EdgeSoftness, _UseTexture, _ScratchCount;
            sampler2D _BrushTex;
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                // ScratchInput.DrawPixel submits (0,0),(1,0),(0,1).
                // Expand it to a full-target triangle, not half of the ticket.
                o.uv = vertex.xy * 2;
                o.vertex = UnityObjectToClipPos(float4(o.uv, 0, 1));
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                // Game coordinates start at the top-left; texture UVs start below.
                float2 pixel = floor(float2(i.uv.x, 1 - i.uv.y) * _TexSize.xy) + 0.5;
                float2 delta = pixel - (_Coord.xy + 0.5);
                float radius = max(_Radius, 0.01);
                float amount = saturate((radius - length(delta)) / max(_EdgeSoftness, 0.01));
                float2 brushUV = delta / (2 * radius) + 0.5;
                // Faint parallel grooves retain the coin-scrape appearance without
                // leaving permanently unscratched holes in the completion mask.
                float grooves = lerp(0.7, 1, step(0.25, frac(brushUV.x * max(_ScratchCount, 1))));
                amount *= grooves;
                amount *= lerp(1, tex2D(_BrushTex, brushUV).r, saturate(_UseTexture));
                return amount.xxxx;
            }
            ENDCG
        }
    }
}
