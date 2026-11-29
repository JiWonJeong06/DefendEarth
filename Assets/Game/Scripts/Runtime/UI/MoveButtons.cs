using UnityEngine;
using UnityEngine.InputSystem;

namespace BouncyUFO
{
    /// <summary>
    /// 화면 아래 줄 양 끝의 조작 (11/29 사용자 결정 2차): [조이스틱][얼굴][지구 체력 바][발사 버튼].
    /// - 왼쪽 조이스틱: 좌우만. 손잡이를 기울인 만큼 빠르게(아날로그). 조이스틱 칸에서 누른 손가락은 칸 밖으로 나가도 계속 따라간다.
    /// - 오른쪽 발사 버튼: 누르고 있는 동안 연사(탄창·장전은 UfoController). 버튼 위에 남은 탄 수.
    /// - 설정 「버튼 위치 바꾸기」(저장 swapControls)면 조이스틱이 오른쪽, 발사 버튼이 왼쪽.
    /// 손가락 여러 개를 따로 본다. PC: ←→·A/D 이동, 스페이스·J 발사, 마우스로도 누를 수 있다.
    /// (클래스 이름은 장면 연결을 위해 옛 "MoveButtons" 그대로)
    /// </summary>
    public sealed class MoveButtons : MonoBehaviour
    {
        /// <summary>조작 칸 가운데(기준 픽셀, 가운데 x = 0, 아래 끝에서 y)와 크기.</summary>
        public const float CenterX = 72f;
        public const float CenterY = 22f;
        public const float Size = 36f;
        private const float KnobTravelPx = 10f;   // 손잡이가 움직이는 최대 거리
        private const float DeadZone = 0.15f;
        private const float TouchPadPx = 8f;      // 판정 여유(위·바깥쪽)
        private const int MouseId = -1;
        private const int KeyboardId = -2;
        private const int None = int.MinValue;

        /// <summary>좌우 입력(-1 ~ 1, 아날로그).</summary>
        public static float Axis { get; private set; }
        /// <summary>발사 버튼을 누르고 있는지.</summary>
        public static bool FireHeld { get; private set; }
        /// <summary>이번 프레임에 발사 버튼을 막 눌렀는지(폭탄형 발사·터뜨리기).</summary>
        public static bool FirePressed { get; private set; }
        private bool fireWas;
        private TMPro.TextMeshPro fireLabel;
        private bool detonateShown;

        private static MoveButtons instance;

        private Transform stickRoot;
        private Transform knob;
        private Rect stickRect;
        private int stickFinger = None;
        private float stickOriginX;

        private Transform fireRoot;
        private SpriteRenderer fireFace;
        private Transform fireLabelRoot;
        private PixelNumber ammo;
        private Rect fireRect;
        private bool firePressedVisual;

        private GameConfig Config => PlayArea.Config;
        private float U(float px) => Config.PixelsToUnits(px);

        private void Awake()
        {
            instance = this;
            Axis = 0f;
            FireHeld = false;
        }

        private void OnDestroy()
        {
            if (instance == this) { instance = null; Axis = 0f; FireHeld = false; }
        }

        private void Start()
        {
            transform.position = Vector3.zero;
            bool swap = SaveSystem.Data.swapControls;
            float stickX = swap ? CenterX : -CenterX;
            BuildStick(stickX);
            BuildFire(-stickX);
        }

        // ---------------- 그리기 ----------------

        private void BuildStick(float x)
        {
            var a = GameAssets.Instance;
            stickRoot = new GameObject("Joystick").transform;
            stickRoot.SetParent(transform, false);
            stickRoot.position = new Vector3(U(x), PlayArea.Bottom + U(CenterY), 0f);
            // 받침: 흰 테두리 원 + 남색 안, 좌우 길 표시
            Circle(a, stickRoot, "Rim", 36, new Color(0.97f, 0.97f, 0.97f), SortOrder.Hud);
            Circle(a, stickRoot, "Base", 34, new Color(0.13f, 0.13f, 0.25f), SortOrder.Hud + 1);
            float px = a.pixelSprite.bounds.size.x;
            var track = a.CreateSprite("Track", a.pixelSprite, SortOrder.Hud + 2, stickRoot);
            track.color = new Color(0.4f, 0.45f, 0.7f);
            track.transform.localScale = new Vector3(U(KnobTravelPx * 2f + 2f) / px, U(2f) / px, 1f);
            knob = new GameObject("Knob").transform;
            knob.SetParent(stickRoot, false);
            Circle(a, knob, "KnobRim", 16, new Color(0.97f, 0.97f, 0.97f), SortOrder.Hud + 3);
            Circle(a, knob, "KnobFace", 14, new Color(0.45f, 0.6f, 0.95f), SortOrder.Hud + 4);
            stickRect = TouchRect(stickRoot.position, x);
        }

