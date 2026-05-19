Shader "OsMeta/SpriteStarBurst"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _StarTex ("Star Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 0.94, 0, 1)
        _Color2 ("Tint Secondary", Color) = (1, 0.55, 0.1, 1)
        _UseColorGradient ("Use Color Gradient", Float) = 0
        _BurstTime ("Burst Time", Range(0, 1)) = 0
        _BurstActive ("Burst Active", Float) = 0
        _StarCount ("Star Count", Float) = 8
        _RandomSeed ("Random Seed", Float) = 0
        _BurstParams ("ScaleFrom, ScaleTo, FlyDistUV, GrowFrac", Vector) = (0.05, 0.12, 0.35, 0.4)
        _BurstParams2 ("ScaleDownMul, SpinTurns, SpawnRadius, Softness", Vector) = (0.35, 1, 0.08, 0.02)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            #define MAX_STARS 16

            sampler2D _MainTex;
            sampler2D _StarTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _Color2;
            float _UseColorGradient;
            float _BurstTime;
            float _BurstActive;
            float _StarCount;
            float _RandomSeed;
            float4 _BurstParams;
            float4 _BurstParams2;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 effectUV : TEXCOORD0;
            };

            float Hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            float2 Hash21(float p)
            {
                float h = Hash11(p);
                return float2(h, Hash11(p + 17.17));
            }

            float EaseOutBack(float t)
            {
                float s = 1.70158;
                t -= 1.0;
                return t * t * ((s + 1.0) * t + s) + 1.0;
            }

            fixed4 SampleStarAt(float2 effectUV, float2 center, float scale, float rotation)
            {
                float2 d = effectUV - center;
                float c = cos(rotation);
                float s = sin(rotation);
                d = float2(d.x * c - d.y * s, d.x * s + d.y * c);
                float2 st = saturate(d / max(scale, 1e-4) + 0.5);

                fixed4 col = tex2D(_StarTex, st);
                if (col.a < 0.02)
                    return fixed4(0, 0, 0, 0);
                col.rgb *= col.a;
                return col;
            }

            fixed4 BlendOver(fixed4 dst, fixed4 src)
            {
                float ia = 1.0 - src.a;
                dst.rgb = src.rgb + dst.rgb * ia;
                dst.a = src.a + dst.a * ia;
                return dst;
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                // Không gắn texture lên quad — chỉ dùng không gian UV trung tâm (-1..1).
                o.effectUV = (v.texcoord - 0.5) * 2.0;
                o.color = fixed4(1, 1, 1, 1);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                if (_BurstActive < 0.5)
                    return fixed4(0, 0, 0, 0);

                float scaleFrom = _BurstParams.x;
                float scaleTo = _BurstParams.y;
                float flyDistUv = _BurstParams.z;
                float growFrac = max(_BurstParams.w, 0.05);
                float scaleDownMul = _BurstParams2.x;
                float spinTurns = _BurstParams2.y;
                float spawnRadius = _BurstParams2.z;
                float softness = max(_BurstParams2.w, 0.001);

                float t = saturate(_BurstTime);
                float growT = saturate(t / growFrac);
                float flyT = saturate((t - growFrac) / max(1.0 - growFrac, 0.001));

                float growEase = EaseOutBack(growT);
                float scaleMid = lerp(scaleFrom, scaleTo, growEase);
                float scaleNow = lerp(scaleMid, scaleTo * scaleDownMul, flyT);
                float alphaMul = 1.0 - smoothstep(0.7, 1.0, flyT);

                int count = (int)clamp(_StarCount, 1.0, (float)MAX_STARS);
                fixed4 acc = fixed4(0, 0, 0, 0);

                for (int k = 0; k < MAX_STARS; k++)
                {
                    if (k >= count)
                        break;

                    float seed = _RandomSeed + (float)k * 12.9898;
                    float2 rnd = Hash21(seed);
                    float angle = rnd.x * 6.2831853;
                    float2 dir = float2(cos(angle), sin(angle));

                    float2 spawn = (rnd * 2.0 - 1.0) * spawnRadius;
                    float2 center = spawn + dir * flyDistUv * flyT;

                    float rot = (rnd.y - 0.5) * 2.0 * spinTurns * 6.2831853 * flyT;
                    fixed4 s = SampleStarAt(i.effectUV, center, scaleNow, rot);
                    s.a *= alphaMul;

                    if (_UseColorGradient > 0.5)
                    {
                        fixed3 tint = lerp(_Color.rgb, _Color2.rgb, rnd.y);
                        s.rgb *= tint;
                        s.a *= lerp(_Color.a, _Color2.a, rnd.y);
                    }
                    else
                    {
                        s.rgb *= _Color.rgb;
                        s.a *= _Color.a;
                    }

                    acc = BlendOver(acc, s);
                }

                acc *= i.color;
                return acc;
            }
            ENDCG
        }
    }

    Fallback Off
}
