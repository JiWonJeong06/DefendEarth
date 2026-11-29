using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 버튼 손맛(11/29 프리팹 UI): 누르는 동안 글자·아이콘이 아래로 살짝(기본 6 = 도트 1칸) 내려가고, 누르면 딸깍 소리.
    /// 누른 모양 그림은 Button 컴포넌트의 Sprite Swap(Pressed Sprite)이 맡는다. Unity Button 옆에 붙인다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class UIButtonFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Tooltip("누르는 동안 아래로 내려갈 것(글자·아이콘). 비우면 첫 번째 자식")]
        [SerializeField] private RectTransform content;
        [Tooltip("누르는 동안 내려가는 거리(UI 단위, 6 = 도트 1칸)")]
        [SerializeField] private float pressOffset = 6f;
        [Tooltip("누르면 소리")]
        [SerializeField] private bool clickSound = true;

        private Button button;
        private Vector2 home;
        private bool down;

        private void Awake()
        {
            button = GetComponent<Button>();
            if (content == null && transform.childCount > 0) content = transform.GetChild(0) as RectTransform;
            if (content != null) home = content.anchoredPosition;
            if (clickSound) button.onClick.AddListener(() => Sound.Play(Sfx.Click));
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!button.interactable || content == null) return;
            down = true;
            content.anchoredPosition = home + new Vector2(0f, -pressOffset);
        }

        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) => Release();

        private void Release()
        {
            if (!down || content == null) return;
            down = false;
            content.anchoredPosition = home;
        }
    }
}
