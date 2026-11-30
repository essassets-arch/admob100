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

                half groove = sin(r * 28.0) * 0.025 * smoothstep(0.15, 0.85, r);
                float nz = sqrt(saturate(1.0 - r2 * 0.42));
                float3 domeN = normalize(float3(d.x * 0.48, d.y * 0.48, nz));

                float3 keyDir = normalize(float3(-0.46, 0.54, 0.70));
                float3 viewDir = float3(0.0, 0.0, 1.0);
                float3 halfV = normalize(keyDir + viewDir);

                half diff = saturate(dot(domeN, keyDir));
                half spec = pow(max(saturate(dot(domeN, halfV)), 0.0001), 26.0) * _SpecBoost;
                half rim = pow(max(saturate(r), 0.0001), 4.0) * smoothstep(1.0, 0.82, r) * 0.16;

                half3 col = tex.rgb * (0.86 + diff * 0.22 + groove);
                col += half3(1.0, 0.97, 0.91) * (spec + rim);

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
