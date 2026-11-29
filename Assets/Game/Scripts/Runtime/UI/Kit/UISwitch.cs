using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>켜기/끄기 버튼(11/29 프리팹 UI): 켜짐 = 초록 + "켜짐", 꺼짐 = 회색 + "꺼짐". 글은 번역 키(ui.on/ui.off).</summary>
    [RequireComponent(typeof(Button))]
    public sealed class UISwitch : MonoBehaviour
    {
        public TMP_Text label;
        public Color onColor = new Color(0.35f, 0.75f, 0.45f);
        public Color offColor = new Color(0.35f, 0.35f, 0.45f);
        public string onKey = "ui.on";
        public string offKey = "ui.off";

        public Button Button => GetComponent<Button>();

        public void Set(bool on)
        {
            var img = GetComponent<Image>();
            if (img != null) img.color = on ? onColor : offColor;
            if (label == null) return;
            var ui = label.GetComponent<UIText>();
            if (ui != null) ui.Key = on ? onKey : offKey; else label.text = Localization.Get(on ? onKey : offKey);
        }
    }
}
