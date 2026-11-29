using TMPro;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>로딩 화면 프리팹(Loading_UI)의 연결표: "로딩 중" 글자, 막대, 팁 한 줄(tip.1~5 중 무작위).</summary>
    public sealed class LoadingView : MonoBehaviour
    {
        public TMP_Text label;
        public UIBar bar;
        public UIText tip;
        [Tooltip("팁 번역 키 앞부분과 개수(tip.1 ~ tip.N)")]
        public string tipPrefix = "tip.";
        public int tipCount = 5;
    }
}
