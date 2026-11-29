using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 결과 화면 프리팹(Result_UI)의 연결표. 값은 ResultScene이 판 결과(SceneFlow.LastResult)로 채운다.
    /// 값 글자 색은 코드가 정한다(콤보 색·골드 색 등). 나머지 모양은 프리팹에서 고친다.
    /// </summary>
    public sealed class ResultView : MonoBehaviour
    {
        public TMP_Text title;
        public TMP_Text newRecord;
        public TMP_Text score;
        public ResultRow best, round, time, combo;
        public ResultRow meteorGold, stageGold, clearGold, totalGold, walletGold;
        public ResultRow xp;
        public TMP_Text level;
        public UIBar xpBar;
        public TMP_Text levelUp;
        public TMP_Text unlocked;
        [Tooltip("조종사 얼굴이 놓일 자리(얼굴은 게임 그림이라 Canvas 위에 따로 그린다)")]
        public RectTransform pilotAnchor;
        [Tooltip("조종사 얼굴 배율(도트 정수 배)")]
        public int pilotScale = 1;
        public Button retry;
        public Button lobby;
    }
}
