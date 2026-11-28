Shader "Emperor/3D/AnimatedWater"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise", Color) = (0.18, 0.84, 0.88, 1)
        _DeepColor ("Deep Azure", Color) = (0.06, 0.46, 0.74, 1)
        _FoamColor ("Sparkle Foam", Color) = (0.94, 0.99, 1.0, 1)
        _FlowSpeed ("River Flow Speed", Range(0.1, 4.0)) = 1.15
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
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 viewDir : TEXCOORD2;
            };

            fixed4 _ShallowColor;
            fixed4 _DeepColor;
            fixed4 _FoamColor;
            float _FlowSpeed;

            v2f vert(appdata v)
            {
                v2f o;
                float4 p = v.vertex;
                float3 wp = mul(unity_ObjectToWorld, p).xyz;
                float wave = sin(wp.z * 1.4 - _Time.y * _FlowSpeed * 2.2 + wp.x * 0.9) * 0.045;
                p.y += wave;
                o.pos = UnityObjectToClipPos(p);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, p).xyz;
                o.viewDir = normalize(_WorldSpaceCameraPos.xyz - o.worldPos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _FlowSpeed;
                float2 wp = i.worldPos.xz;

                // Dual scrolling harmonic ripple caustic pattern
                float r1 = sin(wp.y * 1.65 - t * 2.6 + sin(wp.x * 1.3 + t * 0.9) * 1.4);
                float r2 = cos(wp.x * 2.1 + wp.y * 1.1 - t * 1.9);
                float caustic = saturate((r1 * 0.5 + r2 * 0.5) * 0.5 + 0.5);

                // Shoreline edge shallowing using mesh UV.x (0..1 across river width)
                float edgeDist = abs(i.uv.x - 0.5) * 2.0;
                float shallowMask = saturate(edgeDist * 1.15 + caustic * 0.25);
                float3 waterCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, shallowMask);

                // Crisp white sunlit shoreline foam + sparkling specular ripples
                float shoreFoam = smoothstep(0.76, 0.95, edgeDist + sin(wp.y * 2.4 - t * 2.2) * 0.07);
                float sparkle = pow(smoothstep(0.68, 0.98, caustic), 4.0) * 0.65;

                float3 col = lerp(waterCol, _FoamColor.rgb, saturate(shoreFoam * 0.72 + sparkle));
                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
}
