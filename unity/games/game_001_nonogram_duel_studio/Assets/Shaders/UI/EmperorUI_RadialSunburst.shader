Shader "Emperor/UI/RadialSunburst"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Ray Color", Color) = (0.98,0.78,0.22,0.32)
        _RayCount ("Ray Count", Float) = 12.0
        _SpinSpeed ("Spin Speed", Float) = 0.28
        _InnerGlow ("Center Glow Strength", Range(0, 1)) = 0.55

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            fixed4 _Color;
            float _RayCount, _SpinSpeed, _InnerGlow;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv - 0.5;
                float dist = length(p) * 2.0;
                float angle = atan2(p.y, p.x) + _Time.y * _SpinSpeed;
                float rays = 0.5 + 0.5 * sin(angle * _RayCount);
                rays = pow(rays, 1.8);
                float radialFade = saturate(1.0 - smoothstep(0.12, 1.0, dist));
                float centerGlow = saturate(1.0 - smoothstep(0.0, 0.65, dist)) * _InnerGlow;
                float alpha = saturate((rays * 0.72 + centerGlow) * radialFade) * i.color.a;
                return fixed4(i.color.rgb, alpha);
            }
            ENDCG
        }
    }
}
