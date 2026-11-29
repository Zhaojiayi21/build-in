Shader "Demo/Backdrop"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.035, 0.070, 0.105, 1)
        _BottomColor ("Bottom", Color) = (0.010, 0.015, 0.023, 1)
        _GlowColor ("Glow", Color) = (0.20, 0.42, 0.55, 1)
        _GlowStrength ("Glow Strength", Range(0, 2)) = 0.65
        _Vignette ("Vignette", Range(0, 2)) = 0.55
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Opaque" "PreviewType" = "Plane" }
        Cull Off
        ZWrite Off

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
            };

            fixed4 _TopColor;
            fixed4 _BottomColor;
            fixed4 _GlowColor;
            float _GlowStrength;
            float _Vignette;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 col = lerp(_BottomColor.rgb, _TopColor.rgb, saturate(i.uv.y));
                float2 c = i.uv - float2(0.5, 0.58);
                float2 d = c * float2(1.30, 1.85);
                float glow = exp(-dot(d, d) * 7.5);
                col += _GlowColor.rgb * glow * _GlowStrength;

                float2 v = i.uv - 0.5;
                float vig = saturate(1.0 - dot(v, v) * _Vignette * 2.2);
                col *= lerp(0.62, 1.0, vig);
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
