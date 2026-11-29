using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 창(설정·순위표·상점 같은 팝업, 11/29 프리팹 UI). 프리팹의 맨 위에 붙인다.
    /// Open/Close로 켜고 끄며, 열릴 때 창이 통 튀어나온다. 뒤로 버튼(안드로이드)은 BackAll()로 맨 위 창부터 닫는다.
    /// 구조: 이 오브젝트(화면 전체) → Dim(뒤를 어둡게, 클릭 막음) → Window(창 그림·내용).
    /// </summary>
    public class UIPanel : MonoBehaviour
    {
        [Tooltip("창 본체(열릴 때 통 튀어나옴)")]
        [SerializeField] protected RectTransform window;
        [Tooltip("닫기 버튼(없어도 됨)")]
        [SerializeField] protected Button closeButton;
        [Tooltip("뒤를 눌러도 닫히게 할지")]
        [SerializeField] private bool closeOnDimClick;
        [Tooltip("시작할 때 열린 채로 둘지")]
        [SerializeField] private bool openOnStart;

        private static readonly List<UIPanel> OpenStack = new List<UIPanel>();
        private static readonly HashSet<int> PanelLayers = new HashSet<int>();
        private float popTime = -1f;
        private bool opening;
        private int layerId;

        /// <summary>이 층(UiLayer)이 Canvas 창의 것인지. 아니면 옛 코드 창이 맨 위(UILegacyGuard가 씀).</summary>
        public static bool IsPanelLayer(int id) => PanelLayers.Contains(id);

        /// <summary>마지막으로 창이 닫힌 프레임. 창 버튼을 뗀 그 터치를 화면 터치로 또 치지 않게 할 때 쓴다.</summary>
        public static int LastClosedFrame { get; private set; } = -10;

        /// <summary>방금(이번·지난 프레임) 창이 닫혔거나 창이 열려 있으면 true.</summary>
        public static bool BlocksScreenTap => OpenStack.Count > 0 || Time.frameCount - LastClosedFrame <= 1;

        /// <summary>장면(Canvas)에 놓인 창을 찾는다(꺼져 있어도).</summary>
        public static T Find<T>() where T : UIPanel => FindAnyObjectByType<T>(FindObjectsInactive.Include);

        public bool IsOpen => gameObject.activeSelf;
        public event Action Opened;
        public event Action Closed;

        protected virtual void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (closeOnDimClick)
            {
                var dim = transform.Find("Dim");
                if (dim != null)
                {
                    var b = dim.GetComponent<Button>() ?? dim.gameObject.AddComponent<Button>();
                    b.transition = Selectable.Transition.None;
                    b.onClick.AddListener(Close);
                }
            }
            if (!openOnStart && !opening) gameObject.SetActive(false); // 장면에서 켜 둔 채 저장해도 시작할 땐 닫힘
        }

        public virtual void Open()
        {
            if (IsOpen) return;
            opening = true; // 처음 켤 때 Awake가 바로 다시 끄지 않게
            gameObject.SetActive(true);
            opening = false;
            transform.SetAsLastSibling();
            // 옛 코드 버튼(PixelButton)·로비 UFO 누르기가 뒤에서 반응하지 않게 층을 하나 올린다
            layerId = UiLayer.Push();
            PanelLayers.Add(layerId);
            OpenStack.Remove(this);
            OpenStack.Add(this);
            popTime = 0f;
            OnOpened();
            Opened?.Invoke();
        }

        public virtual void Close()
        {
            if (!IsOpen) return;
            gameObject.SetActive(false);
            OpenStack.Remove(this);
            ReleaseLayer();
            LastClosedFrame = Time.frameCount;
            OnClosed();
            Closed?.Invoke();
        }

        protected virtual void OnOpened() { }
        protected virtual void OnClosed() { }

        /// <summary>안드로이드 뒤로 버튼: 맨 위 창 하나를 닫는다. 닫은 게 있으면 true.</summary>
        public static bool BackAll()
        {
            for (int i = OpenStack.Count - 1; i >= 0; i--)
            {
                var p = OpenStack[i];
                if (p == null) { OpenStack.RemoveAt(i); continue; }
                if (p.IsOpen) { p.Close(); return true; }
            }
            return false;
        }

        protected virtual void Update()
        {
            // 열릴 때 0.12초 동안 1.1배 → 1배(통)
            if (popTime < 0f || window == null) return;
            popTime += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(popTime / 0.12f);
            window.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, k);
            if (k >= 1f) popTime = -1f;
        }

        private void ReleaseLayer()
        {
            if (layerId == 0) return;
            UiLayer.Pop(layerId);
            PanelLayers.Remove(layerId);
            layerId = 0;
        }

        protected virtual void OnDestroy()
        {
            OpenStack.Remove(this);
            ReleaseLayer();
        }
    }
}
