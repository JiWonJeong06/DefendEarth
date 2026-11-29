using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 공사 중 다리(11/29 프리팹 UI 3단계): 옛 코드 창(ModalPanel, 게임 그림으로 그린 창)이 맨 위에 열려 있으면
    /// Canvas 버튼이 눌리지 않게 막는다. 옛 창이 다 없어지면(6단계) 이 부품도 지운다. UICanvas에 붙인다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UILegacyGuard : MonoBehaviour
    {
        private CanvasGroup group;

        private void Awake() => group = GetComponent<CanvasGroup>();

        private void Update()
        {
            int top = UiLayer.Current;
            bool legacyOnTop = top != 0 && !UIPanel.IsPanelLayer(top);
            group.blocksRaycasts = !legacyOnTop;
        }
    }
}
