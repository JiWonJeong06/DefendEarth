using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 프로필 창(11/29 프리팹 UI, 프리팹 Profile_UI): 조종사, 닉네임(바꾸기), Lv·경험치, 기록(플레이 시간·판 수·최고 점수·최고 콤보), 꾸미기 버튼.
    /// 닉네임 바꾸기는 같은 장면의 Nickname_UI를 연다.
    /// </summary>
    public sealed class UIProfilePanel : UIPanel
    {
        public UIPilot pilot;
        public TMP_Text nickname;
        public Button rename;
        public TMP_Text level;
        public UIBar xpBar;
        public TMP_Text xpText;
        [Tooltip("기록 값 4개: 플레이 시간, 판 수, 최고 점수, 최고 콤보")]
        public TMP_Text playTime, runs, bestScore, bestCombo;
        public Button customize;

        /// <summary>"꾸미기"를 눌렀을 때(이 창은 닫힌다).</summary>
        public event Action CustomizeRequested;

        protected override void Awake()
        {
            base.Awake();
            if (rename != null) rename.onClick.AddListener(() =>
            {
                var nick = Find<UINicknamePanel>();
                if (nick != null) nick.Ask(true, _ => Refresh());
            });
            if (customize != null) customize.onClick.AddListener(() =>
            {
                Close();
                CustomizeRequested?.Invoke();
            });
        }

        protected override void OnOpened() => Refresh();

        public void Refresh()
        {
            var d = SaveSystem.Data;
            if (pilot != null) pilot.Refresh();
            if (nickname != null) nickname.text = Nickname.IsSet ? Nickname.Current : "-";

            var acc = Account.FromTotal(d.accountXp);
            if (level != null) level.text = "Lv " + acc.level;
            if (xpBar != null) xpBar.Value = acc.need > 0 ? Mathf.Clamp01((float)acc.xp / acc.need) : 0f;
            if (xpText != null) xpText.text = acc.xp + " / " + acc.need + " XP";

            int minutes = Mathf.FloorToInt(d.playSeconds / 60f);
            if (playTime != null) playTime.text = string.Format(Localization.Get("profile.time_hm"), minutes / 60, minutes % 60);
            if (runs != null) runs.text = d.totalRuns.ToString();
            if (bestScore != null) bestScore.text = d.bestScore.ToString();
            if (bestCombo != null) bestCombo.text = d.bestCombo.ToString();
        }
    }
}
