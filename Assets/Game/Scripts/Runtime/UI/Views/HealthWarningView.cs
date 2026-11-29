using System;
using TMPro;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 광과민성 발작 경고 화면 프리팹(HealthWarning_UI, 11/29). 게임을 켤 때마다 타이틀 연출 전에 보인다.
    /// 문단은 Paragraphs 안 글자들(UIText 키 warn.p1~p5)이고 세로로 자동 정렬된다(문단을 늘리거나 줄여도 됨).
    /// MinSeconds 뒤부터 화면을 누르면 넘어가고, AutoSeconds 뒤엔 저절로 넘어간다. 화면 자체는 깜빡이지 않는다.
    /// </summary>
    public sealed class HealthWarningView : MonoBehaviour
    {
        public TMP_Text touch;
        [Tooltip("이 시간(초)이 지나야 터치로 넘길 수 있다")]
        public float minSeconds = 1.5f;
        [Tooltip("이 시간(초)이 지나면 저절로 넘어간다")]
        public float autoSeconds = 10f;

        private Action onDone;
        private float shownAt;
        private bool open;
        private TapInput input;

        public bool IsOpen => open;

        public void Show(Action done)
        {
            onDone = done;
            open = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling(); // 같은 Canvas의 다른 화면보다 위
            shownAt = Time.unscaledTime;
            input = TapInput.Main;
            if (input != null) input.Released += OnTap;
            if (touch != null) touch.gameObject.SetActive(false);
        }

        private void OnTap(Vector2 pos, float held)
        {
            if (Time.unscaledTime - shownAt >= minSeconds) Close();
        }

        private void Update()
        {
            if (!open) return;
            float t = Time.unscaledTime - shownAt;
            bool ready = t >= minSeconds;
            if (touch != null)
            {
                touch.gameObject.SetActive(ready);
                // 천천히(1.6초 주기) 밝아졌다 어두워짐 — 깜빡임 아님
                if (ready) touch.alpha = 0.45f + 0.55f * Mathf.PingPong(t * 0.6f, 1f);
            }
            if (t >= autoSeconds) Close();
        }

        private void Close()
        {
            if (!open) return;
            open = false;
            if (input != null) input.Released -= OnTap;
            Sound.Play(Sfx.Click);
            gameObject.SetActive(false);
            var cb = onDone;
            onDone = null;
            cb?.Invoke();
        }

        private void OnDestroy()
        {
            if (input != null) input.Released -= OnTap;
        }
    }
}
