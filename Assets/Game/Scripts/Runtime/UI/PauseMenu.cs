using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 게임 중 일시정지(11/29 프리팹 UI 4-2, 프리팹 Pause_UI의 맨 위에 붙음):
    /// 오른쪽 위 일시정지 버튼(또는 안드로이드 뒤로 버튼, 앱이 뒤로 가면 자동) → 창(계속하기 / 설정 / 나가기).
    /// 나가기는 판을 끝내고 결과로(기록·골드·경험치는 그대로 인정). 설정은 같은 장면의 Settings_UI(게임용: inLobby 끔).
    /// 지구가 함락되면 결과로 넘어가기 전 fallen(붉은 화면 + 글자)을 잠깐 보여 준다.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        public Button pauseButton;
        public UIPanel panel;
        public Button resume;
        public Button settingsButton;
        public Button quit;
        [Tooltip("지구 함락 때 보여 줄 것(처음엔 꺼 둠)")]
        public GameObject fallen;

        private UISettingsPanel settings;
        private bool paused;

        private void Start()
        {
            settings = UIPanel.Find<UISettingsPanel>();
            if (settings != null) settings.inLobby = false; // 게임 중: 튜토리얼·데이터 초기화·게임 종료 숨김
            if (pauseButton != null) pauseButton.onClick.AddListener(Open);
            if (resume != null) resume.onClick.AddListener(Close);
            if (settingsButton != null && settings != null) settingsButton.onClick.AddListener(settings.Open);
            if (quit != null) quit.onClick.AddListener(Quit);
            if (panel != null) panel.Closed += OnPanelClosed;
            if (fallen != null) fallen.SetActive(false);
            if (GameSession.Instance != null) GameSession.Instance.Finished += ShowFallen;
        }

        private void OnDestroy()
        {
            if (GameSession.Instance != null) GameSession.Instance.Finished -= ShowFallen;
        }

        private void ShowFallen(RunResult r)
        {
            if (r.quit || fallen == null) return; // 나가기는 바로 넘어감
            fallen.SetActive(true);
            transform.SetAsLastSibling(); // Pause_UI를 Canvas 맨 위로
            fallen.transform.SetAsLastSibling();
        }

        private bool CanPause
        {
            get
            {
                var s = GameSession.Instance;
                return s != null && s.IsPlaying && !s.IsPaused && !paused && panel != null;
            }
        }

        public void Open()
        {
            if (!CanPause) return;
            paused = true;
            GameSession.Instance.Pause();
            panel.Open();
        }

        private void Close()
        {
            if (settings != null && settings.IsOpen) settings.Close();
            if (panel != null) panel.Close(); // OnPanelClosed에서 다시 움직인다
        }

        private void OnPanelClosed()
        {
            if (!paused) return;
            paused = false;
            GameSession.Instance?.Resume();
        }

        private void Quit()
        {
            if (settings != null && settings.IsOpen) settings.Close();
            paused = false;
            if (panel != null) panel.Close();
            var s = GameSession.Instance;
            if (s == null) return;
            s.Resume();
            s.Quit();
        }

        private void Update()
        {
            var s = GameSession.Instance;
            if (pauseButton != null)
            {
                bool playing = s != null && s.IsPlaying;
                if (pauseButton.gameObject.activeSelf != playing) pauseButton.gameObject.SetActive(playing);
                pauseButton.interactable = playing && (!s.IsPaused || paused);
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                // 안드로이드 뒤로 버튼: 맨 위 창부터 닫고(일시정지 창을 닫으면 계속하기), 열린 창이 없으면 일시정지
                if (!UIPanel.BackAll()) Open();
            }
        }

        // 홈 버튼 등으로 앱이 뒤로 가면 자동으로 멈춘다
        private void OnApplicationPause(bool pause)
        {
            if (pause) Open();
        }
    }
}
