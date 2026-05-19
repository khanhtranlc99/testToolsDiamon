Shader "OsMeta/StarTwinkle"
{
    Properties
    {
        _MainTex ("Star Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [Header(Twinkle)]
        _TwinkleSpeed ("Twinkle Speed", Range(0.1, 20)) = 3
        _TwinkleAmount ("Twinkle Strength", Range(0, 1)) = 0.45
        _StarCellCount ("Stars Per Texture (1 = one big star)", Float) = 1
        _RandomSeed ("Random Seed", Float) = 0
        [HideInInspector] _TwinkleActive ("Twinkle Active", Float) = 0
        [MaterialToggle] PixelSnap ("Pixel Snap", Float) = 0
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
            #pragma multi_compile _ PIXELSNAP_ON
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _TwinkleSpeed;
            float _TwinkleAmount;
            float _StarCellCount;
            float _RandomSeed;
            float _TwinkleActive;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 19.19);
                return frac(p.x * p.y);
            }

            float TwinkleWave(float phase)
            {
                float t = _Time.y * _TwinkleSpeed + phase;
                float w1 = sin(t);
                float w2 = sin(t * 2.17 + phase * 0.37);
                float w3 = sin(t * 0.53 + phase * 1.91);
                return w1 * 0.5 + w2 * 0.3 + w3 * 0.2;
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                #ifdef PIXELSNAP_ON
                o.vertex = UnityPixelSnap(o.vertex);
                #endif
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.texcoord) * i.color;
                if (col.a < 0.01)
                    return col;

                if (_TwinkleActive < 0.5)
                    return col;

                float cells = max(_StarCellCount, 1.0);
                float2 cellId = floor(i.texcoord * cells);
                float rnd = Hash21(cellId + _RandomSeed);

                float phase = rnd * 6.2831853;
                float wave = TwinkleWave(phase);
                float twinkle01 = wave * 0.5 + 0.5;

                float minBright = 1.0 - _TwinkleAmount;
                float maxBright = 1.0 + _TwinkleAmount * 0.65;
                float bright = lerp(minBright, maxBright, twinkle01);

                col.rgb *= bright;
                return col;
            }
            ENDCG
        }
    }

    Fallback "Sprites/Default"
}
