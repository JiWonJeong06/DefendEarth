using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 게임 조작(11/29 프리팹 UI 4단계): Game_HUD 프리팹의 조이스틱(UIJoystick)·발사 버튼(UIHoldButton)과 키보드를 합친다.
    /// - 조이스틱: 좌우만, 기울인 만큼(아날로그). 발사 버튼: 누르는 동안 연사, 버튼 위 남은 탄 수, 폭탄이 날아가면 '터뜨리기'.
    /// - 설정 「버튼 위치 바꾸기」(swapControls)면 시작할 때 두 칸의 좌우를 맞바꾼다.
    /// - PC: ←→/A·D 이동, 스페이스/J 발사.
    /// UfoController는 Axis·FireHeld·FirePressed만 읽는다(이름은 옛 그대로).
    /// </summary>
    public sealed class MoveButtons : MonoBehaviour
    {
        public UIJoystick joystick;
        public UIHoldButton fire;
        [Tooltip("발사 버튼 그림(색이 바뀜: 보통·누름·잠김)")]
        public Image fireFace;
        public TMP_Text fireLabel;
        public TMP_Text ammo;
        public Color fireNormal = new Color(0.95f, 0.35f, 0.4f);
        public Color firePressedColor = new Color(0.75f, 0.25f, 0.3f);
        public Color fireDisabled = new Color(0.35f, 0.35f, 0.4f);

        /// <summary>좌우 입력(-1 ~ 1, 아날로그).</summary>
        public static float Axis { get; private set; }
        /// <summary>발사 버튼을 누르고 있는지.</summary>
        public static bool FireHeld { get; private set; }
        /// <summary>이번 프레임에 발사 버튼을 막 눌렀는지(폭탄형 발사·터뜨리기).</summary>
        public static bool FirePressed { get; private set; }

        private static MoveButtons instance;
        private bool fireWas;
        private bool detonateShown;
        private int shownAmmo = -1;

        private void Awake()
        {
            instance = this;
            Axis = 0f;
            FireHeld = FirePressed = false;
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            Axis = 0f;
            FireHeld = FirePressed = false;
        }

        private void Start()
        {
            if (SaveSystem.Data.swapControls)
            {
                Mirror(joystick != null ? (RectTransform)joystick.transform : null);
                Mirror(fire != null ? (RectTransform)fire.transform : null);
            }
        }

        /// <summary>좌우 맞바꾸기: 앵커·기준점·자리를 가운데 기준으로 뒤집는다.</summary>
        private static void Mirror(RectTransform rt)
        {
            if (rt == null) return;
            Vector2 min = rt.anchorMin, max = rt.anchorMax;
            rt.anchorMin = new Vector2(1f - max.x, min.y);
            rt.anchorMax = new Vector2(1f - min.x, max.y);
            rt.pivot = new Vector2(1f - rt.pivot.x, rt.pivot.y);
            rt.anchoredPosition = new Vector2(-rt.anchoredPosition.x, rt.anchoredPosition.y);
        }

        private void Update()
        {
            float axis = joystick != null ? joystick.Axis : 0f;
            bool held = fire != null && fire.IsHeld;
            var kb = Keyboard.current;
            if (kb != null)
            {
                float k = (kb.rightArrowKey.isPressed || kb.dKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed || kb.aKey.isPressed ? 1f : 0f);
                if (k != 0f)
                {
                    axis = k;
                    if (joystick != null) joystick.MoveKnob(k);
                }
                else if (joystick != null && joystick.Axis == 0f) joystick.MoveKnob(0f);
                held |= kb.spaceKey.isPressed || kb.jKey.isPressed;
            }
            Axis = axis;
            FireHeld = held;
            FirePressed = held && !fireWas;
            fireWas = held;

            var ufo = UfoController.Current;
            bool disabled = ufo != null && !ufo.CanFire; // 튜토리얼에서 쏠 수 없을 때 회색
            bool pressedLook = held && !disabled;
            if (fireFace != null) fireFace.color = disabled ? fireDisabled : pressedLook ? firePressedColor : fireNormal;
            if (fire != null) fire.ShowPressed(pressedLook);

            // 폭탄형: 폭탄이 날아가는 동안 버튼 글자 = 터뜨리기
            bool det = BombShot.Current != null;
            if (det != detonateShown && fireLabel != null)
            {
                detonateShown = det;
                var ui = fireLabel.GetComponent<UIText>();
                string key = det ? "ui.detonate" : "ui.fire";
                if (ui != null) ui.Key = key; else fireLabel.text = Localization.Get(key);
            }

            int n = ufo != null ? ufo.Ammo : 0;
            if (n != shownAmmo && ammo != null)
            {
                shownAmmo = n;
                ammo.text = n.ToString();
            }
        }
    }
}
