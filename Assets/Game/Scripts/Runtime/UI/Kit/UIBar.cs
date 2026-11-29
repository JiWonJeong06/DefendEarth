using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 막대(지구 체력·로딩·경험치·보스 체력, 11/29 프리팹 UI). 채움(Fill)의 오른쪽 끝을 값만큼 줄인다.
    /// 채움은 9칸 늘리기 그림이라 짧아져도 둥근 끝 모양이 그대로다. Value는 0~1.
    /// </summary>
    public sealed class UIBar : MonoBehaviour
    {
        [Tooltip("채움(틀 안쪽에 꽉 차게 둔 RectTransform)")]
        [SerializeField] private RectTransform fill;
        [Range(0f, 1f)] [SerializeField] private float value = 1f;

        public float Value
        {
            get => value;
            set { this.value = Mathf.Clamp01(value); Apply(); }
        }

        private void OnEnable() => Apply();
        private void OnValidate() => Apply(false); // Inspector에서 값을 바꾸면 바로 보이게(켜고 끄기는 실행 중에만)

        private void Apply(bool toggle = true)
        {
            if (fill == null) return;
            fill.anchorMax = new Vector2(value, fill.anchorMax.y);
            if (toggle) fill.gameObject.SetActive(value > 0.001f);
        }
    }
}
