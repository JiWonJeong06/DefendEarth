using TMPro;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 콤보 표시 (11/29, 08 문서 5절).
    /// - 점수 아래 "12 콤보": 콤보 단계 색(하늘색 → 연노랑 → 연분홍), 처치할 때마다 통 커졌다 돌아옴(정수 배율). 0이면 숨김.
    /// - 단계가 오르면 화면 가운데에 "COMBO UP!", 끊기면 "COMBO BREAK", 최대 뒤 처치는 "MAX".
    /// 깜빡임 없이 서서히 사라진다(광과민성 배려). 게임 씬에서 처음 필요할 때 스스로 생긴다.
    /// </summary>
    public sealed class ComboHud : MonoBehaviour
    {
        private const float CounterYFromTopPx = 18f;
        private const float BannerYPx = 56f;     // 플레이 영역 가운데에서 위로
        private const float PopSeconds = 0.08f;
        private const float BannerSeconds = 0.9f;

        private static ComboHud instance;
        private TextMeshPro counter;
        private TextMeshPro counterShadow;
        private Transform counterRoot;
        private TextMeshPro banner;
        private TextMeshPro bannerShadow;
        private Transform bannerRoot;
        private float popAt = -10f;
        private float bannerAt = -10f;
        private Color bannerColor;

        /// <summary>게임 씬이 시작될 때 부른다(GameSession).</summary>
        public static void Ensure()
        {
            if (instance != null || GameSession.Instance == null) return;
            instance = new GameObject("ComboHud").AddComponent<ComboHud>();
            instance.Build();
        }

        private void Build()
        {
            var config = PlayArea.Config;
            float one = config.PixelsToUnits(1f);

            counterRoot = new GameObject("Counter").transform;
            counterRoot.SetParent(transform, false);
            counterRoot.position = new Vector3(0f, PlayArea.Top - config.PixelsToUnits(CounterYFromTopPx), 0f);
            counterShadow = GameText.Create("Shadow", counterRoot, GameText.Style.Title, SortOrder.Hud + 6);
            counterShadow.color = new Color(0f, 0f, 0.05f, 0.85f);
            counterShadow.transform.localPosition = new Vector3(one, -one, 0f);
            counter = GameText.Create("Combo", counterRoot, GameText.Style.Title, SortOrder.Hud + 7);

            bannerRoot = new GameObject("Banner").transform;
            bannerRoot.SetParent(transform, false);
            bannerRoot.position = new Vector3(0f, config.PixelsToUnits(BannerYPx), 0f);
            bannerShadow = GameText.Create("Shadow", bannerRoot, GameText.Style.Title, SortOrder.Hud + 7);
            bannerShadow.color = new Color(0f, 0f, 0.05f, 0.85f);
            bannerShadow.transform.localPosition = new Vector3(one, -one, 0f);
            banner = GameText.Create("Text", bannerRoot, GameText.Style.Title, SortOrder.Hud + 8);
            bannerRoot.gameObject.SetActive(false);

            Combo.Changed += OnChanged;
            Combo.TierUp += OnTierUp;
            Combo.Broken += OnBroken;
            Combo.MaxedKill += OnMaxed;
            OnChanged(Combo.Count);
        }

        private void OnDestroy()
        {
            Combo.Changed -= OnChanged;
            Combo.TierUp -= OnTierUp;
            Combo.Broken -= OnBroken;
            Combo.MaxedKill -= OnMaxed;
            if (instance == this) instance = null;
        }

        private void OnChanged(int count)
        {
            bool show = count > 0;
            counterRoot.gameObject.SetActive(show);
            if (!show) return;
            string s = count + " " + Localization.Get("ui.combo");
            GameText.SetPlain(counter, s);
            GameText.SetPlain(counterShadow, s);
            popAt = Time.unscaledTime;
        }

        private void OnTierUp(int tier) => ShowBanner("COMBO UP!", Combo.ColorOf(tier));

        private void OnBroken(int was) => ShowBanner("COMBO BREAK", new Color(1f, 0.5f, 0.5f));

        private void OnMaxed()
        {
            popAt = Time.unscaledTime;
            ShowBanner("MAX", Combo.ColorOf(Combo.Tier));
        }

        private void ShowBanner(string text, Color color)
        {
            GameText.SetPlain(banner, text);
            GameText.SetPlain(bannerShadow, text);
            bannerColor = color;
            bannerAt = Time.unscaledTime;
            bannerRoot.gameObject.SetActive(true);
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            // 콤보 숫자: 단계 색, 처치 순간 2배
            if (counterRoot.gameObject.activeSelf)
            {
                counter.color = Combo.ColorOf(Combo.Tier);
                counterRoot.localScale = Vector3.one * (now - popAt < PopSeconds ? 2f : 1f);
            }
            // 가운데 글자: 처음 2배로 떴다가 1배, 끝 무렵 서서히 옅어짐(깜빡이지 않음)
            if (bannerRoot.gameObject.activeSelf)
            {
                float t = now - bannerAt;
                if (t >= BannerSeconds) { bannerRoot.gameObject.SetActive(false); return; }
                bannerRoot.localScale = Vector3.one * (t < 0.1f ? 3f : 2f);
                float a = t > BannerSeconds * 0.6f ? 1f - (t - BannerSeconds * 0.6f) / (BannerSeconds * 0.4f) : 1f;
                banner.color = new Color(bannerColor.r, bannerColor.g, bannerColor.b, a);
                bannerShadow.color = new Color(0f, 0f, 0.05f, 0.85f * a);
            }
        }
    }
}
