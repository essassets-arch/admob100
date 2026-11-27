Shader "Emperor/3D/StudioTurntableLit"
{
    Properties
    {
        _Color ("Base Color", Color) = (0.22, 0.45, 0.95, 1)
        _RimColor ("Rim Accent Color", Color) = (1, 0.86, 0.45, 1)
        _Gloss ("Gloss Specular", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
            };

            fixed4 _Color;
            fixed4 _RimColor;
            float _Gloss;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewDir = normalize(_WorldSpaceCameraPos.xyz - worldPos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                float3 V = normalize(i.viewDir);

                // Studio 3-point Apple Arcade ceramic lighting (zero multi_compile variant bloat!)
                float3 keyDir = normalize(float3(0.45, 0.78, -0.44));
                float3 fillDir = normalize(float3(-0.60, 0.25, -0.75));
                float ndlKey = saturate(dot(N, keyDir));
                float ndlFill = saturate(dot(N, fillDir));
                float hemi = saturate(N.y * 0.5 + 0.5);

                float3 H = normalize(keyDir + V);
                float spec = pow(saturate(dot(N, H)), 28.0) * _Gloss;
                float rim = pow(1.0 - saturate(dot(N, V)), 2.6) * 0.42;

                float3 lit = _Color.rgb * (0.44 + 0.52 * ndlKey + 0.16 * ndlFill + 0.14 * hemi);
                lit += _RimColor.rgb * rim + float3(1.0, 0.99, 0.96) * spec * 0.45;
                return fixed4(saturate(lit), 1.0);
            }
            ENDCG
        }
    }
}
