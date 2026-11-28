Shader "Emperor/3D/WorldStylized"
{
    Properties
    {
        _Color ("Base Tint", Color) = (1, 1, 1, 1)
        _RimColor ("Rim Sky Accent", Color) = (1, 0.94, 0.78, 1)
        _ShadowColor ("Ambient Shadow Tint", Color) = (0.34, 0.48, 0.68, 1)
        _Gloss ("Gloss Specular", Range(0, 1)) = 0.28
        _WindAmp ("Wind Sway Amplitude", Range(0, 0.4)) = 0.0
        _WindSpeed ("Wind Sway Speed", Range(0, 6)) = 1.8
        _Emissive ("Self Emissive Glow", Range(0, 1.5)) = 0.0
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
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                fixed4 vcolor : COLOR;
            };

            fixed4 _Color;
            fixed4 _RimColor;
            fixed4 _ShadowColor;
            float _Gloss;
            float _WindAmp;
            float _WindSpeed;
            float _Emissive;

            v2f vert(appdata v)
            {
                v2f o;
                float4 localPos = v.vertex;
                float3 worldBase = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                if (_WindAmp > 0.0001)
                {
                    float swayMask = saturate(localPos.y * 0.55);
                    float phase = _Time.y * _WindSpeed + worldBase.x * 0.7 + worldBase.z * 0.5;
                    localPos.x += sin(phase) * _WindAmp * swayMask;
                    localPos.z += cos(phase * 0.85) * _WindAmp * 0.65 * swayMask;
                }
                o.pos = UnityObjectToClipPos(localPos);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, localPos).xyz;
                o.viewDir = normalize(_WorldSpaceCameraPos.xyz - o.worldPos);
                o.vcolor = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                float3 V = normalize(i.viewDir);

                // Warm Kyoto sunlit Pixar/Nintendo 3-point stylized lighting (single shader variant!)
                float3 keyDir = normalize(float3(0.46, 0.80, -0.38));
                float3 fillDir = normalize(float3(-0.62, 0.35, 0.70));
                float ndl = dot(N, keyDir);
                float wrapKey = saturate((ndl + 0.35) / 1.35);
                float ndlFill = saturate(dot(N, fillDir));
                float skyHemi = saturate(N.y * 0.5 + 0.5);

                float3 H = normalize(keyDir + V);
                float spec = pow(saturate(dot(N, H)), 24.0) * _Gloss;
                float rim = pow(1.0 - saturate(dot(N, V)), 2.8) * 0.34;

                // Multiply vertex color if present (default white for standard meshes)
                float3 albedo = _Color.rgb * lerp(float3(1, 1, 1), i.vcolor.rgb, step(0.01, i.vcolor.a));

                float3 shadowTerm = lerp(_ShadowColor.rgb * 0.85, float3(1.06, 1.03, 0.96), wrapKey);
                float3 lit = albedo * (shadowTerm * 0.86 + float3(0.18, 0.22, 0.28) * ndlFill + float3(0.16, 0.20, 0.26) * skyHemi);
                lit += _RimColor.rgb * rim + float3(1.0, 0.98, 0.92) * spec * 0.55;
                lit += albedo * _Emissive;

                return fixed4(saturate(lit), 1.0);
            }
            ENDCG
        }
    }
}
