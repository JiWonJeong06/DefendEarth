using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>출격 준비 창의 한 묶음(직업 또는 UFO): &lt; 이름 &gt; / 설명 / 상태 버튼(가짐·Lv 필요·해금·스킨 사기).</summary>
    public sealed class LaunchSection : MonoBehaviour
    {
        public Button prev;
        public Button next;
        public TMP_Text title;
        public TMP_Text desc;
        public Button action;
        public TMP_Text actionLabel;
    }
}
