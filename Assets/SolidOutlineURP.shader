Shader "Custom/SolidOutlineURP"
{
    Properties
    {
        _OutlineColor ("Цвет обводки", Color) = (1, 0.55, 0.1, 1)
        _OutlinePixels ("Толщина (в пикселях)", Range(0.5, 10.0)) = 3.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlinePixels;
            CBUFFER_END
        ENDHLSL

        // Проход 1: Невидимая маска — помечает силуэт объекта в Stencil, чтобы убрать все внутренние швы
        Pass
        {
            Name "OutlineMask"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            ColorMask 0
            ZWrite Off
            ZTest Always
            Cull Back

            Stencil
            {
                Ref 1
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vertMask
            #pragma fragment fragMask

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings vertMask(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 fragMask(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // Проход 2: Рисуем ровный контур в пикселях строго СНАРУЖИ маски
        Pass
        {
            Name "OutlineSilhouette"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite Off
            ZTest LEqual // Замени Always на LEqual, если хочешь чтобы другие предметы перекрывали контур

            Stencil
            {
                Ref 1
                Comp NotEqual
            }

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings vertOutline(Attributes input)
            {
                Varyings output;
                float4 clipPos = TransformObjectToHClip(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 clipNormal = mul((float3x3)UNITY_MATRIX_VP, normalWS);

                clipNormal.x *= _ScreenParams.x / _ScreenParams.y;

                float2 dir = clipNormal.xy;
                float len = length(dir);
                if (len > 0.0001)
                {
                    dir /= len;
                }

                // Сдвигаем вершины ровно на нужное число пикселей экрана
                clipPos.xy += dir * (_OutlinePixels / _ScreenParams.xy) * clipPos.w * 2.0;
                output.positionHCS = clipPos;
                return output;
            }

            half4 fragOutline(Varyings input) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}