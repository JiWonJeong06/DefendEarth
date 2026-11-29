using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>"정말 ~할까요?" 확인 창(예 / 아니요, 11/29 프리팹 UI). 프리팹 Confirm_UI. 글은 Ask(번역 키)로 바뀐다.</summary>
    public sealed class UIConfirmPanel : UIPanel
    {
        public TMP_Text message;
        public Button yes;
        public Button no;

        private Action onYes;

        protected override void Awake()
        {
            base.Awake();
            if (yes != null) yes.onClick.AddListener(() =>
            {
                var action = onYes;
                onYes = null;
                Close();
                action?.Invoke();
            });
            if (no != null) no.onClick.AddListener(Close);
        }

        public void Ask(string messageKey, Action onYes)
        {
            this.onYes = onYes;
            Open();
            if (message != null)
            {
                var ui = message.GetComponent<UIText>();
                if (ui != null) ui.Key = messageKey; else message.text = Localization.Get(messageKey);
            }
        }
    }
}
