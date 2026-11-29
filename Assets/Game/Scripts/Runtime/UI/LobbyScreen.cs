using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BouncyUFO
{
    /// <summary>
    /// 로비: 우주 배경 가운데에 고른 UFO가 크게 떠 있고 돔 안에 조종사(LobbyUfo). 누르면 통 튐.
    /// 11/29 프리팹 UI 3단계: 화면 UI(Lobby_UI)와 모든 창(확인·닉네임·프로필·꾸미기·순위표·출격 준비·설정·크레딧·도감)은
    /// Canvas 프리팹 → 장면에서 손으로 고친다. 뒤로 가기(안드로이드 뒤로 버튼)는 열린 창부터 닫는다.
    /// </summary>
    public sealed class LobbyScreen : MonoBehaviour
    {

        [Tooltip("장면의 Lobby_UI(메뉴 UI 공사 > 3-1이 연결)")]
        [SerializeField] private LobbyView view;

        private LobbyUfo lobbyUfo;
        private TapInput input;

        private UIConfirmPanel quitConfirm;
        private UINicknamePanel nicknamePanel;
        private UIProfilePanel profile;
        private UICustomizePanel customize;
        private UIRankingPanel ranking;

        private UISettingsPanel settings;
        private UIEncyclopediaPanel dex;
        private UILaunchPanel launch;

        private void Start()
        {
            StarField.Create(transform, 30);

            // 가운데: 큰 UFO + 조종사, 뒤에 작은 지구
            var earth = EarthGlobe.CreateWhole("Earth", transform, SortOrder.Background + 2, 12f);
            earth.transform.position = new Vector3(PlayArea.Config.PixelsToUnits(-48f), PlayArea.Config.PixelsToUnits(52f), 0f);
            lobbyUfo = LobbyUfo.Create(transform, new Vector2(0f, -24f));
            input = TapInput.Main;
            if (input != null) input.Pressed += OnPressed;

            if (view == null) view = FindAnyObjectByType<LobbyView>(FindObjectsInactive.Include);
            if (view == null) Debug.LogError("[Bouncy UFO] Lobby_UI가 장면에 없어요. 메뉴 Bouncy UFO > UI 공사 > 3-1을 눌러 주세요.");
            quitConfirm = UIPanel.Find<UIConfirmPanel>();
            nicknamePanel = UIPanel.Find<UINicknamePanel>();
            profile = UIPanel.Find<UIProfilePanel>();
            customize = UIPanel.Find<UICustomizePanel>();
            ranking = UIPanel.Find<UIRankingPanel>();

            settings = UIPanel.Find<UISettingsPanel>();
            dex = UIPanel.Find<UIEncyclopediaPanel>();
            launch = UIPanel.Find<UILaunchPanel>();
            if (settings == null || dex == null || launch == null) Debug.LogError("[Bouncy UFO] 출격 준비·설정·도감 창이 장면에 없어요. 메뉴 Bouncy UFO > UI 공사 > 3-2를 눌러 주세요.");
            if (launch != null) launch.Changed += () => { Refresh(); lobbyUfo.Refresh(); };
            if (settings != null) settings.Closed += Refresh; // 닉네임을 바꿨을 수 있다

            if (profile != null)
            {
                profile.Closed += Refresh;
                if (customize != null) profile.CustomizeRequested += customize.Open;
            }
            if (customize != null) customize.Closed += () => { Refresh(); lobbyUfo.Refresh(); };

            if (view != null)
            {
                if (view.profileCard != null && profile != null) view.profileCard.onClick.AddListener(profile.Open);
                if (view.ranking != null && ranking != null) view.ranking.onClick.AddListener(ranking.Open);
                if (view.settings != null && settings != null) view.settings.onClick.AddListener(settings.Open);
                if (view.dex != null && dex != null) view.dex.onClick.AddListener(dex.Open);
                if (view.start != null) view.start.onClick.AddListener(OpenLaunch);
            }

            Refresh();

            // 처음엔 타이틀 → 튜토리얼 → 여기. 아직 닉네임이 없으면 지금 정한다(취소 없음)
            if (!Nickname.IsSet && nicknamePanel != null) nicknamePanel.Ask(false, _ => Refresh());
        }

        private void Refresh()
        {
            if (view == null) return;
            var d = SaveSystem.Data;
            var acc = Account.FromTotal(d.accountXp);
            if (view.pilot != null) view.pilot.Refresh();
            if (view.nickname != null) view.nickname.text = Nickname.IsSet ? Nickname.Current : "-";
            if (view.level != null) view.level.text = "Lv " + acc.level;
            if (view.xpBar != null) view.xpBar.Value = acc.need > 0 ? Mathf.Clamp01((float)acc.xp / acc.need) : 0f;
            if (view.gold != null) view.gold.text = d.gold.ToString();
        }

        private void OnDestroy()
        {
            if (input != null) input.Pressed -= OnPressed;
        }

        /// <summary>가운데 UFO를 누르면 통 튄다(창이 열렸거나 UI 버튼 위면 무시).</summary>
        private void OnPressed(Vector2 screen)
        {
            if (lobbyUfo == null || UiLayer.Current != 0 || PixelButton.AnyAt(screen)) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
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
            if (launch != null) launch.Redraw();
        }

        private void OnLanguageChanged() { if (lobbyUfo != null) Refresh(); }

        /// <summary>출격 준비(스테이지·직업·UFO 고르기). 튜토리얼은 여기서 시작하지 않는다(처음 켤 때 타이틀 또는 설정에서만).</summary>
        private void OpenLaunch()
        {
            if (launch != null && !launch.IsOpen) launch.Open();
        }

        private void Update()
        {
            // 안드로이드 뒤로 버튼(= Esc): 맨 위 창부터 닫고, 열린 창이 없으면 "게임을 종료할까요?"
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (nicknamePanel != null && nicknamePanel.IsOpen && !nicknamePanel.CanCancel) return; // 처음 닉네임은 꼭 정해야 함
            if (UIPanel.BackAll()) return;
            if (quitConfirm != null) quitConfirm.Ask("ui.quit_confirm", AppQuit.Now);
        }
    }
}
