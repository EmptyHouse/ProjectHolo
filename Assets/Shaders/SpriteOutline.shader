Shader "Custom/SpriteOutline"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _OutlineColor ("OutlineColor", Color) = (1, 1, 1, 1)
        _Thickness ("Thickness", float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" } 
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
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            uniform float4 _MainTex_TexelSize;
            float4 _OutlineColor;
            float _Thickness;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                const fixed4 col = tex2D(_MainTex, i.uv);
                float2 OffsetHor = float2(_Thickness * _MainTex_TexelSize.x, 0);
                float2 OffsetVert = float2(0, _Thickness * _MainTex_TexelSize.y);
                const fixed4 colOffsetLeft = tex2D(_MainTex, i.uv - OffsetHor);
                const fixed4 colOffsetRight = tex2D(_MainTex, i.uv + OffsetHor);
                const fixed4 colOffsetUp = tex2D(_MainTex, i.uv + OffsetVert);
                const fixed4 colOffsetDown = tex2D(_MainTex, i.uv - OffsetVert);
                const fixed4 colTotal = colOffsetLeft + colOffsetDown + colOffsetRight + colOffsetUp;
                
                return (clamp(colTotal.a, 0, 1) - col.a) * _OutlineColor;
            }
            ENDCG
        }
    }
}
