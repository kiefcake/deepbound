Shader "Deepbound/Outline"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Width ("Width", Float) = 0.0022
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-490" }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Width;
            CBUFFER_END

            // A camera inside a body would see nothing but the shell's far wall, so the shell stops short of the eye.
            static const float NearestEye = 1.25;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float4 cs = TransformObjectToHClip(input.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(input.normalOS);
                float2 dir = mul((float3x3)UNITY_MATRIX_VP, nWS).xy;
                float len = length(dir);
                dir = len > 1e-5 ? dir / len : float2(0, 0);
                dir.x *= _ScreenParams.y / _ScreenParams.x;
                cs.xy += dir * _Width * 2.0 * cs.w;
                o.positionCS = cs;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.positionCS.w - NearestEye);
                return _BaseColor;
            }
            ENDHLSL
        }
    }
}
