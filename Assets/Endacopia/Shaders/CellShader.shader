Shader "Endacopia/CellShader" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_MainTexRegion ("Texture Region", Vector) = (0, 0, 1, 1)
		_MainTexTint ("Texture Tint", Color) = (0.012, 0.996, 0.047)
		_BackgroundColor ("Background Color", Color) = (0.012, 0.0314, 0.008)
		_Width ("Width", int) = 32
		_Height ("Height", int) = 32
		_BorderInnerColor ("Border Inner Color", Color) = (0.012, 0.996, 0.047)
		_BorderOuterColor ("Border Outer Color", Color) = (0, 0.357, 0.02)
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
				float4 vertex : SV_POSITION;
			};

			sampler2D _MainTex;
			float4 _MainTexRegion;
			fixed4 _MainTexTint;
			fixed4 _BackgroundColor;
			fixed4 _BorderInnerColor;
			fixed4 _BorderOuterColor;
			uint _Width;
			uint _Height;
			float4 _MainTex_ST;
			
			v2f vert (appdata v) {
				v2f o;
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				return o;
			}
			
			fixed4 frag (v2f i) : SV_Target {
				fixed4 col = _BackgroundColor;
				int2 pos = i.uv * fixed2(_Width, _Height);
				if (pos.x < 1 || pos.x >= _Width - 1 || pos.y < 1 || pos.y >= _Height - 1) return _BorderOuterColor;
				if (pos.x < 2 || pos.x >= _Width - 2 || pos.y < 2 || pos.y >= _Height - 2) return _BorderInnerColor;
				if (pos.x < 3 || pos.x >= _Width - 3 || pos.y < 3 || pos.y >= _Height - 3) return _BorderOuterColor;
				float2 uv = (i.uv - float2(0.5, 0.5)) / float2(_Width - 6, _Height - 6) * float2(_Width, _Height) + float2(0.5, 0.5);
				fixed4 tex = tex2D(_MainTex, uv * float2(_MainTexRegion.z, _MainTexRegion.w) + float2(_MainTexRegion.x, _MainTexRegion.y)) * _MainTexTint;
				col = lerp(col, tex, tex.a);
				return col;
			}
			ENDCG
		}
	}
}
