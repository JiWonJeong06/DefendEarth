using TMPro;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 번역되는 글자(11/29 프리팹 UI). Inspector의 Key에 번역 키(strings.csv)를 적으면 언어에 맞는 글이 들어간다.
    /// Key를 비우면 글자를 그대로 둔다(숫자처럼 코드가 넣는 글). 언어를 바꾸면 자동으로 다시 바뀐다.
    /// TextMeshPro - Text (UI)와 3D 글자 모두에 붙일 수 있다.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class UIText : MonoBehaviour
    {
        [Tooltip("번역 키(strings.csv의 첫 칸). 비우면 글자를 바꾸지 않는다")]
        [SerializeField] private string key;

        private TMP_Text text;

        public string Key
        {
            get => key;
            set { key = value; Refresh(); }
        }

        /// <summary>번역 키 없이 글자를 직접 넣는다(키는 지운다).</summary>
        public void SetPlain(string value)
        {
            key = null;
            if (text == null) text = GetComponent<TMP_Text>();
            text.text = value;
        }

        private void Awake() => text = GetComponent<TMP_Text>();

        private void OnEnable()
        {
            Localization.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => Localization.Changed -= Refresh;

        private void Refresh()
        {
            if (text == null) text = GetComponent<TMP_Text>();
            if (!string.IsNullOrEmpty(key) && Localization.IsLoaded) text.text = Localization.Get(key);
        }
    }
}
