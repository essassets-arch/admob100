Shader "Emperor/CarromUltraWood"
{
    Properties
    {
        _MainTex ("Board Texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _GlossStrength ("Lacquer Specular", Range(0, 1)) = 0.24
        _LampWarmth ("Overhead Lamp Warmth", Range(0, 1)) = 0.22
        _PowderAmount ("Boric Powder Coverage", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        LOD 100
        Cull Back
        ZWrite On
        ZTest LEqual
        Blend Off

        Pass
        {
            Name "UltraWoodForward"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 posWS : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _BaseColor;
                half _GlossStrength;
                half _LampWarmth;
                half _PowderAmount;
            CBUFFER_END

            // Lightweight deterministic value noise for fine boric powder dust & wood micro-grain
            half hash21(float2 p)
            {
                p = frac(p * float2(234.34, 435.345));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.posWS = posInputs.positionWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * _BaseColor;

                // Normalized board coordinates [-1, 1]
                float2 centered = (IN.uv - 0.5) * 2.0;
                float distFromCenter = length(centered);
                float maxAxis = max(abs(centered.x), abs(centered.y));
                half inPlayfield = smoothstep(0.84, 0.78, maxAxis);

                // 1. Warm Overhead Club Pendant Lamp Falloff (Natural tournament club lighting!)
                half lampFalloff = saturate(1.08 - distFromCenter * 0.24);
                half3 warmTint = lerp(half3(0.95, 0.96, 1.0), half3(1.05, 1.01, 0.94), lampFalloff * _LampWarmth + 0.35);
                half3 col = tex.rgb * warmTint * lerp(0.88, 1.06, lampFalloff);

                // 2. Subtle Varnished Plywood & Rosewood Frame Specular Sheen
                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - IN.posWS);
                float3 lampPos = float3(-1.8, 11.0, 2.2);
                float3 lightDir = normalize(lampPos - IN.posWS);
                float3 halfVec = normalize(lightDir + viewDir);
                // Micro wood-pore normal perturbation along horizontal birch grain
                half grainWave = sin(IN.uv.y * 420.0 + sin(IN.uv.x * 38.0) * 2.0) * 0.018;
                float3 normalWS = normalize(float3(grainWave * 0.4, 1.0, grainWave));
                half ndoth = saturate(dot(normalWS, halfVec));
                half specPower = lerp(22.0, 48.0, inPlayfield);
                half spec = pow(ndoth, specPower) * _GlossStrength * lerp(1.35, 0.78, inPlayfield);

                // Frame bevel edge highlight around rosewood border
                half frameEdge = smoothstep(0.79, 0.82, maxAxis) * smoothstep(0.99, 0.90, maxAxis);
                col += half3(1.0, 0.94, 0.82) * (spec + frameEdge * 0.045);

                // 3. Dynamic Live Boric Acid Powder Coating (Silky matte pearl dust across playfield!)
                if (_PowderAmount > 0.005)
                {
                    float2 pUv = IN.uv * 95.0;
                    half fineNoise = hash21(floor(pUv));
                    half medNoise = hash21(floor(IN.uv * 28.0));
                    half swirlRing = 0.5 + 0.5 * sin(distFromCenter * 18.0 + medNoise * 3.2);
                    // Concentrated gently across playing bed, fading before pockets & outer wooden frame
                    half radialMask = saturate(1.08 - distFromCenter * 0.62) * inPlayfield;
                    half dustMask = saturate((0.36 + fineNoise * 0.38 + swirlRing * 0.26) * radialMask * _PowderAmount);

                    // Silky ivory-white matte powder film + micro-sparkle chalk motes
                    half3 powderCol = half3(0.97, 0.96, 0.93);
                    col = lerp(col, powderCol, dustMask * 0.30);
                    half sparkle = step(0.965, fineNoise) * radialMask * _PowderAmount * 0.22;
                    col += half3(1.0, 0.99, 0.96) * sparkle;
                }

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
