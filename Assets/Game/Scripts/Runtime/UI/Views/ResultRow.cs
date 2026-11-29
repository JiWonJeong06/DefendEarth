using TMPro;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>결과 화면의 한 줄: 왼쪽 이름(UIText 번역 키) + 오른쪽 값(코드가 넣음).</summary>
    public sealed class ResultRow : MonoBehaviour
    {
        public TMP_Text label;
        public TMP_Text value;

        public void Set(string text, Color color)
        {
            if (value == null) return;
            value.text = text;
            value.color = color;
        }
    }
}
