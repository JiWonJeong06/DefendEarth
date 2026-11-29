using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 노치·펀치홀을 피하는 영역(Safe Area, 11/29 프리팹 UI). Canvas 바로 아래 "SafeArea"에 붙이면
    /// 이 안에 둔 UI는 폰의 가려지는 부분을 피한다. 화면 크기·방향이 바뀌면 다시 맞춘다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private Rect last;
        private Vector2Int lastSize;

        private void OnEnable() => Fit();

        private void Update()
        {
            if (Screen.safeArea != last || lastSize.x != Screen.width || lastSize.y != Screen.height) Fit();
        }

        private void Fit()
        {
            var rt = (RectTransform)transform;
            last = Screen.safeArea;
            lastSize = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            rt.anchorMin = new Vector2(last.xMin / Screen.width, last.yMin / Screen.height);
            rt.anchorMax = new Vector2(last.xMax / Screen.width, last.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
