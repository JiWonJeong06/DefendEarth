// 네온 외곽선 셰이더 (11/29): 스프라이트 하나로 "그림 + 바깥으로 번지는 네온 빛"을 그린다.
// - 그림 둘레 _GlowRadius 픽셀 안의 투명한 칸에, 가까운 그림 픽셀이 있으면 _GlowColor 빛을 칠한다(멀수록 옅게, 도트처럼 계단).
// - 빛이 그림 칸 밖까지 번지도록 꼭짓점을 _GlowRadius 픽셀만큼 바깥으로 넓힌다(스프라이트 메시는 Full Rect여야 함).
// - _UVRect(시트 안 이 그림의 칸)를 벗어난 곳은 투명으로 본다(옆 칸 그림이 새어 들지 않게).
// - 보통 섞기(알파)라서 빛이 겹쳐도 하얗게 타지 않는다. 값은 NeonGlow가 MaterialPropertyBlock으로 넣는다.
Shader "BouncyUFO/SpriteNeon"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _GlowColor ("Glow Color", Color) = (0.45, 0.9, 1, 1)
        [PerRendererData] _GlowStrength ("Glow Strength", Range(0, 1.5)) = 1
        [PerRendererData] _GlowRadius ("Glow Radius (px)", Range(0, 6)) = 3
        [PerRendererData] _UVRect ("UV Rect (xMin yMin xMax yMax)", Vector) = (0, 0, 1, 1)
        _PixelsPerUnit ("Pixels Per Unit", Float) = 16
        _GlowBoost ("Glow Brightness (HDR)", Float) = 2.2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }
        Blend SrcAlpha OneMinusSrcAlpha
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
        float4 _MainTex_TexelSize;
        half4 _GlowColor;
        half _GlowStrength;
        float _GlowRadius;
        float4 _UVRect;
        float _PixelsPerUnit;
        float _GlowBoost;

        Varyings vert(Attributes v)
        {
            Varyings o;
            // 꼭짓점을 칸 가운데에서 바깥쪽으로 _GlowRadius 픽셀 밀고, UV도 같은 만큼 넓힌다
            float2 center = (_UVRect.xy + _UVRect.zw) * 0.5;
            float2 dir = sign(v.uv - center);
            float r = floor(_GlowRadius + 0.5);
            float4 pos = v.positionOS;
            pos.xy += dir * r / _PixelsPerUnit;
            o.positionCS = TransformObjectToHClip(pos.xyz);
            o.uv = v.uv + dir * r * _MainTex_TexelSize.xy;
            o.color = v.color;
            return o;
        }

        half AlphaAt(float2 uv)
        {
            bool inside = uv.x >= _UVRect.x && uv.x <= _UVRect.z && uv.y >= _UVRect.y && uv.y <= _UVRect.w;
            return inside ? SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a : 0;
        }

        half4 frag(Varyings i) : SV_Target
        {
            half4 baseCol = AlphaAt(i.uv) > 0 ? SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color : half4(0, 0, 0, 0);
            if (baseCol.a >= 0.99) return baseCol;

            // 둘레 8방향 × 1~R 픽셀에서 가장 가까운 그림 픽셀을 찾아 빛 세기를 정한다
            static const float2 dirs[8] = { float2(1,0), float2(-1,0), float2(0,1), float2(0,-1),
                                            float2(1,1), float2(-1,1), float2(1,-1), float2(-1,-1) };
            float2 texel = _MainTex_TexelSize.xy;
            int r = (int)floor(_GlowRadius + 0.5);
            half glow = 0;
            [unroll] for (int d = 1; d <= 6; d++)
            {
                if (d > r) continue;
                half w = 1.0 - (d - 1) / (half)max(r, 1); // 1px = 1, 바깥으로 옅게
                [unroll] for (int k = 0; k < 8; k++)
                {
                    float len = (k < 4) ? d : d * 0.7071; // 대각선은 실제 거리에 맞게 덜 멀리
                    float2 off = round(dirs[k] * len) * texel;
                    glow = max(glow, AlphaAt(i.uv + off) * w);
                }
            }
            glow = floor(glow * 4 + 0.5) / 4; // 4단계 계단(도트 느낌)
            half a = saturate(glow * _GlowStrength) * _GlowColor.a * i.color.a;
            // 그림의 반투명 가장자리는 그림 위에 빛을 섞는다
            // 빛은 1보다 밝게(HDR) → 화면 빛 번짐(블룸)이 빛에만 걸려 랜턴처럼 빛난다
            half3 rgb = lerp(_GlowColor.rgb * _GlowBoost, baseCol.rgb, baseCol.a);
            return half4(rgb, max(baseCol.a, a));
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
