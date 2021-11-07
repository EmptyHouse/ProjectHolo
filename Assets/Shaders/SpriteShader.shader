Shader "Custom/SpriteShader"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _SwapTex("ColorData", 2D) = "transparent" {}
        _Color("Tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        // No culling or depth
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
            };

            sampler2D _MainTex;
            sampler2D _SwapTex;
            sampler2D _AlphaTex;
            float _AlphaSplitEnabled;
            float4 _MainTex_ST;
            fixed4 _Color;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 SampleSpriteTexture(float2 uv)
            {
                fixed4 color = tex2D(_MainTex, uv);
                if (_AlphaSplitEnabled)
                    color.a = tex2D(_AlphaTex, uv).r;
                return color;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 col = SampleSpriteTexture(IN.uv);
                fixed4 swapCol = tex2D(_SwapTex, float2(col.r, col.g));
                //fixed4 final = lerp(col, swapCol, swapCol.a);
                fixed4 final = col;// Removing until we add the color swap logic
                final *= _Color;
                final.a = col.a;
                return final;
            }
            ENDCG
        }
    }
}
