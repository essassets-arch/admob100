Shader "Emperor/UI/RadialAuraRays"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Ray Tint", Color) = (0.98, 0.78, 0.22, 0.55)
        _RayCount ("Ray Count", Float) = 14.0
        _SpinSpeed ("Spin Speed", Float) = 0.38
        _InnerGlow ("Core Glow Strength", Range(0, 1.5)) = 0.85
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            fixed4 _Color;
            float _RayCount;
            float _SpinSpeed;
            float _InnerGlow;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2.0;
                float r = length(p);
                if (r >= 1.0) discard;

                float angle = atan2(p.y, p.x) + _Time.y * _SpinSpeed;
                float rays = pow(0.5 + 0.5 * sin(angle * _RayCount), 2.5);
                float radialFalloff = pow(1.0 - r, 1.8);
                float core = exp(-r * r * 5.2) * _InnerGlow;
                float alpha = saturate((rays * 0.65 + core) * radialFalloff);

                fixed4 col = i.color;
                col.a *= alpha;
                return col;
            }
            ENDCG
        }
    }
}
