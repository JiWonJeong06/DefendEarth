using TMPro;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 게임 화면 HUD(11/29 프리팹 UI 4-1, 프리팹 Game_HUD). 옛 TopHud·ComboHud·BossHealthBar·EarthHealthBar를 합쳤다.
    /// - 위 줄: 골드(동전이 통 튐)·다이아·다이아 조각 점 5개, 가운데 점수, 오른쪽 "1-3 3:42"/"1-3 BOSS"(튜토리얼은 TUTORIAL)
    /// - 점수 아래 콤보 숫자(단계 색, 처치 때 통), 보스가 있을 때만 보스 체력 바(합친 체력 "32/40")
    /// - 가운데 글자: ROUND·PHASE·BONUS TIME(banner), COMBO UP!·BREAK·MAX(comboBanner). 깜빡이지 않고 서서히 사라진다.
    /// - 아래 줄: 조종사 얼굴, "Lv.3 닉네임", 지구 체력 바(숫자 겹침, 깎이면 잠깐 떨림)
    /// 모양·자리는 프리팹에서 고치고, 여기선 값·색·켜고 끄기만 한다. 조이스틱·발사는 MoveButtons.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        [Header("위 줄")]
        public TMP_Text gold;
        public RectTransform coinIcon;
        public TMP_Text diamonds;
        public RectTransform diamondIcon;
        [Tooltip("다이아 조각 점(5개)")]
        public UnityEngine.UI.Image[] shardPips = new UnityEngine.UI.Image[0];
        public Color shardOn = new Color(0.75f, 0.95f, 1f);
        public Color shardOff = new Color(0.3f, 0.35f, 0.5f, 0.8f);
        public TMP_Text score;
        public TMP_Text roundText;

        [Header("콤보")]
        public RectTransform comboRoot;
        public TMP_Text comboText;
        public RectTransform comboBannerRoot;
        public TMP_Text comboBanner;

        [Header("보스")]
        public GameObject bossRoot;
        public UIBar bossBar;
        public TMP_Text bossHp;

        [Header("가운데 글자(ROUND·BONUS)")]
        public RectTransform bannerRoot;
        public TMP_Text banner;

        [Header("아래 줄")]
        public UIPilot pilot;
        public TMP_Text nameLine;
        public RectTransform earthBarRoot;
        public UIBar earthBar;
        public TMP_Text earthHp;

        private const float BannerSeconds = 1.4f;
        private const float ComboBannerSeconds = 0.9f;
        private const float PopSeconds = 0.08f;

        private WaveDirector waves;
        private Earth earth;
        private float bannerTimer;
        private float bannerDuration = BannerSeconds;
        private Color bannerColor;
        private bool bannerColorSaved;

        /// <summary>지금 게임 장면의 HUD(밤 경고 같은 가운데 글자를 다른 곳에서 띄울 때).</summary>
        public static GameHud Current { get; private set; }

        private void Awake() => Current = this;
        private float comboPopAt = -10f, comboBannerAt = -10f, coinPopAt = -10f, gemPopAt = -10f;
        private Color comboBannerColor;
        private int shownSeconds = -2;
        private float shakeTimer;
        private Vector2 earthBarHome;
        private int lastHp = -1;
        private int shownBossHp = -1, shownBossMax = -1;

        private void Start()
        {
            waves = FindAnyObjectByType<WaveDirector>();
            earth = FindAnyObjectByType<Earth>();
            var session = GameSession.Instance;
            if (session != null)
            {
                session.Stats.GoldChanged += OnGold;
                session.Stats.ScoreChanged += OnScore;
                session.Stats.DiamondsChanged += OnDiamonds;
                session.Stats.ShardsChanged += OnShards;
            }
            if (waves != null)
            {
                waves.WaveStarted += OnWaveStarted;
                waves.BonusStarted += OnBonusStarted;
                waves.BossAppeared += OnBossAppeared;
                waves.BossEnded += OnBossEnded;
            }
            if (earth != null) earth.HpChanged += OnHp;
            Combo.Changed += OnComboChanged;
            Combo.TierUp += OnTierUp;
            Combo.Broken += OnBroken;
            Combo.MaxedKill += OnMaxed;

            OnGold(0); OnScore(0); OnDiamonds(0); OnShards(0);
            coinPopAt = gemPopAt = -10f;
            if (earthBarRoot != null) earthBarHome = earthBarRoot.anchoredPosition;
            if (earth != null) OnHp(earth.Hp, earth.MaxHp);
            lastHp = -1;
            OnComboChanged(Combo.Count);
            if (bossRoot != null) bossRoot.SetActive(false);
            if (bannerRoot != null) bannerRoot.gameObject.SetActive(false);
            if (comboBannerRoot != null) comboBannerRoot.gameObject.SetActive(false);
            if (roundText != null) roundText.text = SceneFlow.IsTutorial ? "TUTORIAL" : Stages.Label(SceneFlow.Round);

            if (pilot != null) pilot.Refresh();
            if (nameLine != null)
            {
                int lv = Account.FromTotal(SaveSystem.Data.accountXp).level;
                nameLine.text = "<color=#FFD95A>Lv." + lv + "</color> " + (Nickname.IsSet ? Nickname.Current : "-");
            }
        }

        private void OnDestroy()
        {
            var session = GameSession.Instance;
            if (session != null)
            {
                session.Stats.GoldChanged -= OnGold;
                session.Stats.ScoreChanged -= OnScore;
                session.Stats.DiamondsChanged -= OnDiamonds;
                session.Stats.ShardsChanged -= OnShards;
            }
            if (waves != null)
            {
                waves.WaveStarted -= OnWaveStarted;
                waves.BonusStarted -= OnBonusStarted;
                waves.BossAppeared -= OnBossAppeared;
                waves.BossEnded -= OnBossEnded;
            }
            if (earth != null) earth.HpChanged -= OnHp;
            if (Current == this) Current = null;
            Combo.Changed -= OnComboChanged;
            Combo.TierUp -= OnTierUp;
            Combo.Broken -= OnBroken;
            Combo.MaxedKill -= OnMaxed;
        }

        // ---------------- 위 줄 ----------------

        private void OnGold(int total) { if (gold != null) gold.text = total.ToString(); coinPopAt = Time.unscaledTime; }
        private void OnDiamonds(int total) { if (diamonds != null) diamonds.text = total.ToString(); gemPopAt = Time.unscaledTime; }
        private void OnScore(int s) { if (score != null) score.text = s.ToString(); }

        private void OnShards(int shards)
        {
            for (int i = 0; i < shardPips.Length; i++)
                if (shardPips[i] != null) shardPips[i].color = i < shards ? shardOn : shardOff;
        }

        private void UpdateRoundText()
        {
            if (SceneFlow.IsTutorial || waves == null || roundText == null) return;
            int sec = waves.InSurvive ? Mathf.CeilToInt(waves.SurviveSecondsLeft) : waves.InBossFight ? -1 : -3;
            if (sec == shownSeconds) return;
            shownSeconds = sec;
            string label = Stages.Label(SceneFlow.Round);
            if (sec >= 0) label += " " + (sec / 60) + ":" + (sec % 60).ToString("00");
            else if (sec == -1) label += " BOSS";
            roundText.text = label;
        }

        // ---------------- 가운데 글자 ----------------

        private void ShowBanner(string text) => ShowMessage(text, null, BannerSeconds);

        /// <summary>가운데 큰 글자를 seconds초 띄운다(끝 0.4초 동안 서서히 사라짐, 깜빡임 없음). color가 없으면 프리팹 색.</summary>
        public void ShowMessage(string text, Color? color, float seconds)
        {
            if (banner == null || bannerRoot == null) return;
            if (!bannerColorSaved) { bannerColor = banner.color; bannerColorSaved = true; }
            banner.color = color ?? bannerColor;
            SetAll(bannerRoot, text);
            bannerRoot.gameObject.SetActive(true);
            bannerDuration = Mathf.Max(0.5f, seconds);
            bannerTimer = bannerDuration;
        }

        private void OnBonusStarted()
        {
            ShowBanner("BONUS TIME!");
            Sound.Play(Sfx.LevelUp, 1.2f);
        }

        private void OnWaveStarted(int wave) => ShowBanner(wave == 1 ? "ROUND " + Stages.Label(SceneFlow.Round) : "PHASE " + wave);

        // ---------------- 콤보 ----------------

        private void OnComboChanged(int count)
        {
            if (comboRoot == null) return;
            bool show = count > 0;
            comboRoot.gameObject.SetActive(show);
            if (!show) return;
            SetAll(comboRoot, count + " " + Localization.Get("ui.combo"));
            comboPopAt = Time.unscaledTime;
        }

        private void OnTierUp(int tier) => ShowComboBanner("COMBO UP!", Combo.ColorOf(tier));
        private void OnBroken(int was) => ShowComboBanner("COMBO BREAK", new Color(1f, 0.5f, 0.5f));

        private void OnMaxed()
        {
            comboPopAt = Time.unscaledTime;
            ShowComboBanner("MAX", Combo.ColorOf(Combo.Tier));
        }

        private void ShowComboBanner(string text, Color color)
        {
            if (comboBannerRoot == null) return;
            SetAll(comboBannerRoot, text);
            comboBannerColor = color;
            comboBannerAt = Time.unscaledTime;
            comboBannerRoot.gameObject.SetActive(true);
        }

        /// <summary>그림자 글자까지 같은 글로(root 아래 TMP 전부).</summary>
        private static void SetAll(Transform root, string text)
        {
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) t.text = text;
        }

        // ---------------- 보스·지구 ----------------

        private void OnBossAppeared(Monster boss, int round)
        {
            shownBossHp = shownBossMax = -1;
            if (bossRoot != null) bossRoot.SetActive(true);
        }

        private void OnBossEnded(bool killed) { if (bossRoot != null) bossRoot.SetActive(false); }

        private void OnHp(int hp, int max)
        {
            float k = max > 0 ? (float)hp / max : 0f;
            if (earthBar != null) earthBar.Value = k;
            if (earthHp != null)
            {
                earthHp.text = hp + "/" + max;
                earthHp.color = k > 0.5f ? Color.white : k > 0.25f ? new Color(1f, 0.85f, 0.35f) : new Color(1f, 0.5f, 0.5f);
            }
            if (lastHp >= 0 && hp < lastHp) shakeTimer = 0.2f;
            lastHp = hp;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            UpdateRoundText();

            // 동전·다이아: 늘면 잠깐 커짐
            if (coinIcon != null) coinIcon.localScale = Vector3.one * (now - coinPopAt < 0.12f ? 1.25f : 1f);
            if (diamondIcon != null) diamondIcon.localScale = Vector3.one * (now - gemPopAt < 0.12f ? 1.25f : 1f);

            // 콤보 숫자: 단계 색, 처치 순간 크게
            if (comboRoot != null && comboRoot.gameObject.activeSelf)
            {
                if (comboText != null) comboText.color = Combo.ColorOf(Combo.Tier);
                comboRoot.localScale = Vector3.one * (now - comboPopAt < PopSeconds ? 1.6f : 1f);
            }

            // 콤보 글자: 처음 크게 떴다가, 끝 무렵 서서히 옅어짐
            if (comboBannerRoot != null && comboBannerRoot.gameObject.activeSelf)
            {
                float t = now - comboBannerAt;
                if (t >= ComboBannerSeconds) comboBannerRoot.gameObject.SetActive(false);
                else
                {
                    comboBannerRoot.localScale = Vector3.one * (t < 0.1f ? 1.5f : 1f);
                    float a = t > ComboBannerSeconds * 0.6f ? 1f - (t - ComboBannerSeconds * 0.6f) / (ComboBannerSeconds * 0.4f) : 1f;
                    if (comboBanner != null) comboBanner.color = new Color(comboBannerColor.r, comboBannerColor.g, comboBannerColor.b, a);
                    foreach (var s in comboBannerRoot.GetComponentsInChildren<TMP_Text>())
                        if (s != comboBanner) s.alpha = 0.85f * a;
                }
            }

            // ROUND·BONUS 글자
            if (bannerTimer > 0f && bannerRoot != null)
            {
                bannerTimer -= Time.deltaTime;
                if (bannerTimer <= 0f) bannerRoot.gameObject.SetActive(false);
                else
                {
                    float t = bannerDuration - bannerTimer;
                    bannerRoot.localScale = Vector3.one * (t < 0.1f ? 1.5f : 1f);
                    foreach (var s in bannerRoot.GetComponentsInChildren<TMP_Text>()) s.alpha = Mathf.Clamp01(bannerTimer / 0.4f) * (s == banner ? 1f : 0.85f);
                }
            }

            // 보스 체력(여러 마리면 합쳐서)
            if (bossRoot != null && bossRoot.activeSelf && waves != null)
            {
                int hp = waves.BossHpTotal, max = waves.BossMaxHpTotal;
                if (bossBar != null) bossBar.Value = max > 0 ? Mathf.Clamp01((float)hp / max) : 0f;
                if ((hp != shownBossHp || max != shownBossMax) && bossHp != null)
                {
                    shownBossHp = hp; shownBossMax = max;
                    bossHp.text = hp + "/" + max;
                }
            }

            // 지구 체력 바 떨림(도트 1칸씩 좌우)
            if (shakeTimer > 0f && earthBarRoot != null)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                float dx = shakeTimer > 0f ? (Mathf.FloorToInt(shakeTimer * 40f) % 2 == 0 ? 6f : -6f) : 0f;
                earthBarRoot.anchoredPosition = earthBarHome + new Vector2(dx, 0f);
            }
        }
    }
}
