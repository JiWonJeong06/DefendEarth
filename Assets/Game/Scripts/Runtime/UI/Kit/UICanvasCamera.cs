using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// Canvas를 카메라 방식(Screen Space - Camera)으로 쓸 때, 장면의 메인 카메라를 자동으로 연결한다(11/29 사용자 결정).
    /// 프리팹은 장면의 카메라를 미리 가리킬 수 없어서, 장면에 놓이면(편집 중에도) Main Camera를 찾아 넣는다.
    /// Plane Distance = 카메라 앞 거리(게임 그림보다 앞에 오게 작게), Sorting Order = 그림 순서(게임 물체보다 위).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Canvas))]
    public sealed class UICanvasCamera : MonoBehaviour
    {
        [Tooltip("카메라 앞 거리(유닛). 카메라 Near Clip(0.3)보다 크게")]
        [SerializeField] private float planeDistance = 5f;

        private Canvas canvas;

        private void OnEnable() => Attach();

        private void Update()
        {
            if (canvas == null || canvas.worldCamera == null) Attach();
        }

        private void Attach()
        {
            if (canvas == null) canvas = GetComponent<Canvas>();
            if (canvas.renderMode != RenderMode.ScreenSpaceCamera) return;
            if (canvas.worldCamera == null) canvas.worldCamera = Camera.main;
            canvas.planeDistance = planeDistance;
        }
    }
}