        private void BuildFire(float x)
        {
            var a = GameAssets.Instance;
            fireRoot = new GameObject("FireButton").transform;
            fireRoot.SetParent(transform, false);
            fireRoot.position = new Vector3(U(x), PlayArea.Bottom + U(CenterY), 0f);
            Circle(a, fireRoot, "Rim", 36, new Color(0.97f, 0.97f, 0.97f), SortOrder.Hud);
            fireFace = Circle(a, fireRoot, "Face", 34, Color.white, SortOrder.Hud + 1);
            fireLabelRoot = new GameObject("Label").transform;
            fireLabelRoot.SetParent(fireRoot, false);
            var label = GameText.Create("Fire", fireLabelRoot, GameText.Style.Body, SortOrder.Hud + 3);
            GameText.SetKey(label, "ui.fire");
            fireLabel = label;
            label.transform.localPosition = new Vector3(0f, U(4f), 0f);
            ammo = new GameObject("Ammo").AddComponent<PixelNumber>();
            ammo.transform.SetParent(fireLabelRoot, false);
            ammo.transform.localPosition = new Vector3(0f, U(-7f), 0f);
            ammo.SetSortingOrder(SortOrder.Hud + 3);
            ammo.Configure(PixelNumber.Align.Center, new Color(1f, 0.92f, 0.6f));
            fireRect = TouchRect(fireRoot.position, x);
            SetFireVisual(false, true);
        }

        /// <summary>판정 칸: 그림보다 위·바깥쪽으로 넓게(엄지로 누르기 쉽게).</summary>
        private Rect TouchRect(Vector2 c, float x)
        {
            float half = U(Size * 0.5f);
            float pad = U(TouchPadPx);
            bool left = x < 0f;
            float x0 = c.x - half - (left ? pad : U(2f));
            float x1 = c.x + half + (left ? U(2f) : pad);
            return Rect.MinMaxRect(x0, PlayArea.Bottom - pad, x1, c.y + half + pad);
        }

        private static readonly System.Collections.Generic.Dictionary<int, Sprite> CircleCache = new System.Collections.Generic.Dictionary<int, Sprite>();

