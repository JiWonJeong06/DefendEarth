using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 캐릭터 꾸미기(11/29 프리팹 UI, 프리팹 Customize_UI, 프로필용·게임에 영향 없음).
    /// 줄 7개(머리 모양·머리색·머리 장식·눈 모양·눈 색·피부색·옷): 각 줄의 &lt; &gt;로 바꾸면 미리보기만 바뀌고, "적용"을 눌러야 저장된다.
    /// "되돌리기"는 창을 열었을 때(또는 마지막 적용) 모습으로. 적용하지 않고 닫으면 확인 창(Confirm_UI)으로 묻는다.
    /// </summary>
    public sealed class UICustomizePanel : UIPanel
    {
        public const int Parts = 7;

        public UIPilot preview;
        [Tooltip("줄마다 값 글자(7개, 위 순서대로)")]
        public TMP_Text[] values = new TMP_Text[Parts];
        public Button[] prevButtons = new Button[Parts];
        public Button[] nextButtons = new Button[Parts];
        public Button revert;
        public Button apply;
        public Color applyOn = new Color(0.3f, 0.75f, 0.45f);
        public Color revertOn = new Color(0.45f, 0.5f, 0.6f);
        public Color buttonOff = new Color(0.25f, 0.28f, 0.32f);

        private CharacterLook saved;    // 창을 열 때(또는 마지막 적용) 모습
        private CharacterLook working;  // 지금 고르는 중인 모습
        private bool forceClose;

        private bool Dirty => !working.SameAs(saved);

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < Parts; i++)
            {
                int part = i;
                if (i < prevButtons.Length && prevButtons[i] != null) prevButtons[i].onClick.AddListener(() => Change(part, -1));
                if (i < nextButtons.Length && nextButtons[i] != null) nextButtons[i].onClick.AddListener(() => Change(part, 1));
            }
            if (revert != null) revert.onClick.AddListener(() => { working = saved; Refresh(); });
            if (apply != null) apply.onClick.AddListener(ApplyLook);
        }

        private static int Count(int part)
        {
            switch (part)
            {
                case 0: return PilotView.HairStyleCount;
                case 1: return PilotView.HairColors.Length;
                case 2: return PilotView.HeadwearCount;
                case 3: return PilotView.EyeStyleCount;
                case 4: return PilotView.EyeColors.Length;
                case 5: return PilotView.SkinColors.Length;
                default: return PilotView.OutfitCount;
            }
        }

        private void Change(int part, int delta)
        {
            working.Set(part, PilotView.Mod(working.Get(part) + delta, Count(part)));
            Refresh();
        }

        private void ApplyLook()
        {
            working.WriteTo(SaveSystem.Data);
            SaveSystem.Save();
            saved = working;
            Sound.Play(Sfx.CardPick);
            Refresh();
        }

        /// <summary>적용 안 한 바뀐 것이 있으면 먼저 묻는다(예 = 버리고 닫기, 아니요 = 계속 꾸미기).</summary>
        public override void Close()
        {
            if (IsOpen && Dirty && !forceClose)
            {
                var confirm = Find<UIConfirmPanel>();
                if (confirm != null)
                {
                    confirm.Ask("ui.custom.discard_confirm", () =>
                    {
                        working = saved;
                        forceClose = true;
                        Close();
                        forceClose = false;
                    });
                    return;
                }
            }
            base.Close();
        }

        protected override void OnOpened()
        {
            saved = CharacterLook.FromSave();
            working = saved;
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < Parts && i < values.Length; i++)
            {
                if (values[i] == null) continue;
                int n = Count(i);
                int v = PilotView.Mod(working.Get(i), n);
                // 머리 장식 0번은 "없음"
                values[i].text = i == 2 && v == 0 ? Localization.Get("ui.custom.none") : (v + 1) + " / " + n;
            }
            if (preview != null) preview.Refresh(working);
            bool dirty = Dirty;
            SetButton(apply, dirty, applyOn);
            SetButton(revert, dirty, revertOn);
        }

        private void SetButton(Button b, bool on, Color onColor)
        {
            if (b == null) return;
            b.interactable = on;
            var img = b.targetGraphic as Image;
            if (img != null) img.color = on ? onColor : buttonOff;
        }
    }
}
