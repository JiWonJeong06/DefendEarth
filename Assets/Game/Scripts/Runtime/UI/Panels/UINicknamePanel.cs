using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 닉네임 정하기 창(11/29 프리팹 UI, 프리팹 Nickname_UI). 처음 한 번(취소 없음), 그리고 프로필·설정의 "바꾸기"에서.
    /// 입력 칸은 Unity 기본 입력 칸(TMP_InputField, 11/29 사용자 결정): 폰 자판·한글/일본어 조합·붙여넣기를 Unity가 처리한다.
    /// 규칙 검사는 그대로 Nickname.Check. "적용하기"(또는 Enter·폰 자판 완료)를 눌러야 저장된다.
    /// </summary>
    public sealed class UINicknamePanel : UIPanel
    {
        public TMP_InputField field;
        public TMP_Text message;
        public Button apply;
        public Button cancel;
        public Color ruleColor = new Color(0.75f, 0.8f, 1f);
        public Color errorColor = new Color(1f, 0.45f, 0.45f);

        private Action<string> onDone;
        private bool canCancel = true;

        public bool CanCancel => canCancel;

        protected override void Awake()
        {
            base.Awake();
            if (apply != null) apply.onClick.AddListener(Apply);
            if (cancel != null) cancel.onClick.AddListener(() => { if (canCancel) Close(); });
            if (field != null)
            {
                field.characterLimit = Nickname.InputLimit;
                field.lineType = TMP_InputField.LineType.SingleLine;
                field.onValueChanged.AddListener(_ => ShowMessage(null));
                field.onSubmit.AddListener(_ => Apply()); // Enter, 폰 자판의 완료
            }
        }

        /// <summary>창을 연다. canCancel이 false면(처음 정할 때) 적용하기로만 닫힌다.</summary>
        public void Ask(bool canCancel, Action<string> done)
        {
            this.canCancel = canCancel;
            onDone = done;
            Open();
            if (cancel != null) cancel.gameObject.SetActive(canCancel);
            if (closeButton != null) closeButton.gameObject.SetActive(canCancel);
            if (field != null)
            {
                field.text = Nickname.Current;
                field.ActivateInputField(); // 바로 칠 수 있게(폰은 자판이 뜬다)
                field.caretPosition = field.text.Length;
            }
            ShowMessage(null);
        }

        /// <summary>처음 정할 때는 뒤로 버튼으로도 닫히지 않는다.</summary>
        public override void Close()
        {
            if (!canCancel && !applying) return;
            base.Close();
        }

        private bool applying;

        private void Apply()
        {
            if (!IsOpen || field == null) return;
            string text = field.text.Trim();
            string error = Nickname.Check(text);
            if (error != null) { ShowMessage(error); Sound.Play(Sfx.Hit, 0.8f); return; }
            SaveSystem.Data.nickname = text;
            SaveSystem.Save();
            Sound.Play(Sfx.CardPick);
            var done = onDone;
            onDone = null;
            applying = true;
            Close();
            applying = false;
            done?.Invoke(text);
        }

        private void ShowMessage(string errorKey)
        {
            if (message == null) return;
            var ui = message.GetComponent<UIText>();
            string key = errorKey ?? "nick.rules";
            if (ui != null) ui.Key = key; else message.text = Localization.Get(key);
            message.color = errorKey != null ? errorColor : ruleColor;
        }
    }
}
