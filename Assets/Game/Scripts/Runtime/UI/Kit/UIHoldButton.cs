using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BouncyUFO
{
    /// <summary>
    /// 누르고 있는 동안 켜지는 버튼(발사 버튼, 11/29 프리팹 UI 4단계). 이 오브젝트의 Image(투명해도 됨)가 누르는 칸.
    /// 손가락 여러 개를 따로 센다(조이스틱과 동시에 눌러도 됨). 누르는 동안 content가 도트 1칸 내려간다.
    /// </summary>
    public sealed class UIHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [Tooltip("누르는 동안 내려갈 것(글자 등)")]
        public RectTransform content;
        public float pressOffset = 6f;

        private readonly HashSet<int> pointers = new HashSet<int>();
        private Vector2 home;
        private bool homeSaved;

        public bool IsHeld => pointers.Count > 0;

        public void OnPointerDown(PointerEventData e) => pointers.Add(e.pointerId);
        public void OnPointerUp(PointerEventData e) => pointers.Remove(e.pointerId);

        private void OnDisable() => pointers.Clear();

        /// <summary>눌린 모양(키보드로 쏠 때도 MoveButtons가 부른다).</summary>
        public void ShowPressed(bool on)
        {
            if (content == null) return;
            if (!homeSaved) { home = content.anchoredPosition; homeSaved = true; }
            content.anchoredPosition = on ? home + new Vector2(0f, -pressOffset) : home;
        }
    }
}
