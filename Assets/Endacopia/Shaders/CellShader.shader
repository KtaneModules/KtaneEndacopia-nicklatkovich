Shader "Endacopia/Cell" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_MainTexTint ("Texture Tint", Color) = (0.012, 0.996, 0.047)
		_MainTexXorRegion ("Texture XOR Region", Vector) = (0, 0.8, 0.14285714285714285, 0.2)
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
			float4 _MainTexXorRegion;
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
			
			fixed4 frag (v2f i) : SV_Target {
				fixed4 col = _BackgroundColor;
				if (i.ouv.x < _BorderWidthX || 1.0 - i.ouv.x < _BorderWidthX || i.ouv.y < _BorderWidthY || 1.0 - i.ouv.y < _BorderWidthY) {
					col = _BorderColor;
				}
				fixed4 tex = tex2D(_MainTex, i.uv);
				fixed4 xorSrc = tex2D(_MainTex, i.ouv * _MainTexXorRegion.zw + _MainTexXorRegion.xy);
				uint4 texBits = (uint4)(tex * 255.0);
				uint4 xorBits = (uint4)(xorSrc * 255.0);
				tex = (fixed4)(texBits ^ xorBits) / 255.0;
				tex *= _MainTexTint;
				col = lerp(col, tex, tex.a);
				return col;
			}
			ENDCG
		}
	}
}
