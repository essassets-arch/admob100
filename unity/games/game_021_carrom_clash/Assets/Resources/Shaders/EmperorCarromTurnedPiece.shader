Shader "Emperor/CarromTurnedPiece"
{
    Properties
    {
        _MainTex ("Piece Cap Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _SpecBoost ("Acrylic Gloss", Range(0, 1)) = 0.42
        _PowerGlow ("Power Shot Glow", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        LOD 100
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "TurnedPieceForward"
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
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _SpecBoost;
                half _PowerGlow;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * _Color;
                if (tex.a < 0.01) discard;

                // Dome normal in cap UV space for realistic top-left studio lamp highlight & rim bevel!
                float2 d = (IN.uv - 0.5) * 2.0;
                float r2 = dot(d, d);
                float r = sqrt(max(r2, 0.0001));

                // Subtle lathe-turned concentric micro-groove ripple
                half groove = sin(r * 28.0) * 0.025 * smoothstep(0.15, 0.85, r);
                float nz = sqrt(saturate(1.0 - r2 * 0.42));
                float3 domeN = normalize(float3(d.x * 0.48, d.y * 0.48, nz));

                // Top-left warm studio key light + bottom-right subtle warm wood bounce
                float3 keyDir = normalize(float3(-0.46, 0.54, 0.70));
                float3 viewDir = float3(0.0, 0.0, 1.0);
                float3 halfV = normalize(keyDir + viewDir);

                half diff = saturate(dot(domeN, keyDir));
                half spec = pow(saturate(dot(domeN, halfV)), 26.0) * _SpecBoost;
                half rim = pow(saturate(r), 4.0) * smoothstep(1.0, 0.82, r) * 0.16;

                half3 col = tex.rgb * (0.86 + diff * 0.22 + groove);
                col += half3(1.0, 0.97, 0.91) * (spec + rim);

                // Blazing golden rim charge when Power Shot is armed on the Striker
                if (_PowerGlow > 0.01)
                {
                    half glowRing = smoothstep(0.62, 0.96, r) * _PowerGlow;
                    col += half3(1.0, 0.78, 0.18) * glowRing * 0.75;
                }

                return half4(col, tex.a);
            }
            ENDHLSL
        }
    }
    FallBack "Sprites/Default"
}
