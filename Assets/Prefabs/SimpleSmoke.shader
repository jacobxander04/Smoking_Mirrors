Shader "Custom/SimpleSmoke"
{
    Properties
    {
        _MaskTex ("Mask", 2D) = "white" {}
        _Color ("Smoke Color", Color) = (0.55, 0.55, 0.55, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.9
        _NoiseScale ("Noise Scale", Float) = 2.5
        _Speed ("Drift Speed", Float) = 0.15
        _Aspect ("Aspect", Float) = 1.7778
    }
    SubShader
    {
        Tags { "Queue"="Transparent+100" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MaskTex;
            fixed4 _Color;
            float _Opacity;
            float _NoiseScale;
            float _Speed;
            float _Aspect;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float hash (float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise (float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                            lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            float fbm (float2 p)
            {
                float s = 0.0;
                float a = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    s += a * noise(p);
                    p *= 2.0;
                    a *= 0.5;
                }
                return s / 0.9375;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float m = tex2D(_MaskTex, i.uv).r;
                float t = _Time.y * _Speed;
                float2 p = float2(i.uv.x * _Aspect, i.uv.y) * _NoiseScale;

                // two layers drifting left to right at different speeds
                float n = fbm(p - float2(t, 0.0)) * 0.6 + fbm(p * 1.7 - float2(t * 1.6, t * 0.2)) * 0.4;
                n = saturate((n - 0.5) * 2.4 + 0.5);

                // noise breaks up the edges so cleared areas look puffy, not cut out
                float edge = m + (n - 0.5) * 0.7 * saturate(m * 3.0);
                float a = smoothstep(0.15, 0.75, edge) * (0.55 + 0.45 * n) * _Opacity;
                fixed3 col = _Color.rgb * (0.75 + 0.5 * n);
                return fixed4(col, a);
            }
            ENDCG
        }
    }
}
