using System;
using TMPro;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 광과민성 발작 경고 화면 (11/29 사용자 요청). 게임을 켤 때마다 타이틀 연출 전에 먼저 보인다.
    /// 네온 빛·번쩍임·색 바뀜 효과가 있어서 일반적인 게임 경고 형식(위험 설명 → 증상 → 즉시 중단·의사 상담 → 예방 수칙)으로 알리고,
    /// 설정의 「빛 효과 줄이기」를 안내한다. 잠깐(MinSeconds) 뒤부터 화면을 터치하면 넘어가고, 그냥 두어도 AutoSeconds 뒤 넘어간다.
    /// 경고 화면 자체는 깜빡이지 않는다(안내 글도 천천히 밝아졌다 어두워질 뿐).
    /// </summary>
    public sealed class HealthWarning : MonoBehaviour
    {
        private const float MinSeconds = 1.5f;
        private const float AutoSeconds = 10f;
        private const float BoxWidthPx = 164f;
        private const float GapPx = 5f;
        private static readonly string[] ParagraphKeys = { "warn.p1", "warn.p2", "warn.p3", "warn.p4", "warn.p5" };

        private Action onDone;
        private TapInput input;
        private TextMeshPro touch;
        private float shownAt;
        private bool done;

        public bool IsOpen => !done;

        public static HealthWarning Show(Transform parent, Action onDone)
        {
            var w = new GameObject("HealthWarning").AddComponent<HealthWarning>();
            w.transform.SetParent(parent, false);
            w.onDone = onDone;
            w.Build();
            return w;
        }

        private float U(float px) => PlayArea.Config.PixelsToUnits(px);
        private float Snap(float px) => Mathf.Round(px);

        private void Build()
        {
            var a = GameAssets.Instance;
            int order = SortOrder.Overlay + 50;
            float px = a.pixelSprite.bounds.size.x;

            // 화면 전체(여백 포함)를 덮는 어두운 바탕
            var back = a.CreateSprite("Back", a.pixelSprite, order, transform);
            back.color = new Color(0.02f, 0.02f, 0.05f, 1f);
            back.transform.localScale = new Vector3(U(1200f) / px, U(1200f) / px, 1f);

            // 노란 테두리 상자(플레이 영역 안)
            float boxW = 176f, boxH = 312f;
            Frame(a, px, order + 1, boxW, boxH, new Color(1f, 0.8f, 0.3f));

            float y = 140f;
            // 제목: 노란 "!" 표시 + 경고 제목
            var title = GameText.Create("Title", transform, GameText.Style.Title, order + 3, TextAlignmentOptions.Center, BoxWidthPx, true);
            title.color = new Color(1f, 0.85f, 0.35f);
            GameText.SetPlain(title, "! " + Localization.Get("warn.title") + " !");
            title.ForceMeshUpdate();
            float th = Mathf.Ceil(title.preferredHeight * PlayArea.Config.pixelsPerUnit);
            title.transform.localPosition = new Vector3(0f, U(Snap(y - th * 0.5f)), 0f);
            y -= th + 4f;

            var line = a.CreateSprite("Line", a.pixelSprite, order + 2, transform);
            line.color = new Color(1f, 0.8f, 0.3f, 0.6f);
            line.transform.localScale = new Vector3(U(BoxWidthPx) / px, U(1f) / px, 1f);
            line.transform.localPosition = new Vector3(0f, U(y), 0f);
            y -= 6f;

            // 본문: 문단마다 따로(줄 바꿈 + 문단 사이 간격)
            for (int i = 0; i < ParagraphKeys.Length; i++)
            {
                var p = GameText.Create("P" + i, transform, GameText.Style.Body, order + 3, TextAlignmentOptions.TopLeft, BoxWidthPx, true);
                p.color = i == ParagraphKeys.Length - 1 ? new Color(0.6f, 0.95f, 1f) : new Color(0.92f, 0.92f, 0.96f);
                GameText.SetPlain(p, Localization.Get(ParagraphKeys[i]));
                p.ForceMeshUpdate();
                float h = Mathf.Ceil(p.preferredHeight * PlayArea.Config.pixelsPerUnit);
                // 상자의 위쪽 끝을 y에 맞춘다(TopLeft 정렬: 글자 상자 위 = 가운데 + 높이/2)
                var rt = p.rectTransform;
                rt.sizeDelta = new Vector2(U(BoxWidthPx), U(h));
                p.transform.localPosition = new Vector3(0f, U(Snap(y - h * 0.5f)), 0f);
                y -= h + GapPx;
            }

            touch = GameText.Create("Touch", transform, GameText.Style.Body, order + 3);
            GameText.SetPlain(touch, Localization.Get("warn.touch"));
            touch.transform.localPosition = new Vector3(0f, U(-144f), 0f);
            touch.gameObject.SetActive(false);

            input = TapInput.Main;
            if (input != null) input.Released += OnTap;
            shownAt = Time.unscaledTime;
        }

        private void Frame(GameAssets a, float px, int order, float w, float h, Color c)
        {
            void Bar(string name, float cx, float cy, float bw, float bh)
            {
                var s = a.CreateSprite(name, a.pixelSprite, order, transform);
                s.color = c;
                s.transform.localScale = new Vector3(U(bw) / px, U(bh) / px, 1f);
                s.transform.localPosition = new Vector3(U(cx), U(cy), 0f);
            }
            Bar("Top", 0f, h * 0.5f - 0.5f, w, 1f);
            Bar("Bottom", 0f, -h * 0.5f + 0.5f, w, 1f);
            Bar("Left", -w * 0.5f + 0.5f, 0f, 1f, h);
            Bar("Right", w * 0.5f - 0.5f, 0f, 1f, h);
        }

        private void OnDestroy()
        {
            if (input != null) input.Released -= OnTap;
        }

        private void OnTap(Vector2 pos, float held)
        {
            if (Time.unscaledTime - shownAt >= MinSeconds) Close();
        }

        private void Update()
        {
            if (done) return;
            float t = Time.unscaledTime - shownAt;
            bool ready = t >= MinSeconds;
            touch.gameObject.SetActive(ready);
            // 천천히(1.6초 주기) 밝아졌다 어두워짐 — 깜빡임 아님
            if (ready) touch.alpha = 0.45f + 0.55f * Mathf.PingPong(t * 0.6f, 1f);
            if (t >= AutoSeconds) Close();
        }

        private void Close()
        {
            if (done) return;
            done = true;
            Sound.Play(Sfx.Click);
            if (input != null) input.Released -= OnTap;
            var cb = onDone;
            Destroy(gameObject);
            cb?.Invoke();
        }
    }
}
