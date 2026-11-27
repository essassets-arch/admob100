Shader "Emperor/UI/StudioGradientCard"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TopColor ("Top Gradient Color", Color) = (1,1,1,1)
        _BottomColor ("Bottom Gradient Color", Color) = (0.94,0.96,0.99,1)
        _BorderColor ("Border Color", Color) = (0.88,0.91,0.95,1)
        _LipColor ("Bottom 3D Lip Color", Color) = (0.11,0.28,0.72,1)
        _Radius ("Corner Radius (UV 0..0.5)", Range(0, 0.5)) = 0.08
        _Aspect ("Rect Aspect (W/H)", Float) = 1.0
        _BorderWidth ("Border Thickness", Range(0, 0.06)) = 0.012
        _LipHeight ("Bottom Bevel Lip Height", Range(0, 0.25)) = 0.0
        _Specular ("Top Specular Sheen", Range(0, 0.6)) = 0.18
        _SheenSpeed ("Animated Gloss Sweep Speed", Range(0, 2.0)) = 0.0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 uv       : TEXCOORD0;
                float4 worldPos : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TopColor;
            fixed4 _BottomColor;
            fixed4 _BorderColor;
            fixed4 _LipColor;
            float _Radius;
            float _Aspect;
            float _BorderWidth;
            float _LipHeight;
            float _Specular;
            float _SheenSpeed;
            float4 _ClipRect;

            float sdRoundedBox(float2 p, float2 b, float r)
            {
                float2 q = abs(p) - b + r;
                return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - r;
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPos = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * float2(_Aspect, 1.0);
                float2 halfExt = float2(_Aspect * 0.5, 0.5);
                float r = min(_Radius, min(halfExt.x, halfExt.y));
                float d = sdRoundedBox(p, halfExt, r);

                float aa = max(0.0005, fwidth(d) * 1.25);
                float mask = 1.0 - smoothstep(-aa, aa, d);
                if (mask <= 0.001) discard;

                // Vertical Apple Arcade surface gradient
                fixed4 grad = lerp(_BottomColor, _TopColor, saturate(i.uv.y));

                // Physical 3D bottom bevel lip (Royal Match / Clash Royale button depth)
                if (_LipHeight > 0.001)
                {
                    float lipAa = max(0.0018, fwidth(i.uv.y) * 1.5);
                    float lipBlend = 1.0 - smoothstep(_LipHeight - lipAa, _LipHeight + lipAa, i.uv.y);
                    grad.rgb = lerp(grad.rgb, _LipColor.rgb, lipBlend);
                }

                // Soft glossy top-edge specular rim
                float topRim = smoothstep(0.84, 0.99, i.uv.y) * _Specular;
                grad.rgb += topRim;

                // Optional animated diagonal sheen sweep on hero CTA buttons
                if (_SheenSpeed > 0.01)
                {
                    float phase = frac(_Time.y * _SheenSpeed * 0.25) * 3.4 - 0.7;
                    float diag = i.uv.x * 0.8 + i.uv.y * 0.35;
                    float band = smoothstep(0.14, 0.0, abs(diag - phase)) * 0.24;
                    grad.rgb += band;
                }

                // Crisp anti-aliased hairline border inside outer edge
                if (_BorderWidth > 0.0005)
                {
                    float borderFactor = smoothstep(-_BorderWidth - aa, -_BorderWidth + aa, d);
                    grad.rgb = lerp(grad.rgb, _BorderColor.rgb, borderFactor * _BorderColor.a);
                }

                fixed4 col = grad * i.color;
                col.a *= mask;

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPos.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a - 0.001);
                #endif

                return col;
            }
            ENDCG
        }
    }
}
