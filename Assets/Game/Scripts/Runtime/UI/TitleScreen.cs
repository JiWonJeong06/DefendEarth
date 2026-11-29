using TMPro;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 타이틀: (11/29) 먼저 광과민성 발작 경고(HealthWarning)를 보여 주고, 넘기면 짧은 로고 연출(별 배경, UFO가 통통 튀어 들어오고 게임 제목) → "화면을 터치하세요".
    /// 연출 중에 탭하면 바로 끝 장면으로, 그다음 탭하면 로비로. (아트가 나오면 그림만 바꾼다)
    /// 11/29 프리팹 UI 2단계: 글자·경고 화면은 Canvas 프리팹(Title_UI·HealthWarning_UI)에서 손으로 고치고, 여기선 view로 연결만 한다.
    /// 별·지구·UFO(게임 그림)는 아직 코드가 만든다(5단계에서 프리팹으로).
    /// </summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        private const float HopsEnd = 1.6f;
        private const float TitleEnd = 2.1f;

        [Tooltip("장면의 Title_UI(메뉴 UI 공사 > 2가 연결)")]
        [SerializeField] private TitleView view;

        private Transform ufo;
        private SquashStretch ufoSquash;
        private TMP_Text title;
        private TMP_Text subtitle;
        private TMP_Text touch;
        private Vector3 titleScale = Vector3.one;
        private float startedAt;
        private bool skipped;
        private int lastHop = -1;
        private TapInput input;
        private UIConfirmPanel quitConfirm;
        private UINicknamePanel nicknamePanel;
        private bool leaving;
        private HealthWarningView warning;
        private int warningClosedFrame = -1;

        private GameConfig Config => PlayArea.Config;
        private float U(float px) => Config.PixelsToUnits(px);

        private void Start()
        {
            var a = GameAssets.Instance;
            StarField.Create(transform, 40);

            EarthGlobe.CreateHorizon("Earth", transform, SortOrder.Earth, PlayArea.Bottom);

            var ufoRoot = new GameObject("UFO").transform;
            ufoRoot.SetParent(transform, false);
            var ufoSprite = a.CreateSprite("Visual", a.ufoSprite, SortOrder.Ufo, ufoRoot);
            UfoTypes.Apply(ufoSprite, UfoTypes.SelectedIndex);
            ufoSprite.transform.localScale = Vector3.one * 2f; // 48칸 그림 × 2 = 약 76픽셀 너비
            ufoSquash = ufoSprite.gameObject.AddComponent<SquashStretch>();
            ufo = ufoRoot;

            if (view == null) view = FindAnyObjectByType<TitleView>(FindObjectsInactive.Include);
            if (view == null) Debug.LogError("[Bouncy UFO] Title_UI가 장면에 없어요. 메뉴 Bouncy UFO > UI 공사 > 2를 눌러 주세요.");
            title = view != null ? view.title : null;
            subtitle = view != null ? view.subtitle : null;
            touch = view != null ? view.touch : null;
            if (title != null) titleScale = title.transform.localScale;
            if (view != null && view.version != null) view.version.text = "v" + Application.version + " demo";

            quitConfirm = UIPanel.Find<UIConfirmPanel>(); // 11/29 3-1: Canvas 창(Confirm_UI·Nickname_UI)
            nicknamePanel = UIPanel.Find<UINicknamePanel>();

            input = TapInput.Main;
            if (input != null) input.Released += OnReleased;
            startedAt = Time.time;
            Apply(0f);
            // 게임을 켤 때마다 광과민성 경고 먼저. 넘기면 그때부터 로고 연출 시작
            warning = view != null ? view.warning : null;
            if (warning != null)
                warning.Show(() =>
                {
                    warning = null;
                    warningClosedFrame = Time.frameCount;
                    startedAt = Time.time;
                    lastHop = -1;
                });
        }

        private bool WarningShowing => warning != null || Time.frameCount == warningClosedFrame; // 경고를 넘긴 그 탭은 연출 건너뛰기로 치지 않는다

        private void OnDestroy()
        {
            if (input != null) input.Released -= OnReleased;
        }

        private void OnReleased(Vector2 pos, float held)
        {
            if (leaving || WarningShowing) return;
            if (quitConfirm != null && quitConfirm.IsOpen) return; // 확인 창의 버튼이 처리
            if (nicknamePanel != null && nicknamePanel.IsOpen) return; // 닉네임 창의 버튼이 처리
            if (UIPanel.BlocksScreenTap) return; // 창 버튼을 뗀 그 터치
            if (!skipped && Time.time - startedAt < TitleEnd)
            {
                skipped = true; // 연출 건너뛰기
                return;
            }
            Sound.Play(Sfx.Start);
            // 11/29 사용자 결정: 처음 켰으면(또는 데이터 초기화 뒤) 타이틀 → 바로 튜토리얼 → (끝나거나 건너뛰면) 닉네임 → 로비
            if (!SaveSystem.Data.tutorialDone)
            {
                leaving = true;
                SceneFlow.StartTutorial();
                return;
            }
            // 튜토리얼은 했는데 닉네임이 없으면(예: 튜토리얼 직후 앱을 껐음) 여기서 정한다(취소 없음)
            if (!Nickname.IsSet && nicknamePanel != null) { nicknamePanel.Ask(false, _ => GoLobby()); return; }
            GoLobby();
        }

        private void GoLobby()
        {
            if (leaving) return;
            leaving = true;
            SceneFlow.GoLobby();
        }

        private void Update()
        {
            if (warning != null) return; // 경고 화면 동안은 연출·뒤로 버튼 멈춤
            float t = skipped ? TitleEnd + (Time.time - startedAt) : Time.time - startedAt;
            Apply(t);

            // 안드로이드 뒤로 버튼(= Esc): "게임을 종료할까요?"
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (nicknamePanel != null && nicknamePanel.IsOpen) { /* 처음 닉네임은 꼭 정해야 해서 닫지 않는다 */ }
                else if (quitConfirm == null) { }
                else if (quitConfirm.IsOpen) quitConfirm.Close();
                else quitConfirm.Ask("ui.quit_confirm", AppQuit.Now);
            }
        }

        private void Apply(float t)
        {
            // 1) UFO가 왼쪽 밖에서 세 번 통통 튀어 가운데로
            float hopsK = Mathf.Clamp01(t / HopsEnd);
            const int hops = 3;
            float hopPos = hopsK * hops;
            int hopIndex = Mathf.Min(hops - 1, Mathf.FloorToInt(hopPos));
            float local = hopPos - hopIndex;
            float x = Mathf.Lerp(PlayArea.Left - U(20f), 0f, hopsK);
            float height = U(26f - hopIndex * 6f);
            float y = U(-10f) + (hopsK < 1f ? Mathf.Sin(local * Mathf.PI) * height : 0f);
            ufo.position = new Vector3(x, y + Mathf.Sin(Time.time * 2f) * U(1.5f) * (hopsK >= 1f ? 1f : 0f), 0f);
            if (hopsK < 1f && hopIndex != lastHop)
            {
                if (lastHop >= 0) ufoSquash.Punch(0.3f); // 착지할 때 납작
                lastHop = hopIndex;
            }
            else if (hopsK >= 1f && lastHop != hops)
            {
                ufoSquash.Punch(0.35f);
                lastHop = hops;
            }

            // 2) 제목이 통 튀어나옴
            float titleK = Mathf.Clamp01((t - HopsEnd) / (TitleEnd - HopsEnd));
            if (title != null)
            {
                title.gameObject.SetActive(titleK > 0f);
                if (titleK > 0f)
                {
                    float s = titleK < 1f ? Mathf.Lerp(0.3f, 1.15f, titleK) : 1f;
                    title.transform.localScale = titleScale * s; // 프리팹에서 정한 크기 기준
                }
            }
            if (subtitle != null) subtitle.gameObject.SetActive(titleK >= 1f);

            // 3) 터치하세요 깜빡임
            bool ready = t >= TitleEnd;
            if (touch == null) return;
            touch.gameObject.SetActive(ready);
            if (ready) touch.alpha = 0.35f + 0.65f * Mathf.PingPong(Time.time * 1.2f, 1f);
        }
    }

    /// <summary>반짝이는 별 배경(타이틀·로비·로딩·결과 공용).</summary>
    public static class StarField
    {
        public static void Create(Transform parent, int count)
        {
            var a = GameAssets.Instance;
            var root = new GameObject("Stars").transform;
            root.SetParent(parent, false);
            var rng = new System.Random(7);
            for (int i = 0; i < count; i++)
            {
                var sr = a.CreateSprite("Star", a.starSprite != null ? a.starSprite : a.pixelSprite, SortOrder.Background + 1, root);
                float x = Mathf.Lerp(PlayArea.Left, PlayArea.Right, (float)rng.NextDouble());
                float y = Mathf.Lerp(PlayArea.Bottom, PlayArea.Top, (float)rng.NextDouble());
                sr.transform.position = new Vector3(x, y, 0f);
                if (a.starSprite == null) sr.transform.localScale = Vector3.one * 0.25f;
                var tw = sr.gameObject.AddComponent<Twinkle>();
                tw.phase = (float)rng.NextDouble() * 10f;
                tw.speed = 0.5f + (float)rng.NextDouble() * 1.5f;
            }
        }

        private sealed class Twinkle : MonoBehaviour
        {
            public float phase;
            public float speed;
            private SpriteRenderer sr;

            private void Awake() => sr = GetComponent<SpriteRenderer>();

            private void Update()
            {
                var c = sr.color;
                c.a = 0.3f + 0.7f * Mathf.PingPong(Time.unscaledTime * speed + phase, 1f);
                sr.color = c;
            }
        }
    }
}
