using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 튜토리얼 화면 프리팹(Tutorial_UI)의 연결표(11/29 프리팹 UI 4-2). Canvas 바로 아래(화면 전체).
    /// - dims(4장): 강조할 곳만 뚫고 나머지를 어둡게(뒤 버튼도 막음). frames(4장): 강조 네모 노란 테두리.
    /// - 글 상자(box·text·arrow): 한 글자씩 타이핑, 다 나오면 ▼. 강조한 것이 아래면 boxYHigh, 위면 boxYLow 자리.
    /// - hint: 해 볼 것 안내(화면 아래쪽), skip: 건너뛰기 버튼.
    /// 튜토리얼이 아닐 때는 TutorialDirector가 통째로 끈다.
    /// </summary>
    public sealed class TutorialView : MonoBehaviour
    {
        public Image[] dims = new Image[4];
        public Image[] frames = new Image[4];
        public RectTransform box;
        public TMP_Text text;
        public TMP_Text arrow;
        public float boxYHigh = 240f;
        public float boxYLow = -216f;
        public TMP_Text hint;
        public Button skip;
        [Tooltip("강조 테두리 두께(UI 단위, 6 = 도트 1칸)")]
        public float frameThickness = 6f;
    }
}
