Shader "Emperor/CarromBevelSideLit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.5
        _Glossiness ("Glossiness", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100
        Cull Back
        ZWrite On
        ZTest LEqual
        Blend Off

        Pass
        {
            Name "BevelSideForward"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 posWS : TEXCOORD1;
            };

            fixed4 _Color;
            fixed4 _BaseColor;
            half _Smoothness;
            half _Glossiness;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normalWS = UnityObjectToWorldNormal(v.normal);
                o.posWS = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float3 n = normalize(IN.normalWS);
                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - IN.posWS);
                float3 keyDir = normalize(float3(-0.34, 0.86, 0.38));
                float3 halfV = normalize(keyDir + viewDir);

                half ndotl = saturate(dot(n, keyDir));
                half hemi = n.y * 0.5 + 0.5;
                half3 ambient = lerp(half3(0.24, 0.28, 0.38), half3(0.52, 0.50, 0.46), hemi);

                half smooth = max(_Smoothness, _Glossiness);
                half specPow = lerp(12.0, 64.0, smooth);
                half spec = pow(max(saturate(dot(n, halfV)), 0.0001), specPow) * smooth * 0.55;

                half3 baseRgb = _Color.rgb;
                half3 col = baseRgb * (ambient + half3(1.0, 0.96, 0.90) * ndotl * 0.82) + half3(1.0, 0.95, 0.86) * spec;
                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
    FallBack "Sprites/Default"
}
