using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 크레딧·라이선스(11/29 프리팹 UI 3-2, 프리팹 Credits_UI). 긴 글은 손가락으로 위아래 스크롤(사용자 결정).
    /// 글꼴(주아·M PLUS Rounded 1c·갈무리, 모두 OFL 1.1)은 저작권 문구와 라이선스 원문을 함께 배포해야 해서 여기서 보여 준다.
    /// </summary>
    public sealed class UICreditsPanel : UIPanel
    {
        public ScrollRect scroll;
        [Tooltip("스크롤 안의 글(높이는 글 길이에 맞게 자동)")]
        public TMP_Text body;
        [Tooltip("크레딧 ↔ 라이선스 원문 바꾸기 버튼")]
        public Button license;
        public TMP_Text licenseLabel;

        private bool showingLicense;

        protected override void Awake()
        {
            base.Awake();
            if (license != null) license.onClick.AddListener(() => { showingLicense = !showingLicense; Refresh(); });
        }

        protected override void OnOpened()
        {
            showingLicense = false;
            Refresh();
        }

        private void Refresh()
        {
            if (body != null)
            {
                var ui = body.GetComponent<UIText>();
                if (showingLicense)
                {
                    // 주아 → M PLUS Rounded 1c → 갈무리 순서로 라이선스 원문을 이어 붙인다
                    var a = GameAssets.Instance;
                    var sb = new System.Text.StringBuilder();
                    if (a != null && a.extraFontLicenses != null)
                        foreach (var l in a.extraFontLicenses)
                            if (l != null) sb.Append(l.text.Replace("\r", "")).Append("\n\n----------\n\n");
                    if (a != null && a.fontLicense != null) sb.Append(a.fontLicense.text.Replace("\r", ""));
                    if (ui != null) ui.SetPlain(sb.Length > 0 ? sb.ToString() : "SIL Open Font License 1.1");
                    else body.text = sb.ToString();
                }
                else if (ui != null) ui.Key = "ui.credits.body";
                else body.text = Localization.Get("ui.credits.body");
            }
            if (licenseLabel != null)
            {
                string key = showingLicense ? "ui.credits.back" : "ui.credits.license";
                var lui = licenseLabel.GetComponent<UIText>();
                if (lui != null) lui.Key = key; else licenseLabel.text = Localization.Get(key);
            }
            Canvas.ForceUpdateCanvases();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f; // 맨 위부터
        }
    }
}
