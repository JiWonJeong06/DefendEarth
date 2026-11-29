using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 설정 창(11/29 프리팹 UI 3-2, 프리팹 Settings_UI). 위쪽 탭 4개:
    /// [게임] 화면 흔들림·빛 효과 줄이기·진동·버튼 위치 바꾸기·가이드선·튜토리얼 하기 / [소리] 소리 켜기·볼륨(슬라이더) /
    /// [계정] 닉네임 바꾸기·언어·데이터 초기화 / [정보] 크레딧·버전·게임 종료.
    /// inLobby가 꺼져 있으면(게임 중 일시정지용, 4단계) 튜토리얼·데이터 초기화·게임 종료를 숨긴다.
    /// 닉네임·확인·크레딧 창은 같은 장면의 Nickname_UI·Confirm_UI·Credits_UI를 연다.
    /// </summary>
    public sealed class UISettingsPanel : UIPanel
    {
        [Tooltip("로비용이면 켬: 튜토리얼 하기·데이터 초기화·게임 종료가 보인다")]
        public bool inLobby = true;

        [Header("탭(게임·소리·계정·정보)")]
        public Button[] tabButtons = new Button[4];
        public GameObject[] tabPages = new GameObject[4];
        public Color tabOn = new Color(0.3f, 0.4f, 0.7f);
        public Color tabOff = new Color(0.2f, 0.24f, 0.4f);

        [Header("게임")]
        public UISwitch shake;
        public UISwitch reduceGlow;
        public UISwitch vibration;
        public UISwitch swapControls;
        public UISwitch guide;
        public Button tutorial;

        [Header("소리")]
        public UISwitch sound;
        public Slider volume;

        [Header("계정")]
        public TMP_Text nickname;
        public Button rename;
        [Tooltip("한국어·English·日本語 순서")]
        public Button[] languages = new Button[3];
        public Color languageOn = new Color(0.35f, 0.75f, 0.45f);
        public Color languageOff = new Color(0.3f, 0.4f, 0.7f);
        public Button reset;

        [Header("정보")]
        public Button credits;
        public TMP_Text version;
        public Button quitGame;

        private int currentTab;
        private bool refreshing;

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int index = i;
                if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => ShowTab(index));
            }
            Bind(shake, () => SaveSystem.Data.screenShake = !SaveSystem.Data.screenShake);
            Bind(reduceGlow, () => SaveSystem.Data.reduceGlow = !SaveSystem.Data.reduceGlow);
            Bind(vibration, () =>
            {
                SaveSystem.Data.vibration = !SaveSystem.Data.vibration;
                Haptics.Pulse(40, 0.7f); // 켰으면 바로 한 번 울려서 느낌을 보여 준다
            });
            Bind(swapControls, () => SaveSystem.Data.swapControls = !SaveSystem.Data.swapControls);
            Bind(guide, () => SaveSystem.Data.hideGuide = !SaveSystem.Data.hideGuide);
            Bind(sound, () => SaveSystem.Data.sound = !SaveSystem.Data.sound);
            if (tutorial != null) tutorial.onClick.AddListener(StartTutorial);

            if (volume != null)
            {
                volume.minValue = 0f;
                volume.maxValue = 1f;
                volume.onValueChanged.AddListener(v => { if (!refreshing) SaveSystem.Data.volume = v; });
                var rel = volume.GetComponent<UISliderRelease>();
                if (rel != null) rel.Released += v => { SaveSystem.Data.volume = v; SaveSystem.Save(); Sound.Play(Sfx.Coin); };
            }

            if (rename != null) rename.onClick.AddListener(() =>
            {
                var nick = Find<UINicknamePanel>();
                if (nick != null) nick.Ask(true, _ => RefreshAll());
            });
            for (int i = 0; i < languages.Length; i++)
            {
                int index = i;
                if (languages[i] != null) languages[i].onClick.AddListener(() => SetLanguage(index));
            }
            if (reset != null) reset.onClick.AddListener(AskReset);
            if (credits != null) credits.onClick.AddListener(() => { var c = Find<UICreditsPanel>(); if (c != null) c.Open(); });
            if (quitGame != null) quitGame.onClick.AddListener(() => Ask("ui.quit_confirm", AppQuit.Now));
        }

        private void Bind(UISwitch s, System.Action change)
        {
            if (s == null) return;
            s.Button.onClick.AddListener(() =>
            {
                change();
                SaveSystem.Save();
                RefreshAll();
            });
        }

        private static void Ask(string key, System.Action yes)
        {
            var confirm = Find<UIConfirmPanel>();
            if (confirm != null) confirm.Ask(key, yes); else yes();
        }

        protected override void OnOpened()
        {
            if (tutorial != null) tutorial.gameObject.SetActive(inLobby);
            if (reset != null) reset.gameObject.SetActive(inLobby);
            if (quitGame != null) quitGame.gameObject.SetActive(inLobby);
            if (version != null) version.text = "Bouncy UFO  v" + Application.version + " demo";
            ShowTab(currentTab);
        }

        private void ShowTab(int index)
        {
            currentTab = index;
            for (int i = 0; i < tabPages.Length; i++)
                if (tabPages[i] != null) tabPages[i].SetActive(i == index);
            for (int i = 0; i < tabButtons.Length; i++)
            {
                var img = tabButtons[i] != null ? tabButtons[i].targetGraphic as Image : null;
                if (img != null) img.color = i == index ? tabOn : tabOff;
            }
            RefreshAll();
        }

        /// <summary>튜토리얼을 지금 바로 한다. 게임 중이면 판을 끝내도 되는지 먼저 묻는다(기록·골드는 저장).</summary>
        private void StartTutorial()
        {
            var session = GameSession.Instance;
            if (session != null && session.IsPlaying) Ask("ui.settings.tutorial_confirm", session.LeaveForTutorial);
            else SceneFlow.StartTutorial();
        }

        /// <summary>데이터 초기화: 되돌릴 수 없으니 두 번 묻는다. 예 → 모든 저장(설정 포함)을 지우고 타이틀로.</summary>
        private void AskReset()
        {
            Ask("ui.settings.reset_confirm1", () => Ask("ui.settings.reset_confirm2", () =>
            {
                SaveSystem.ResetAll();
                Localization.SetLanguage(SaveSystem.Data.language);
                SceneFlow.GoTitle();
            }));
        }

        private void SetLanguage(int index)
        {
            SaveSystem.Data.language = index;
            SaveSystem.Save();
            Localization.SetLanguage(index);
            RefreshAll();
        }

        private void RefreshAll()
        {
            var d = SaveSystem.Data;
            int current = (int)Localization.Current;
            for (int i = 0; i < languages.Length; i++)
            {
                var img = languages[i] != null ? languages[i].targetGraphic as Image : null;
                if (img != null) img.color = i == current ? languageOn : languageOff;
            }
            if (shake != null) shake.Set(d.screenShake);
            if (reduceGlow != null) reduceGlow.Set(d.reduceGlow);
            if (vibration != null) vibration.Set(d.vibration);
            if (swapControls != null) swapControls.Set(d.swapControls);
            if (guide != null) guide.Set(!d.hideGuide);
            if (sound != null) sound.Set(d.sound);
            if (volume != null)
            {
                refreshing = true;
                volume.SetValueWithoutNotify(d.volume);
                refreshing = false;
            }
            if (nickname != null) nickname.text = Nickname.IsSet ? Nickname.Current : "-";
        }
    }
}
