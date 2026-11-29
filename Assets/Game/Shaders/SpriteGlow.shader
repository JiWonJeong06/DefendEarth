// 네온 빛 셰이더 (11/29): 그림 모양 그대로 색을 "더해서" 그린다(어두운 우주 위에서 빛나 보임).
// 색은 SpriteRenderer.color(콤보 단계 색), 세기는 그 알파. 빛 영향 없음.
// _Boost(기본 2.5)로 1보다 밝게 그려 화면 빛 번짐(블룸, 기준 1.1)이 이것에만 걸린다(11/29 랜턴 같은 네온).
Shader "BouncyUFO/SpriteGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Boost ("Brightness (HDR)", Float) = 2.5
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }
        Blend SrcAlpha One
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        struct Attributes
        {
            float4 positionOS : POSITION;
            float4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        float _Boost;


        Varyings vert(Attributes v)
        {
            Varyings o;
            o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
            o.color = v.color;
            o.uv = v.uv;
            return o;
        }

        half4 frag(Varyings i) : SV_Target
        {
            half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
            return half4(i.color.rgb * _Boost, a * i.color.a);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
    }
}
