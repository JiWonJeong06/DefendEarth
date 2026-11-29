using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>상점 증강 카드 한 장: 테두리(카드 색)·안쪽·아이콘·이름·설명·단계 점·가격 버튼(다이아 + 숫자 / 팔림).</summary>
    public sealed class ShopCard : MonoBehaviour
    {
        public Image frame;
        public Image icon;
        public TMP_Text title;
        public TMP_Text desc;
        [Tooltip("단계 점(가장 많은 단계 수만큼, 남는 건 꺼짐)")]
        public Image[] pips = new Image[0];
        public Button buy;
        public Image priceGem;
        public TMP_Text priceLabel;
        [HideInInspector] public CardDefinition card;
        [HideInInspector] public bool sold;
    }
}
