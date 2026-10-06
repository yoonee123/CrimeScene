// 조작할 수 있는 가구의 윤곽선 (Docs/Specs/Field_Interaction.md 5-2).
// 인버티드 헐 방식 — 같은 메시를 하나 더 그리면서 버텍스를 노멀 방향으로 밀고 앞면을 잘라 뒷면만 남긴다.
// 넓어진 뒷면은 본체에 가려지고 실루엣 바깥쪽만 남아 테두리로 보인다.
// URP 렌더러 기능(Render Objects·풀스크린 패스)을 쓰지 않는다 — 파이프라인 에셋(Assets/etc/)은 팀 공용이라 건드리지 않는다.
Shader "CrimeScene/FieldOutline"
{
    Properties
    {
        // 제안값 #FFD24A (따뜻한 노란색). 명세 10장 ⚠5 — 첫 방에서 Play 로 맞춘다
        _Color ("윤곽선 색", Color) = (1.0, 0.8235, 0.2902, 1.0)

        // 노멀 방향으로 미는 거리(오브젝트 공간). 제안값 0.02
        _Width ("윤곽선 두께", Range(0.0, 0.2)) = 0.02
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            // 본체가 먼저 그려져 깊이가 채워진 뒤에 그려야 테두리만 남는다
            "Queue" = "Geometry+1"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "FieldOutline"
            Tags { "LightMode" = "UniversalForward" }

            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // SRP 배처가 묶을 수 있게 머티리얼 프로퍼티를 UnityPerMaterial 에 모아 둔다
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Width;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;

                // 비균일 스케일이 걸린 가구는 두께가 고르지 않다 (명세 5장 주의). 그럴 때는 그 가구만 highlight 를 끈다
                float3 expanded = input.positionOS.xyz + normalize(input.normalOS) * _Width;
                output.positionCS = TransformObjectToHClip(expanded);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return half4(_Color.rgb, 1.0h);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
