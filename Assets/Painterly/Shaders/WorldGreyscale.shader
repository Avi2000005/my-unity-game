Shader "Hidden/Echoes/WorldGreyscale"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Saturation ("Saturation", Range(0, 1)) = 0.0
        _Contrast ("Contrast Boost", Range(0.8, 1.5)) = 1.05
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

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

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            sampler2D _MainTex;
            float _Saturation;
            float _Contrast;

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                
                // Photometric luminance weights
                float grey = dot(col.rgb, float3(0.299, 0.587, 0.114));
                
                // Cold tinted bleak monochrome tone for frozen stolen-color forest
                fixed3 monochrome = fixed3(grey * 0.92, grey * 0.96, grey * 1.05);
                monochrome = saturate(((monochrome - 0.5) * _Contrast) + 0.5);

                fixed3 result = lerp(monochrome, col.rgb, _Saturation);
                return fixed4(result, col.a);
            }
            ENDCG
        }
    }
}
