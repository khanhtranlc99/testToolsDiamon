Shader "Hidden/Sprites/Default (SpriteShiny)"
{
	Properties
	{
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		_Color ("Tint", Color) = (1,1,1,1)
		_ShinyEffectRect ("Shiny Effect Rect (xy min, zw size)", Vector) = (0,0,1,1)
		_ShinyDir ("Shiny Dir (norm.x, norm.y)", Vector) = (1,0,0,0)
		_ShinyParam1 ("Shiny Param1 (loc,width,soft,bright)", Vector) = (0.5,0.25,1,1)
		_ShinyGloss ("Shiny Gloss", Range(0,1)) = 1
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

		Cull Off
		Lighting Off
		ZWrite Off
		ZTest LEqual
		Blend SrcAlpha OneMinusSrcAlpha

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 2.0

			#include "UnityCG.cginc"

			sampler2D _MainTex;
			fixed4 _Color;
			float4 _ShinyEffectRect;
			float4 _ShinyDir;
			float4 _ShinyParam1;
			fixed _ShinyGloss;

			struct appdata_t
			{
				float4 vertex   : POSITION;
				fixed4 color    : COLOR;
				float2 texcoord : TEXCOORD0;
			};

			struct v2f
			{
				fixed4 vertex   : SV_POSITION;
				fixed4 color    : COLOR;
				float2 texcoord  : TEXCOORD0;
				half shinyNorm  : TEXCOORD1;
			};

			inline half4 ApplyShinyEffectLocal(half4 color, half nomalizedPos, half4 param1, fixed gloss)
			{
				half location = param1.x * 2 - 0.5;
				fixed width = param1.y;
				fixed soft = param1.z;
				fixed brightness = param1.w;
				half normalized = 1 - saturate(abs((nomalizedPos - location) / width));
				half shinePower = smoothstep(0, soft, normalized);
				half3 reflectColor = lerp(fixed3(1,1,1), color.rgb * 7, gloss);
				color.rgb += color.a * (shinePower / 2) * brightness * reflectColor;
				return color;
			}

			v2f vert(appdata_t IN)
			{
				v2f OUT;

				float4 rect = _ShinyEffectRect;
				float cosr = _ShinyDir.x;
				float sinr = _ShinyDir.y;
				const float center = 0.5;
				float dx = -rect.x / rect.z - center;
				float dy = -rect.y / rect.w - center;
				float m00 = cosr / rect.z;
				float m01 = -sinr / rect.w;
				float m02 = dx * cosr - dy * sinr + center;
				float m10 = sinr / rect.z;
				float m11 = cosr / rect.w;
				float m12 = dx * sinr + dy * cosr + center;

				float2 pos = IN.vertex.xy;
				float ny = m10 * pos.x + m11 * pos.y + m12;

				OUT.vertex = UnityObjectToClipPos(IN.vertex);
				OUT.texcoord = IN.texcoord;
				OUT.color = IN.color * _Color;
				OUT.shinyNorm = (half)ny;
				return OUT;
			}

			fixed4 frag(v2f IN) : SV_Target
			{
				half4 color = tex2D(_MainTex, IN.texcoord) * IN.color;
				color = ApplyShinyEffectLocal(color, IN.shinyNorm, _ShinyParam1, _ShinyGloss);
				return color;
			}
			ENDCG
		}
	}
	Fallback Off
}
