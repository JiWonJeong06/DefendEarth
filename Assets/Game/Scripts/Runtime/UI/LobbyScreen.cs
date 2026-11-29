using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BouncyUFO
{
    /// <summary>
    /// 로비(11/28 변경: 달 마을·꾸미기 삭제): 우주 배경 가운데에 고른 UFO가 크게 떠 있고 돔 안에 조종사(내 캐릭터)가 탔다(LobbyUfo).
    /// 위: 프로필 카드(누르면 프로필 창)·골드, 오른쪽 위 세로 아이콘(순위표·설정). 아래: 시작 버튼만(→ 출격 준비).
    /// 뒤로 가기(안드로이드 뒤로 버튼)는 열린 창부터 닫는다.
    /// </summary>
    public sealed class LobbyScreen : MonoBehaviour
    {
        private const int PanelOrder = SortOrder.Overlay;

        private PilotView pilot;
        private TextMeshPro level;
        private TextMeshPro nickname;
        private TextMeshPro gold;
        private Transform xpFill;
        private float xpWidth;
        private float xpLeft;
        private LobbyUfo lobbyUfo;
        private TapInput input;

        private CustomizePanel customize;
        private LeaderboardPanel ranking;
        private SettingsPanel settings;
        private EncyclopediaPanel dex;
        private ProfilePanel profile;
        private LaunchPanel launch;
        private ConfirmPanel quitConfirm;

        private GameConfig Config => PlayArea.Config;
        private float U(float px) => Config.PixelsToUnits(px);

        private void Start()
        {
            var a = GameAssets.Instance;
            float px = a.pixelSprite.bounds.size.x;
            StarField.Create(transform, 30);

            // 위: 프로필(캐릭터 + 닉네임 / 계정 레벨 + 경험치 바). 누르면 프로필 창
            var card = PixelButton.Create("ProfileCard", transform,
                new Vector2(-Config.playAreaPixels.x * 0.5f + 55f, Config.playAreaPixels.y * 0.5f - 22f), new Vector2(106f, 40f),
                null, new Color(0.16f, 0.2f, 0.42f, 0.55f), SortOrder.Hud - 5, 0);
            pilot = PilotView.Create(transform, new Vector3(PlayArea.Left + U(16f), PlayArea.Top - U(22f), 0f), 1, SortOrder.Hud);
            // 1줄: 닉네임 (한글 8자 = 80픽셀까지, 골드 숫자와 겹치지 않게)
            nickname = GameText.Create("Nickname", transform, GameText.Style.Body, SortOrder.Hud + 2, TextAlignmentOptions.MidlineLeft, 84f);
            nickname.transform.position = new Vector3(PlayArea.Left + U(30f + 42f), PlayArea.Top - U(11f), 0f);
            // 2줄: "Lv 3" + 경험치 바
            level = GameText.Create("Level", transform, GameText.Style.Body, SortOrder.Hud + 2, TextAlignmentOptions.MidlineLeft, 30f);
            level.color = new Color(1f, 0.85f, 0.35f);
            level.transform.position = new Vector3(PlayArea.Left + U(30f + 15f), PlayArea.Top - U(23f), 0f);
            xpWidth = U(44f);
            xpLeft = PlayArea.Left + U(62f);
            var xpBack = a.CreateSprite("XpBack", a.pixelSprite, SortOrder.Hud, transform);
            xpBack.color = new Color(0.1f, 0.12f, 0.25f);
            xpBack.transform.localScale = new Vector3(xpWidth / px, U(3f) / px, 1f);
            xpBack.transform.position = new Vector3(xpLeft + xpWidth * 0.5f, PlayArea.Top - U(23f), 0f);
            var xf = a.CreateSprite("XpFill", a.pixelSprite, SortOrder.Hud + 1, xpBack.transform.parent);
            xf.color = new Color(0.6f, 1f, 0.7f);
            xpFill = xf.transform;
            xpFill.position = xpBack.transform.position;

            // 위 오른쪽: 골드
            var coin = a.CreateSprite("Coin", a.coinSprite, SortOrder.Hud, transform);
            coin.transform.position = new Vector3(PlayArea.Right - U(66f), PlayArea.Top - U(14f), 0f);
            gold = GameText.Create("Gold", transform, GameText.Style.Title, SortOrder.Hud + 2, TextAlignmentOptions.MidlineRight, 80f);
            gold.color = new Color(1f, 0.86f, 0.4f);
            gold.transform.position = new Vector3(PlayArea.Right - U(6f + 40f), PlayArea.Top - U(14f), 0f);

            // 가운데: 큰 UFO + 조종사, 뒤에 작은 지구
            var earth = EarthGlobe.CreateWhole("Earth", transform, SortOrder.Background + 2, 12f);
            earth.transform.position = new Vector3(U(-48f), U(52f), 0f);
            lobbyUfo = LobbyUfo.Create(transform, new Vector2(0f, -24f));
            input = TapInput.Main;
            if (input != null) input.Pressed += OnPressed;

            // 버튼
            var start = PixelButton.Create("Start", transform, new Vector2(0f, -142f), new Vector2(124f, 26f), "ui.start", new Color(0.3f, 0.75f, 0.45f), SortOrder.Hud, 0);
            start.Clicked += OpenLaunch;

            int panelBase = PanelOrder;
            customize = CustomizePanel.Create(transform, panelBase);
            ranking = LeaderboardPanel.Create(transform, panelBase);
            settings = SettingsPanel.Create(transform, panelBase, true);
            dex = EncyclopediaPanel.Create(transform, panelBase);
            profile = ProfilePanel.Create(transform, panelBase);
            card.Clicked += profile.Open;
            profile.Closed += () => { pilot.Refresh(); Refresh(); };
            profile.CustomizeRequested += customize.Open;
            quitConfirm = ConfirmPanel.Create(transform, panelBase + 60);
            customize.Closed += () => { pilot.Refresh(); lobbyUfo.Refresh(); };
            settings.Closed += Refresh; // 닉네임을 바꿨을 수 있다

            launch = LaunchPanel.Create(transform, panelBase);
            launch.Changed += () => { Refresh(); lobbyUfo.Refresh(); };

            // 오른쪽 위 세로 아이콘 버튼(11/27): 순위표·설정. 시작 버튼만 아래에.
            // 꾸미기는 프로필 창(왼쪽 위 프로필 카드)에서, UFO·직업은 시작 → 출격 준비에서.
            var a2 = GameAssets.Instance;
            IconButton("Ranking", a2.iconRanking, 0, new Color(0.35f, 0.55f, 0.9f), ranking.Open);
            IconButton("Settings", a2.iconSettings, 1, new Color(0.45f, 0.5f, 0.6f), settings.Open);
            IconButton("Dex", a2.iconDex, 2, new Color(0.35f, 0.7f, 0.55f), dex.Open); // 도감(11/29)

            Refresh();

            // 11/29: 처음엔 타이틀 → 튜토리얼 → 여기. 아직 닉네임이 없으면 지금 정한다(취소 없음)
            if (!Nickname.IsSet)
            {
                var ask = NicknamePanel.Create(transform, panelBase + 70);
                ask.Ask(false, _ => Refresh());
            }
        }

        private const float IconSizePx = 22f;   // 엄지로 누르기 좋은 크기(정사각형)
        private const float IconGapPx = 4f;

        /// <summary>오른쪽 위(골드 아래)에 정사각형 아이콘 버튼을 세로로 쌓는다. slot 0이 맨 위.</summary>
        private void IconButton(string name, Sprite icon, int slot, Color color, System.Action onClick)
        {
            float half = Config.playAreaPixels.x * 0.5f;
            float top = Config.playAreaPixels.y * 0.5f;
            var pos = new Vector2(half - 4f - IconSizePx * 0.5f, top - 30f - IconSizePx * 0.5f - slot * (IconSizePx + IconGapPx));
            var b = PixelButton.Create(name, transform, pos, new Vector2(IconSizePx, IconSizePx), null, color, SortOrder.Hud, 0);
            if (icon != null) GameAssets.Instance.CreateSprite("Icon", icon, SortOrder.Hud + 4, b.transform);
            b.Clicked += onClick;
        }

        private void Refresh()
        {
            var d = SaveSystem.Data;
            var acc = Account.FromTotal(d.accountXp);
            GameText.SetPlain(nickname, Nickname.IsSet ? Nickname.Current : "-");
            GameText.SetPlain(level, "Lv " + acc.level);
            float k = acc.need > 0 ? Mathf.Clamp01((float)acc.xp / acc.need) : 0f;
            float px = GameAssets.Instance.pixelSprite.bounds.size.x;
            xpFill.localScale = new Vector3(xpWidth * k / px, U(3f) / px, 1f);
            xpFill.position = new Vector3(xpLeft + xpWidth * k * 0.5f, PlayArea.Top - U(23f), 0f);
            GameText.SetPlain(gold, d.gold.ToString());
        }

        private void OnDestroy()
        {
            if (input != null) input.Pressed -= OnPressed;
        }

        /// <summary>가운데 UFO를 누르면 통 튄다.</summary>
        private void OnPressed(Vector2 screen)
        {
            if (lobbyUfo == null || UiLayer.Current != 0 || PixelButton.AnyAt(screen)) return;
            var cam = PlayAreaCamera.Main != null ? PlayAreaCamera.Main.Camera : null;
            if (cam == null) return;
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            if (lobbyUfo.Contains(w)) lobbyUfo.Poke();
        }

        private void OnEnable()
        {
            Localization.Changed += OnLanguageChanged;
            DevCheats.Changed += OnDevChanged;
        }

        private void OnDisable()
        {
            Localization.Changed -= OnLanguageChanged;
            DevCheats.Changed -= OnDevChanged;
        }

        /// <summary>개발 키(F1 골드)로 골드가 바뀌면 로비 숫자와 열린 창을 다시 그린다.</summary>
        private void OnDevChanged()
        {
            if (lobbyUfo == null) return;
            Refresh();
            if (launch.IsOpen) { launch.Close(); launch.Open(); }
        }
        private void OnLanguageChanged() { if (lobbyUfo != null) Refresh(); }

        /// <summary>출격 준비(스테이지·직업·UFO 고르기). 11/29: 튜토리얼은 여기서 시작하지 않는다(처음 켤 때 타이틀 또는 설정에서만).</summary>
        private void OpenLaunch()
        {
            if (!launch.IsOpen) launch.Open();
        }

        private void Update()
        {
            // 안드로이드 뒤로 버튼(= Esc): 맨 위 창부터 닫고, 열린 창이 없으면 "게임을 종료할까요?"
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (quitConfirm.IsOpen) quitConfirm.Close();
                else if (settings.Back()) { }
                else if (profile.Back()) { }
                else if (launch.IsOpen) launch.Close();
                else if (customize.IsOpen) customize.Close();
                else if (ranking.IsOpen) ranking.Close();
                else if (dex.IsOpen) dex.Close();
                else quitConfirm.Ask("ui.quit_confirm", AppQuit.Now);
            }
        }
    }
}
