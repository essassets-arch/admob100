Shader "Emperor/UI/TactileButton"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TopColor ("Top Gradient", Color) = (0.23,0.51,0.96,1)
        _BottomColor ("Bottom Gradient", Color) = (0.145,0.388,0.922,1)
        _LipColor ("3D Bottom Bevel Lip", Color) = (0.10,0.24,0.68,1)
        _CornerRadius ("Corner Radius", Range(0, 0.5)) = 0.22
        _Aspect ("Width / Height Aspect", Float) = 4.2
        _LipHeight ("Bevel Lip Height (UV)", Range(0, 0.25)) = 0.11
        _SheenStrength ("Animated Gloss Sheen", Range(0, 0.6)) = 0.22
        _SheenSpeed ("Sheen Cycle Speed", Float) = 0.35

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 worldPosition : TEXCOORD1; };

            sampler2D _MainTex;
            fixed4 _Color, _TopColor, _BottomColor, _LipColor;
            float _CornerRadius, _Aspect, _LipHeight, _SheenStrength, _SheenSpeed;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            float roundedBoxSDF(float2 p, float2 b, float r)
            {
                float2 q = abs(p) - b + r;
                return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - r;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 halfSize = float2(_Aspect * 0.5, 0.5);
                float2 p = (i.uv - 0.5) * float2(_Aspect, 1.0);
                float r = min(_CornerRadius, min(halfSize.x, halfSize.y));
                float dOuter = roundedBoxSDF(p, halfSize, r);

                // Face sits slightly above bottom bevel lip for real Royal Match 3D thickness!
                float2 faceHalf = float2(_Aspect * 0.5, (1.0 - _LipHeight) * 0.5);
                float2 pFace = float2((i.uv.x - 0.5) * _Aspect, (i.uv.y - (0.5 + _LipHeight * 0.5)));
                float dFace = roundedBoxSDF(pFace, faceHalf, min(r, faceHalf.y));

                float aa = max(0.003, fwidth(dOuter));
                float outerAlpha = 1.0 - smoothstep(-aa, aa, dOuter);
                float faceMask = 1.0 - smoothstep(-aa, aa, dFace);

                float faceY = saturate((i.uv.y - _LipHeight) / max(0.01, 1.0 - _LipHeight));
                fixed3 faceCol = lerp(_BottomColor.rgb, _TopColor.rgb, faceY);

                // Top specular rim highlight (Apple Arcade candy-gloss edge)
                float topRim = smoothstep(0.84, 0.96, faceY) * 0.28;
                faceCol = saturate(faceCol + topRim);

                // Animated diagonal glossy sheen sweep every few seconds
                if (_SheenStrength > 0.001)
                {
                    float phase = frac(_Time.y * _SheenSpeed);
                    float diag = i.uv.x * 0.78 - i.uv.y * 0.22;
                    float sweepCenter = phase * 2.8 - 0.4;
                    float band = exp(-pow((diag - sweepCenter) * 14.0, 2.0));
                    faceCol = saturate(faceCol + band * _SheenStrength);
                }

                fixed3 finalRgb = lerp(_LipColor.rgb, faceCol, faceMask) * i.color.rgb;
                fixed finalA = outerAlpha * i.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                finalA *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                clip(finalA - 0.002);
                return fixed4(finalRgb, finalA);
            }
            ENDCG
        }
    }
}
