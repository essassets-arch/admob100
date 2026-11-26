Shader "Emperor/UI/GradientCard"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TopColor ("Top Color", Color) = (1,1,1,1)
        _BottomColor ("Bottom Color", Color) = (0.94,0.96,0.99,1)
        _BorderColor ("Border Color", Color) = (0.86,0.90,0.95,1)
        _CornerRadius ("Corner Radius (UV)", Range(0, 0.5)) = 0.08
        _Aspect ("Width / Height Aspect", Float) = 1.0
        _BorderWidth ("Border Width (UV)", Range(0, 0.08)) = 0.008
        _TopSheen ("Top Specular Sheen", Range(0, 0.5)) = 0.16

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
            fixed4 _Color, _TopColor, _BottomColor, _BorderColor;
            float _CornerRadius, _Aspect, _BorderWidth, _TopSheen;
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
                float d = roundedBoxSDF(p, halfSize, r);

                float aa = max(0.0025, fwidth(d));
                float shapeAlpha = 1.0 - smoothstep(-aa, aa, d);
                float borderMask = smoothstep(-_BorderWidth - aa, -_BorderWidth + aa, d);

                fixed4 grad = lerp(_BottomColor, _TopColor, saturate(i.uv.y));
                // Crisp subtle glossy highlight along upper 18% of card
                float sheen = smoothstep(0.76, 1.0, i.uv.y) * _TopSheen;
                grad.rgb = saturate(grad.rgb + sheen);

                fixed4 col = lerp(grad, _BorderColor, borderMask * _BorderColor.a);
                col.rgb *= i.color.rgb;
                col.a = shapeAlpha * grad.a * i.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                clip(col.a - 0.002);
                return col;
            }
            ENDCG
        }
    }
}
