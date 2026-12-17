// Translucent grid with a light band that sweeps along it: marks the false ceiling.
Shader "Pong/CeilingShine"
{
	Properties
	{
		[HDR] _Color ("Colour", Color) = (0.3, 0.85, 1, 1)
		_GridSize ("Grid cells per metre", Float) = 2
		_LineWidth ("Grid line width (cell fraction)", Range(0.005, 0.2)) = 0.04
		_SweepSpeed ("Shine sweep speed", Float) = 0.5
		_BaseAlpha ("Base fill", Range(0, 1)) = 0.08
	}
	SubShader
	{
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
		Pass
		{
			Name "Unlit"
			Tags { "LightMode" = "UniversalForward" }
			Blend SrcAlpha One
			ZWrite Off
			Cull Off

			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			CBUFFER_START(UnityPerMaterial)
				float4 _Color;
				float _GridSize;
				float _LineWidth;
				float _SweepSpeed;
				float _BaseAlpha;
			CBUFFER_END

			struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
			struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD1; float2 uv : TEXCOORD0; };

			Varyings vert(Attributes input)
			{
				Varyings output;
				output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
				output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
				output.uv = input.uv;
				return output;
			}

			half4 frag(Varyings input) : SV_Target
			{
				// grid in world metres, so cells stay the same size whatever the quad's scale
				float2 cell = frac(input.positionWS.xz * _GridSize);
				float2 distToLine = 0.5 - abs(cell - 0.5);
				float gridLine = 1.0 - smoothstep(0.0, _LineWidth, min(distToLine.x, distToLine.y));

				// a bright band travelling along the ceiling
				float band = abs(frac(dot(input.positionWS.xz, float2(0.2, 0.2)) - _Time.y * _SweepSpeed) - 0.5);
				float sweep = pow(saturate(1.0 - band * 6.0), 2.0);

				// fade towards the quad's edges so it doesn't end in a hard line
				float2 edge = min(input.uv, 1.0 - input.uv);
				float edgeFade = smoothstep(0.0, 0.15, min(edge.x, edge.y));

				float alpha = (_BaseAlpha + gridLine * 0.45 + sweep * 0.5) * edgeFade;
				return half4(_Color.rgb, saturate(alpha));
			}
			ENDHLSL
		}
	}
}
