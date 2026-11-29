using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 네온 빛 (11/29 사용자 요청, 08 문서 4절): UFO와 총알이 네온사인처럼 빛난다. 색은 콤보 단계 색.
    /// - UFO: 그림을 네온 셰이더(Shaders/SpriteNeon)로 그려 바깥으로 번지는 빛 외곽선을 만들고(굵기 2~5픽셀),
    ///   빛은 1보다 밝게 그려 화면 빛 번짐(블룸)이 걸린다 → 랜턴처럼 빛남. (UFO 뒤 둥근 빛 무리는 회색으로 보여서 11/29 삭제)
    /// - 단계가 오를수록 외곽선이 굵고 밝아진다. 2초에 한 번 숨 쉬듯 밝아졌다 어두워짐(빠른 깜빡임 없음: 광과민성).
    /// - 단계가 오르면 한 번 크게 밝아졌다 부드럽게 돌아옴, 콤보가 끊기면 빛이 꺼졌다가 1단계 색으로 천천히 켜짐.
    /// - 설정 「빛 효과 줄이기」: 빛을 옅게, 숨쉬기·번쩍임 없이.
    /// 총알 색(Bullets)·맞을 때 번쩍임·처치 파편·충격파 고리·콤보 숫자도 CurrentColor를 쓴다.
    /// UFO 그림(SquashStretch가 붙은 오브젝트)에 붙인다.
    /// </summary>
    public sealed class NeonGlow : MonoBehaviour
    {
        /// <summary>단계별 네온 외곽선 굵기(픽셀)와 세기. 11/29 수정: 그림 복사본을 더하기로 겹치던 방식은 하얗게 타서 셰이더로 바꿈.</summary>
        private static readonly float[] GlowRadius = { 2f, 3f, 4f, 5f };
        private static readonly float[] GlowStrength = { 0.75f, 0.9f, 1f, 1.1f };
        private static readonly float[] BulletAlpha = { 0.75f, 0.85f, 0.95f, 1f };
        private const float BreathSeconds = 2f;
        private const float FlashSeconds = 0.6f;
        private const float BreakOffSeconds = 0.25f;
        private const float BreakFadeSeconds = 0.6f;

        private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
        private static readonly int GlowStrengthId = Shader.PropertyToID("_GlowStrength");
        private static readonly int GlowRadiusId = Shader.PropertyToID("_GlowRadius");
        private static readonly int UVRectId = Shader.PropertyToID("_UVRect");

        private static float flashLeft;
        private static float breakAt = -10f;

        private SpriteRenderer source;
        private MaterialPropertyBlock block;
        private bool hasNeon;

        /// <summary>지금 빛 색(콤보 단계 색).</summary>
        public static Color CurrentColor => Combo.ColorOf(Combo.Tier);

        /// <summary>빛 세기 배율(숨쉬기·단계 오름 번쩍·끊김 꺼짐·설정 반영). 0~1.6.</summary>
        public static float Intensity
        {
            get
            {
                bool reduce = SaveSystem.Data.reduceGlow;
                float k = reduce ? 0.45f : 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / BreathSeconds);
                if (!reduce && flashLeft > 0f) k += 0.8f * (flashLeft / FlashSeconds);
                float sinceBreak = Time.unscaledTime - breakAt;
                if (sinceBreak < BreakOffSeconds) k = 0f;
                else if (sinceBreak < BreakOffSeconds + BreakFadeSeconds) k *= (sinceBreak - BreakOffSeconds) / BreakFadeSeconds;
                return k;
            }
        }

        /// <summary>총알 빛 꼬리의 알파.</summary>
        public static float BulletGlowAlpha => Mathf.Clamp01(BulletAlpha[Mathf.Clamp(Combo.Tier, 0, 3)] * Mathf.Max(0.35f, Intensity));

        private void Awake()
        {
            source = GetComponent<SpriteRenderer>();
            var a = GameAssets.Instance;
            if (a == null || source == null) return;
            // UFO 그림 자체를 네온 셰이더로 그린다(그림 + 바깥 빛을 한 번에)
            hasNeon = a.neonMaterial != null;
            if (hasNeon) source.sharedMaterial = a.neonMaterial;
            block = new MaterialPropertyBlock();
            flashLeft = 0f;
            breakAt = -10f;
        }

        private void OnEnable()
        {
            Combo.TierUp += OnTierUp;
            Combo.Broken += OnBroken;
        }

        private void OnDisable()
        {
            Combo.TierUp -= OnTierUp;
            Combo.Broken -= OnBroken;
        }

        private static void OnTierUp(int tier) => flashLeft = FlashSeconds;
        private static void OnBroken(int was) => breakAt = Time.unscaledTime;

        private void LateUpdate()
        {
            if (flashLeft > 0f) flashLeft -= Time.unscaledDeltaTime;
            if (source == null || block == null) return;
            int tier = Mathf.Clamp(Combo.Tier, 0, 3);
            float k = Intensity;
            Color c = CurrentColor;

            if (hasNeon && source.sprite != null)
            {
                var sp = source.sprite;
                var tex = sp.texture;
                Rect r = sp.textureRect;
                block.Clear(); // 읽어 오지 않는다(옛 그림이 붙어 오는 문제, Monster.SetFlash 참고)
                block.SetColor(GlowColorId, new Color(c.r, c.g, c.b, 1f));
                block.SetFloat(GlowStrengthId, GlowStrength[tier] * k);
                block.SetFloat(GlowRadiusId, GlowRadius[tier]);
                block.SetVector(UVRectId, new Vector4(r.xMin / tex.width, r.yMin / tex.height, r.xMax / tex.width, r.yMax / tex.height));
                source.SetPropertyBlock(block);
            }

        }
    }
}
