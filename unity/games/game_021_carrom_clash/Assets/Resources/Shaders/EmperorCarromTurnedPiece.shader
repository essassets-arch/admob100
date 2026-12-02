Shader "Emperor/CarromTurnedPiece"
{
    Properties
    {
        _MainTex ("Piece Cap Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _SpecBoost ("Satin Finish", Range(0, 1)) = 0.24
        _MotionShine ("Active Motion Shine", Range(0, 1)) = 0.0
        _PowerGlow ("Power Shot Glow", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "TurnedPieceForward"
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
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            half _SpecBoost;
            half _MotionShine;
            half _PowerGlow;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 tex = tex2D(_MainTex, IN.uv) * _Color;
                clip(tex.a - 0.01);

                float2 d = (IN.uv - 0.5) * 2.0;
                float r2 = dot(d, d);
                float r = sqrt(max(r2, 0.0001));

                // Subtle lathe-turned concentric micro-grooves
                half groove = sin(r * 30.0) * 0.022 * smoothstep(0.14, 0.86, r);
                float nz = sqrt(saturate(1.0 - r2 * 0.50));
                float3 domeN = normalize(float3(d.x * 0.52, d.y * 0.52, nz));

                // Warm overhead studio softbox key + subtle edge fill
                float3 keyDir = normalize(float3(-0.42, 0.56, 0.72));
                float3 fillDir = normalize(float3(0.56, -0.44, 0.70));
                float3 viewDir = float3(0.0, 0.0, 1.0);
                float3 halfKey = normalize(keyDir + viewDir);
                float3 halfFill = normalize(fillDir + viewDir);

                half diff = saturate(dot(domeN, keyDir));
                // Calm matte-satin resting finish (NEVER over-bright when stationary!)
                half satinRest = pow(max(saturate(dot(domeN, halfKey)), 0.0001), 20.0) * (0.14 * _SpecBoost);
                half restRim = pow(saturate(1.0 - nz), 3.0) * smoothstep(1.0, 0.76, r) * 0.14;

                // Dynamic shine activates ONLY while this coin or striker is actively sliding/playing (_MotionShine > 0)!
                half m = saturate(_MotionShine);
                half activeGloss = pow(max(saturate(dot(domeN, halfKey)), 0.0001), 72.0) * (0.78 * m);
                half activeFill = pow(max(saturate(dot(domeN, halfFill)), 0.0001), 42.0) * (0.28 * m);
                float sweepPhase = sin(_Time.y * 5.2) * 0.35;
                float bandCoord = d.x * 0.64 - d.y * 0.76 + sweepPhase;
                half lampSweep = smoothstep(0.26, 0.0, abs(bandCoord)) * smoothstep(0.94, 0.25, r) * (0.34 * m);
                half motionRim = pow(saturate(1.0 - nz), 2.5) * smoothstep(1.0, 0.70, r) * (0.26 * m);

                half3 col = tex.rgb * (0.86 + diff * 0.20 + groove);
                col += half3(1.0, 0.98, 0.94) * (satinRest + activeGloss + lampSweep);
                col += half3(0.88, 0.94, 1.0) * (restRim * 0.45 + activeFill + motionRim * 0.55);

                if (_PowerGlow > 0.01)
                {
                    half glowRing = smoothstep(0.62, 0.96, r) * _PowerGlow;
                    col += half3(1.0, 0.78, 0.18) * glowRing * 0.75;
                }

                return fixed4(saturate(col), tex.a);
            }
            ENDCG
        }
    }
    FallBack "Sprites/Default"
}
