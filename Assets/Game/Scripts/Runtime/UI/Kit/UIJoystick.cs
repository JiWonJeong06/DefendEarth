using UnityEngine;
using UnityEngine.EventSystems;

namespace BouncyUFO
{
    /// <summary>
    /// 좌우 조이스틱(11/29 프리팹 UI 4단계). 이 오브젝트의 Image(투명해도 됨)가 누르는 칸이다.
    /// 칸 안에서 누른 손가락은 칸 밖으로 나가도 계속 따라간다(손가락마다 따로). 손잡이(knob)는 좌우로만 travel만큼 움직인다.
    /// </summary>
    public sealed class UIJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Tooltip("움직이는 손잡이")]
        public RectTransform knob;
        [Tooltip("손잡이가 움직이는 최대 거리(UI 단위, 60 = 도트 10칸)")]
        public float travel = 60f;
        [Tooltip("이보다 적게 기울이면 0")]
        [Range(0f, 0.5f)] public float deadZone = 0.15f;

        /// <summary>-1(왼쪽) ~ 1(오른쪽).</summary>
        public float Axis { get; private set; }

        private int pointer = int.MinValue;
        private Camera eventCamera;

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != int.MinValue) return;
            pointer = e.pointerId;
            eventCamera = e.pressEventCamera;
            Follow(e.position);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == pointer) Follow(e.position);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            pointer = int.MinValue;
            Axis = 0f;
            MoveKnob();
        }

        private void OnDisable()
        {
            pointer = int.MinValue;
            Axis = 0f;
            MoveKnob();
        }

        private void Follow(Vector2 screen)
        {
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, eventCamera, out var local)) return;
            Vector2 center = rt.rect.center;
            float a = Mathf.Clamp((local.x - center.x) / Mathf.Max(1f, travel), -1f, 1f);
            Axis = Mathf.Abs(a) < deadZone ? 0f : a;
            MoveKnob();
        }

        /// <summary>손잡이 자리(키보드로 움직일 때도 MoveButtons가 부른다).</summary>
        public void MoveKnob(float? axis = null)
        {
            if (knob == null) return;
            float x = (axis ?? Axis) * travel;
            knob.anchoredPosition = new Vector2(Mathf.Round(x / 6f) * 6f, knob.anchoredPosition.y); // 도트 1칸(6) 단위
        }
    }
}
