Shader "Deepbound/Ward"
{
    Properties
    {
        _BaseColor ("Colour, alpha is strength", Color) = (0.55, 0.75, 1, 0.6)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Ward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 onBall : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.onBall = input.positionOS.xyz;
                return o;
            }

            // One turning ring of dashes: a thin line above and below, with strokes of uneven length between them.
            half Band(float3 n, float height, float halfWidth, float marks, float turn)
            {
                float across = abs(n.y - height) / halfWidth;
                if (across > 1.0) return 0;
                float around = (atan2(n.z, n.x) / 6.2831853 + _Time.y * turn) * marks;
                float cell = floor(around);
                float tall = 0.35 + 0.45 * frac(sin(fmod(cell + marks * 64.0, marks) * 12.9898) * 43758.5453);
                half edge = step(0.86, across);
                half stroke = step(abs(frac(around) - 0.5), 0.13) * step(across, tall);
                return max(edge, stroke);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.onBall);
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float facing = saturate(dot(normalize(TransformObjectToWorldNormal(n)), view));
                half rim = pow(1.0 - facing, 3.5);
                half runes = max(Band(n, 0.34, 0.055, 26.0, 0.02), Band(n, -0.22, 0.04, 34.0, -0.03));
                half strength = rim + runes * (0.22 + 0.5 * rim);
                return half4(_BaseColor.rgb, saturate(strength * _BaseColor.a));
            }
            ENDHLSL
        }
    }
}
