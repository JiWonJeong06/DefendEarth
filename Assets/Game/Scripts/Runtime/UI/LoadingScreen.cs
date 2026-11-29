using UnityEngine;
using UnityEngine.SceneManagement;

namespace BouncyUFO
{
    /// <summary>
    /// 로딩: 다음 씬(보통 게임)을 뒤에서 불러오는 동안 가운데에서 지구가 자전하고, 아래 막대가 찬다.
    /// 너무 빨리 지나가 깜빡이지 않게 최소 시간만큼은 보여 준다.
    /// 11/29 프리팹 UI 2단계: 글자·막대·팁은 Canvas 프리팹(Loading_UI)에서 고친다. 별·지구(게임 그림)는 아직 코드가 만든다.
    /// </summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        // 지구 자리(기준 픽셀, 플레이 영역 가운데가 0)
        private const float EarthY = 36f;
        private const float EarthRadius = 44f;

        [SerializeField] private float minimumSeconds = 0.8f;
        [Tooltip("장면의 Loading_UI(메뉴 UI 공사 > 2가 연결)")]
        [SerializeField] private LoadingView view;

        private AsyncOperation op;
        private float startedAt;

        private static float U(float px) => PlayArea.Config.PixelsToUnits(px);

        private void Start()
        {
            StarField.Create(transform, 40);

            var earth = EarthGlobe.CreateWhole("Earth", transform, SortOrder.Earth, EarthRadius);
            earth.transform.position = new Vector3(0f, U(EarthY), 0f);

            if (view == null) view = FindAnyObjectByType<LoadingView>(FindObjectsInactive.Include);
            if (view == null) Debug.LogError("[Bouncy UFO] Loading_UI가 장면에 없어요. 메뉴 Bouncy UFO > UI 공사 > 2를 눌러 주세요.");
            if (view != null && view.bar != null) view.bar.Value = 0f;
            if (view != null && view.tip != null) view.tip.Key = view.tipPrefix + Random.Range(1, Mathf.Max(1, view.tipCount) + 1);

            startedAt = Time.unscaledTime;
            op = SceneManager.LoadSceneAsync(SceneFlow.LoadingTarget);
            if (op != null) op.allowSceneActivation = false;
        }

        private void Update()
        {
            float elapsed = Time.unscaledTime - startedAt;
            float loadK = op != null ? Mathf.Clamp01(op.progress / 0.9f) : 1f;
            float k = Mathf.Min(loadK, Mathf.Clamp01(elapsed / minimumSeconds));
            if (view != null && view.bar != null) view.bar.Value = k;

            if (op != null && k >= 1f && loadK >= 1f) op.allowSceneActivation = true;
        }
    }
}
