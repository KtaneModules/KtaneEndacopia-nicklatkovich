Shader "Endacopia/Cell" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_MainTexTint ("Texture Tint", Color) = (0.012, 0.996, 0.047)
		_NoiseSeed ("Noise Seed", float) = 0
		_NoiseGridSize ("Noise Grid Size", Vector) = (16, 20, 0, 0)
		_BackgroundColor ("Background Color", Color) = (0.012, 0.0314, 0.008)
		_BorderColor ("Border Color", Color) = (1, 0, 0, 1)
		_BorderWidthX ("Border Width X", float) = 0.0625
		_BorderWidthY ("Border Width Y", float) = 0.05
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 100

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			#include "UnityCG.cginc"

			struct appdata {
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct v2f {
				float2 uv : TEXCOORD0;
				float2 ouv : TEXCOORD1;
				float4 vertex : SV_POSITION;
			};

			sampler2D _MainTex;
			fixed4 _MainTexTint;
			float _NoiseSeed;
			float4 _NoiseGridSize;
			fixed4 _BackgroundColor;
			fixed4 _BorderColor;
			float _BorderWidthX;
			float _BorderWidthY;

			float4 _MainTex_ST;
			
			v2f vert (appdata v) {
				v2f o;
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.ouv = v.uv;
				return o;
			}

			float hashIntFloatFast(int i, float f) {
			    float x = float(i) * 12.9898 + f * 78.233;
			    return frac(sin(x) * 43758.5453);
			}
			
			fixed4 frag (v2f i) : SV_Target {
				fixed4 col = _BackgroundColor;
				if (i.ouv.x < _BorderWidthX || 1.0 - i.ouv.x < _BorderWidthX || i.ouv.y < _BorderWidthY || 1.0 - i.ouv.y < _BorderWidthY) {
					col = _BorderColor;
				} else if (_NoiseSeed > 0) {
					int cellIndex = floor(i.ouv.x * _NoiseGridSize.x) * _NoiseGridSize.y + floor(i.ouv.y * _NoiseGridSize.y);
					return hashIntFloatFast(cellIndex, _NoiseSeed) < 0.5 ? col : _MainTexTint;
				}
				fixed4 tex = tex2D(_MainTex, i.uv);
				tex *= _MainTexTint;
				col = lerp(col, tex, tex.a);
				return col;
			}
			ENDCG
		}
	}
}
