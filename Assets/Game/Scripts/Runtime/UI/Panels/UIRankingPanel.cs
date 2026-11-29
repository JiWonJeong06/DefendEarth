using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 순위표(11/29 프리팹 UI, 프리팹 Ranking_UI): 이 기기 최고 기록 TOP 10, 라운드마다 따로(< 1-1 >).
    /// 줄(RankingRow)은 rows에 넣은 만큼 보인다(10개). 1등 금색, 2·3등 밝게, 나머지 회색.
    /// 온라인 순위표는 Google Play 게임즈로 나중에(SDK 추가 전 확인).
    /// </summary>
    public sealed class UIRankingPanel : UIPanel
    {
        public Button prev;
        public Button next;
        public TMP_Text roundLabel;
        public RankingRow[] rows = new RankingRow[0];
        public TMP_Text empty;
        public Color firstColor = new Color(1f, 0.86f, 0.4f);
        public Color topColor = new Color(0.85f, 0.9f, 1f);
        public Color restColor = new Color(0.7f, 0.72f, 0.8f);

        private int round;

        protected override void Awake()
        {
            base.Awake();
            if (prev != null) prev.onClick.AddListener(() => Browse(-1));
            if (next != null) next.onClick.AddListener(() => Browse(1));
        }

        private void Browse(int delta)
        {
            round = ((round + delta) % Stages.TotalRounds + Stages.TotalRounds) % Stages.TotalRounds;
            Show();
        }

        protected override void OnOpened()
        {
            round = Mathf.Clamp(SaveSystem.Data.selectedRound, 0, Stages.TotalRounds - 1);
            Show();
        }

        private void Show()
        {
            if (roundLabel != null) roundLabel.text = Stages.Label(round);
            var list = SaveSystem.RoundScores(round);
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                if (r == null) continue;
                bool on = i < list.Count;
                r.gameObject.SetActive(on);
                if (!on) continue;
                var color = i == 0 ? firstColor : i < 3 ? topColor : restColor;
                string date = list[i].date ?? "-";
                Set(r.rank, (i + 1).ToString(), color);
                Set(r.score, list[i].score.ToString(), color);
                Set(r.date, date.Length >= 10 ? date.Substring(5) : date, color); // "11-28"
            }
            if (empty != null) empty.gameObject.SetActive(list.Count == 0);
        }

        private static void Set(TMP_Text t, string s, Color c)
        {
            if (t == null) return;
            t.text = s;
            t.color = c;
        }
    }
}
