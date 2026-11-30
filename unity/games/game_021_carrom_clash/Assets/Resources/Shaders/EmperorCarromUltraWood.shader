Shader "Emperor/CarromUltraWood"
{
    Properties
    {
        _MainTex ("Board Texture", 2D) = "white" {}
        _Color ("Legacy Tint", Color) = (1,1,1,1)
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _GlossStrength ("Lacquer Specular", Range(0, 1)) = 0.24
        _LampWarmth ("Overhead Lamp Warmth", Range(0, 1)) = 0.22
        _PowderAmount ("Boric Powder Coverage", Range(0, 1)) = 0.0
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
            Name "UltraWoodForward"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 posWS : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _BaseColor;
            half _GlossStrength;
            half _LampWarmth;
            half _PowderAmount;

            half hash21(float2 p)
            {
                p = frac(p * float2(234.34, 435.345));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.posWS = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 tex = tex2D(_MainTex, IN.uv) * _BaseColor * _Color;

                float2 centered = (IN.uv - 0.5) * 2.0;
                float distFromCenter = length(centered);
                float maxAxis = max(abs(centered.x), abs(centered.y));
                half inPlayfield = smoothstep(0.84, 0.78, maxAxis);

                // 1. Warm Overhead Club Pendant Lamp Falloff
                half lampFalloff = saturate(1.08 - distFromCenter * 0.24);
                half3 warmTint = lerp(half3(0.95, 0.96, 1.0), half3(1.05, 1.01, 0.94), lampFalloff * _LampWarmth + 0.35);
                half3 col = tex.rgb * warmTint * lerp(0.88, 1.06, lampFalloff);

                // 2. Subtle Varnished Plywood & Rosewood Frame Specular Sheen
                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - IN.posWS);
                float3 lampPos = float3(-1.8, 11.0, 2.2);
                float3 lightDir = normalize(lampPos - IN.posWS);
                float3 halfVec = normalize(lightDir + viewDir);
                half grainWave = sin(IN.uv.y * 420.0 + sin(IN.uv.x * 38.0) * 2.0) * 0.018;
                float3 normalWS = normalize(float3(grainWave * 0.4, 1.0, grainWave));
                half ndoth = saturate(dot(normalWS, halfVec));
                half specPower = lerp(22.0, 48.0, inPlayfield);
                half spec = pow(max(ndoth, 0.0001), specPower) * _GlossStrength * lerp(1.35, 0.78, inPlayfield);

                half frameEdge = smoothstep(0.79, 0.82, maxAxis) * smoothstep(0.99, 0.90, maxAxis);
                col += half3(1.0, 0.94, 0.82) * (spec + frameEdge * 0.045);

                // 3. Dynamic Live Boric Acid Powder Coating
                if (_PowderAmount > 0.005)
                {
                    float2 pUv = IN.uv * 95.0;
                    half fineNoise = hash21(floor(pUv));
                    half medNoise = hash21(floor(IN.uv * 28.0));
                    half swirlRing = 0.5 + 0.5 * sin(distFromCenter * 18.0 + medNoise * 3.2);
                    half radialMask = saturate(1.08 - distFromCenter * 0.62) * inPlayfield;
                    half dustMask = saturate((0.36 + fineNoise * 0.38 + swirlRing * 0.26) * radialMask * _PowderAmount);

                    half3 powderCol = half3(0.97, 0.96, 0.93);
                    col = lerp(col, powderCol, dustMask * 0.30);
                    half sparkle = step(0.965, fineNoise) * radialMask * _PowderAmount * 0.22;
                    col += half3(1.0, 0.99, 0.96) * sparkle;
                }

                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
    FallBack "Sprites/Default"
}
