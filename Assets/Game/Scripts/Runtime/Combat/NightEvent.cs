using TMPro;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 밤 이벤트 (11/29, 09 문서 3절 + 사용자 결정: 4스테이지 버티기마다 1번, 밤에는 고고만 나옴).
    /// "밤이 됐다!" 경고 2초 → 30초 동안 우주가 살짝 어두워지고, UFO가 위쪽 부채꼴 라이트(약 60°, 화면 높이 절반)를 켠다.
    /// 라이트에 비춘 고고만 체력이 깎인다(다른 몬스터는 라이트 피해 없음). 고고(방패)는 조각이 라이트를 가린다.
    /// 어둡게 해도 몬스터·투사체·지구 체력 바는 잘 보이게(어둠은 배경·지구 위, 몬스터 아래에만).
    /// 시간은 게임 시간이라 상점이 열려 있는 동안은 멈춘다. WaveDirector가 Begin()을 부른다.
    /// </summary>
    public sealed class NightEvent : MonoBehaviour
    {
        public const float WarningSeconds = 2f;
        public const float NightSeconds = 30f;
        private const float FadeSeconds = 1f;
        private const float DarkAlpha = 0.45f;
        private const float LightAngleDeg = 60f;
        private const float LightLengthPx = 160f;

        public static NightEvent Current { get; private set; }
        /// <summary>지금 밤인지(경고 시간 포함, 이때 고고만 나온다). 30초가 지나면 새 고고는 안 나온다.</summary>
        public static bool IsNight => Current != null && Current.timeLeft > 0f;

        /// <summary>
        /// 아직 어둡고 라이트가 켜져 있는지. 11/29 사용자 제보: 밤이 끝났는데 고고가 남아 있으면 못 잡는다 →
        /// 30초가 지나도 고고가 하나라도 남아 있으면 다 없어질 때까지 밤(어둠·라이트)이 이어진다.
        /// </summary>
        private bool lingering;

        private static bool AnyGhostAlive()
        {
            var list = MonsterRegistry.Active;
            for (int i = 0; i < list.Count; i++)
                if (list[i].IsAlive && list[i].IsGhost) return true;
            return false;
        }

        private float timeLeft;
        private SpriteRenderer dark;
        private SpriteRenderer lightCone;
        private TextMeshPro banner;
        private TextMeshPro bannerShadow;
        private static Sprite coneSprite;

        private GameConfig Config => PlayArea.Config;
        private float U(float px) => Config.PixelsToUnits(px);

        private void Awake() => Current = this;

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void Start()
        {
            var a = GameAssets.Instance;
            float px = a.pixelSprite.bounds.size.x;
            dark = a.CreateSprite("Dark", a.pixelSprite, SortOrder.Earth + 5, transform);
            dark.color = new Color(0f, 0f, 0.04f, 0f);
            dark.transform.localScale = new Vector3(U(1200f) / px, U(1200f) / px, 1f);
            dark.gameObject.SetActive(false);

            lightCone = a.CreateSprite("UfoLight", ConeSprite(), SortOrder.Ufo - 8, transform, a.glowMaterial);
            lightCone.gameObject.SetActive(false);

            float one = U(1f);
            var root = new GameObject("NightBanner").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(0f, U(40f), 0f);
            root.localScale = Vector3.one * 2f;
            bannerShadow = GameText.Create("Shadow", root, GameText.Style.Title, SortOrder.Hud + 7);
            bannerShadow.color = new Color(0f, 0f, 0.05f, 0.85f);
            bannerShadow.transform.localPosition = new Vector3(one * 0.5f, -one * 0.5f, 0f);
            banner = GameText.Create("Text", root, GameText.Style.Title, SortOrder.Hud + 8);
            banner.color = new Color(0.75f, 0.8f, 1f);
            GameText.SetKey(banner, "night.start");
            GameText.SetKey(bannerShadow, "night.start");
            root.gameObject.SetActive(false);
        }

        /// <summary>밤 시작(경고 2초 + 밤 30초).</summary>
        public void Begin()
        {
            if (timeLeft > 0f) return;
            timeLeft = WarningSeconds + NightSeconds;
            banner.transform.parent.gameObject.SetActive(true);
            Sound.Play(Sfx.Warning, 0.7f, 0.8f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            // 마지막 페이드(fadeOutLeft) 중에도 돌아야 한다(11/29 버그: 여기서 멈춰서 라이트가 그 자리에 굳고 어둠이 안 걷힘)
            if (timeLeft <= 0f && !lingering && fadeOutLeft <= 0f) return;
            if (timeLeft > 0f)
            {
                timeLeft -= dt;
                // 30초가 끝났는데 고고가 남아 있으면: 새 고고는 그만, 어둠·라이트는 고고가 다 없어질 때까지
                if (timeLeft <= 0f && AnyGhostAlive()) { timeLeft = 0f; lingering = true; }
            }
            else if (lingering && !AnyGhostAlive())
            {
                lingering = false;
                timeLeft = 0f;
                // 바로 밝아지지 않게 마지막 1초 페이드를 한 번 더(아래 timeLeft로 계산)
                fadeOutLeft = FadeSeconds;
            }
            if (lingering) { Shine(1f, dt, true); return; }
            if (fadeOutLeft > 0f)
            {
                fadeOutLeft -= dt;
                Shine(Mathf.Clamp01(fadeOutLeft / FadeSeconds), dt, false);
                if (fadeOutLeft <= 0f) HideAll();
                return;
            }
            if (timeLeft <= 0f) { HideAll(); return; }
            float elapsed = WarningSeconds + NightSeconds - timeLeft;

            // 경고 글자: 처음 2초(서서히 사라짐, 깜빡임 없음)
            var bannerRoot = banner.transform.parent.gameObject;
            if (elapsed < WarningSeconds)
            {
                float a = elapsed > WarningSeconds - 0.5f ? (WarningSeconds - elapsed) / 0.5f : 1f;
                banner.alpha = a;
                bannerShadow.alpha = 0.85f * a;
            }
            else if (bannerRoot.activeSelf) bannerRoot.SetActive(false);

            // 어둠: 경고 동안 서서히 어두워지고 끝 1초 동안 밝아짐
            // 끝 1초는 밝아지는데, 고고가 남아 있으면 밝아지지 않고 그대로(남은 고고를 잡을 때까지 이어짐)
            float k = Mathf.Clamp01(elapsed / FadeSeconds) * (AnyGhostAlive() ? 1f : Mathf.Clamp01(timeLeft / FadeSeconds));
            dark.gameObject.SetActive(timeLeft > 0f);
            dark.color = new Color(0f, 0f, 0.04f, DarkAlpha * k);

            // UFO 라이트
            var ufo = UfoController.Current;
            bool lit = ufo != null && timeLeft > 0f;
            lightCone.gameObject.SetActive(lit);
            if (lit)
            {
                Vector2 apex = ApexOf(ufo);
                lightCone.transform.position = apex;
                float glow = SaveSystem.Data.reduceGlow ? 0.07f : 0.12f;
                lightCone.color = new Color(1f, 0.95f, 0.7f, glow * k);
                if (elapsed >= WarningSeconds) ShineOnGhosts(apex, dt);
            }
            if (timeLeft <= 0f)
            {
                dark.gameObject.SetActive(false);
                lightCone.gameObject.SetActive(false);
                bannerRoot.SetActive(false);
            }
        }

        private float fadeOutLeft;

        /// <summary>남은 고고가 있는 동안·마지막 페이드: 어둠 세기 k로 어둡게, 라이트 켜고(hurt면 고고에게 피해).</summary>
        private void Shine(float k, float dt, bool hurt)
        {
            dark.gameObject.SetActive(true);
            dark.color = new Color(0f, 0f, 0.04f, DarkAlpha * k);
            var ufo = UfoController.Current;
            lightCone.gameObject.SetActive(ufo != null);
            if (ufo == null) return;
            Vector2 apex = ApexOf(ufo);
            lightCone.transform.position = apex;
            float glow = SaveSystem.Data.reduceGlow ? 0.07f : 0.12f;
            lightCone.color = new Color(1f, 0.95f, 0.7f, glow * k);
            if (hurt) ShineOnGhosts(apex, dt);
        }

        private void HideAll()
        {
            dark.gameObject.SetActive(false);
            lightCone.gameObject.SetActive(false);
            banner.transform.parent.gameObject.SetActive(false);
        }

        private Vector2 ApexOf(UfoController ufo) => (Vector2)ufo.transform.position + new Vector2(0f, U(Config.muzzleHeightPx));

        /// <summary>라이트 부채꼴 안(위쪽 ±30°, 길이 160픽셀)의 고고에게 피해. 방패 조각이 가리면 안 깎인다.</summary>
        private void ShineOnGhosts(Vector2 apex, float dt)
        {
            float len = U(LightLengthPx);
            float half = LightAngleDeg * 0.5f;
            var list = MonsterRegistry.Active;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (i >= list.Count) continue;
                var m = list[i];
                if (!m.IsAlive || !m.IsGhost) continue;
                Vector2 v = (Vector2)m.transform.position - apex;
                if (v.magnitude > len + m.HitRadius || v.y <= 0f) continue;
                // 몸 가장자리가 부채꼴에 걸쳐도 비춘 것으로
                float angle = Vector2.Angle(Vector2.up, v);
                float edge = Mathf.Atan2(m.HitRadius, v.magnitude) * Mathf.Rad2Deg;
                if (angle > half + edge) continue;
                if (m.OrbsBlockLight(apex)) { m.ResetLight(); continue; } // 방패가 빛을 막음 → 0부터
                m.TakeLight(dt);
            }
        }

        /// <summary>위로 퍼지는 부채꼴 빛(아래 꼭짓점 기준). 멀수록 옅게, 도트 계단.</summary>
        private static Sprite ConeSprite()
        {
            if (coneSprite != null) return coneSprite;
            int h = Mathf.RoundToInt(LightLengthPx);
            float tan = Mathf.Tan(LightAngleDeg * 0.5f * Mathf.Deg2Rad);
            int w = Mathf.CeilToInt(h * tan) * 2 + 2;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            float cx = w * 0.5f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - cx);
                    float dy = y + 0.5f;
                    float a = 0f;
                    if (dx <= dy * tan)
                    {
                        float dist = Mathf.Sqrt(dx * dx + dy * dy) / h;
                        a = Mathf.Clamp01(1f - dist);
                        float side = 1f - dx / Mathf.Max(1f, dy * tan); // 가장자리도 살짝 옅게
                        a *= 0.6f + 0.4f * side;
                        a = Mathf.Floor(a * 5f) / 5f;
                    }
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            coneSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), PlayArea.Config.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            return coneSprite;
        }
    }
}