        /// <summary>지름 d 픽셀짜리 꽉 찬 도트 원.</summary>
        private SpriteRenderer Circle(GameAssets a, Transform parent, string name, int d, Color color, int order)
        {
            if (!CircleCache.TryGetValue(d, out var s) || s == null)
            {
                var tex = new Texture2D(d, d, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[d * d];
                float c = d * 0.5f;
                for (int y = 0; y < d; y++)
                    for (int x = 0; x < d; x++)
                    {
                        float dx = x + 0.5f - c, dy = y + 0.5f - c;
                        px[y * d + x] = dx * dx + dy * dy <= c * c ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                    }
                tex.SetPixels32(px);
                tex.Apply(false);
                s = Sprite.Create(tex, new Rect(0, 0, d, d), new Vector2(0.5f, 0.5f), Config.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                CircleCache[d] = s;
            }
            var sr = a.CreateSprite(name, s, order, parent);
            sr.color = color;
            return sr;
        }

        // ---------------- 입력 ----------------

        private void Update()
        {
            var cam = PlayAreaCamera.Main != null ? PlayAreaCamera.Main.Camera : null;
            bool fire = false;
            bool stickSeen = false;
            float stickX = 0f;

            if (cam != null)
            {
                var touchscreen = Touchscreen.current;
                if (touchscreen != null)
                    foreach (var touch in touchscreen.touches)
                    {
                        int id = touch.touchId.ReadValue();
                        bool down = touch.press.isPressed;
                        Vector2 w = ToWorld(cam, touch.position.ReadValue());
                        Track(id, down, touch.press.wasPressedThisFrame, w, ref stickSeen, ref stickX, ref fire);
                    }
                var mouse = Mouse.current;
                if (mouse != null)
                {
                    Vector2 w = ToWorld(cam, mouse.position.ReadValue());
                    Track(MouseId, mouse.leftButton.isPressed, mouse.leftButton.wasPressedThisFrame, w, ref stickSeen, ref stickX, ref fire);
                }
            }
            if (!stickSeen && stickFinger != None && stickFinger != KeyboardId) stickFinger = None; // 손가락이 떨어졌다

            float axis = 0f;
            if (stickFinger != None && stickSeen)
                axis = Mathf.Clamp((stickX - stickOriginX) / U(KnobTravelPx), -1f, 1f);
            var kb = Keyboard.current;
            if (kb != null)
            {
                float k = (kb.rightArrowKey.isPressed || kb.dKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed || kb.aKey.isPressed ? 1f : 0f);
                if (k != 0f) axis = k;
                fire |= kb.spaceKey.isPressed || kb.jKey.isPressed;
            }
            if (Mathf.Abs(axis) < DeadZone) axis = 0f;
            Axis = axis;
            FireHeld = fire;
            FirePressed = fire && !fireWas;
            fireWas = fire;
            // 폭탄형: 폭탄이 날아가는 동안 버튼 글자 = 터뜨리기
            bool det = BombShot.Current != null;
            if (det != detonateShown && fireLabel != null)
            {
                detonateShown = det;
                GameText.SetKey(fireLabel, det ? "ui.detonate" : "ui.fire");
            }

            // 손잡이: 1픽셀 단위로
            float one = U(1f);
            float kx = Mathf.Round(axis * KnobTravelPx) * one;
            knob.localPosition = new Vector3(kx, 0f, 0f);
            SetFireVisual(fire);
            UpdateAmmo();
        }

        private void Track(int id, bool down, bool pressedNow, Vector2 w, ref bool stickSeen, ref float stickX, ref bool fire)
        {
            if (!down) return;
            if (stickFinger == id)
            {
                stickSeen = true;
                stickX = w.x;
                return;
            }
            if (pressedNow && stickFinger == None && stickRect.Contains(w))
            {
                // 조이스틱 칸에서 누름: 받침 가운데를 기준으로 기울인다
                stickFinger = id;
                stickOriginX = stickRoot.position.x;
                stickSeen = true;
                stickX = w.x;
                return;
            }
            if (fireRect.Contains(w)) fire = true;
        }

        private static Vector2 ToWorld(Camera cam, Vector2 screen) =>
            cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));

        private bool fireDisabledVisual;

        /// <summary>발사 버튼 모양: 누름(진한 빨강·1픽셀 내려감) / 보통(빨강) / 잠김(회색, 11/29 튜토리얼에서 쏠 수 없을 때).</summary>
        private void SetFireVisual(bool on, bool force = false)
        {
            var ufo = UfoController.Current;
            bool disabled = ufo != null && !ufo.CanFire;
            if (disabled) on = false;
            if (on == firePressedVisual && disabled == fireDisabledVisual && !force) return;
            firePressedVisual = on;
            fireDisabledVisual = disabled;
            fireFace.color = disabled ? new Color(0.35f, 0.35f, 0.4f) : on ? new Color(0.75f, 0.25f, 0.3f) : new Color(0.95f, 0.35f, 0.4f);
            fireLabelRoot.localPosition = on ? new Vector3(0f, -U(1f), 0f) : Vector3.zero;
        }

        private int shownAmmo = -1;

        private void UpdateAmmo()
        {
            var ufo = UfoController.Current;
            int n = ufo != null ? ufo.Ammo : 0;
            if (n == shownAmmo) return;
            shownAmmo = n;
            ammo.SetValue(n);
        }
    }
}
