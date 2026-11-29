using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BouncyUFO.EditorTools.UIKitBuilder;

namespace BouncyUFO.EditorTools
{
    /// <summary>
    /// 프리팹 UI 공사 2단계(11/29): 타이틀·경고·로딩·결과 화면 프리팹을 "처음 한 번" 만들고 세 장면에 놓는다.
    /// 메뉴 [Bouncy UFO > UI 공사 > 2. 타이틀·로딩·결과 화면 만들기].
    /// - 프리팹은 없을 때만 만든다(사용자가 고친 것은 그대로). 다시 만들려면 그 프리팹을 지우고 메뉴를 다시 누른다.
    /// - 장면에는 없는 것만 넣는다: UICanvas, EventSystem, 화면 프리팹, 장면 스크립트의 view 연결.
    /// 위치 단위: UI 1080×1920 기준(도트 1칸 = 6). 옛 화면의 픽셀 자리 × 6으로 옮겼다.
    /// </summary>
    public static class UIScreensBuilder
    {
        public const string ScreenFolder = Root + "/Prefabs/Screens";
        private const string SceneFolder = "Assets/Game/Scenes/";

        private static readonly Color Yellow = new Color(1f, 0.8f, 0.3f);
        private static readonly Color LabelBlue = new Color(0.75f, 0.8f, 1f);
        private static readonly Color GoldColor = new Color(1f, 0.86f, 0.4f);
        private static readonly Color XpGreen = new Color(0.6f, 1f, 0.7f);

        [MenuItem("Bouncy UFO/UI 공사/2. 타이틀·로딩·결과 화면 만들기")]
        public static void BuildScreensMenu()
        {
            if (!KitReady()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            int made = BuildPrefabs();
            int scenes = 0;
            foreach (var name in new[] { SceneFlow.Title, SceneFlow.Loading, SceneFlow.Result })
            {
                string path = SceneFolder + name + ".unity";
                if (!File.Exists(path)) { Debug.LogWarning("[Bouncy UFO] 장면이 없어요: " + path); continue; }
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (InstallInOpenScene(name)) scenes++;
                EditorSceneManager.SaveScene(scene);
            }
            EditorSceneManager.OpenScene(SceneFolder + SceneFlow.Title + ".unity", OpenSceneMode.Single);
            Debug.Log($"[Bouncy UFO] 화면 프리팹 새로 {made}개, 장면 {scenes}개에 UI를 넣었어요. 폴더 {ScreenFolder}");
            EditorUtility.DisplayDialog("Bouncy UFO",
                $"타이틀·경고·로딩·결과 화면을 만들었어요.\n새로 만든 프리팹: {made}개 (이미 있던 건 그대로 둠)\nUI를 새로 넣은 장면: {scenes}개\n\n" +
                $"{ScreenFolder} 폴더의 프리팹을 열어 자리·색·크기를 고쳐 보세요.\nTitle 장면에서 Play 하면 확인할 수 있어요.", "확인");
        }

        private static bool KitReady()
        {
            if (Prefab("UICanvas") != null && Prefab("Button") != null && Prefab("Bar") != null && Prefab("EventSystem") != null) return true;
            EditorUtility.DisplayDialog("Bouncy UFO", "공용 UI 부품이 없어요. 먼저 [UI 공사 > 1. 공용 UI 부품 만들기]를 눌러 주세요.", "확인");
            return false;
        }

        /// <summary>화면 프리팹 4개를 없을 때만 만든다. 새로 만든 개수.</summary>
        public static int BuildPrefabs()
        {
            FolderOf(ScreenFolder);
            int made = 0;
            made += SavePrefab("HealthWarning_UI", MakeHealthWarning, ScreenFolder);
            made += SavePrefab("Title_UI", MakeTitle, ScreenFolder);
            made += SavePrefab("Loading_UI", MakeLoading, ScreenFolder);
            made += SavePrefab("Result_UI", MakeResult, ScreenFolder);
            AssetDatabase.SaveAssets();
            return made;
        }

        /// <summary>
        /// 열린 장면에 Canvas·EventSystem·화면 프리팹을 (없을 때만) 넣고 장면 스크립트와 연결한다.
        /// GameSceneBuilder가 장면을 새로 만들 때도 부른다. 무언가 넣거나 연결했으면 true.
        /// </summary>
        public static bool InstallInOpenScene(string sceneName)
        {
            if (Prefab("UICanvas") == null) return false;
            BuildPrefabs();
            bool changed = false;

            var cam = Object.FindAnyObjectByType<UICanvasCamera>(FindObjectsInactive.Include);
            GameObject canvas = cam != null ? cam.gameObject : null;
            if (canvas == null)
            {
                canvas = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("UICanvas"));
                canvas.name = "UICanvas";
                changed = true;
            }
            if (Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
            {
                PrefabUtility.InstantiatePrefab(Prefab("EventSystem"));
                changed = true;
            }
            var safe = canvas.transform.Find("SafeArea");
            if (safe == null) safe = canvas.transform;

            // 3-1단계(로비·공용 창): 장면에 맞는 창·로비 화면을 없을 때만 넣는다
            changed |= UIPanelsBuilder.InstallInOpenScene(sceneName, canvas, safe);

            if (sceneName == SceneFlow.Title)
            {
                var view = Ensure<TitleView>("Title_UI", safe, ref changed);
                var warn = Ensure<HealthWarningView>("HealthWarning_UI", canvas.transform, ref changed); // Canvas 바로 아래(화면 전체를 덮게)
                if (view != null && view.warning == null && warn != null)
                {
                    var so = new SerializedObject(view);
                    so.FindProperty("warning").objectReferenceValue = warn;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
                changed |= Link<TitleScreen>(view);
            }
            else if (sceneName == SceneFlow.Loading)
                changed |= Link<LoadingScreen>(Ensure<LoadingView>("Loading_UI", safe, ref changed));
            else if (sceneName == SceneFlow.Result)
                changed |= Link<ResultScene>(Ensure<ResultView>("Result_UI", safe, ref changed));
            else if (sceneName == SceneFlow.Game)
            {
                // 4-1: 게임 HUD. 옛 창(일시정지·튜토리얼)이 위에 있으면 Canvas 버튼을 막는다
                UIHudBuilder.BuildPrefabs();
                Ensure<GameHud>("Game_HUD", safe, ref changed);
                changed |= UIGameBuilder.InstallInGame(canvas); // 4-2: 일시정지·상점·튜토리얼·설정 등
                if (canvas.GetComponent<UILegacyGuard>() == null) { canvas.AddComponent<UILegacyGuard>(); changed = true; }
            }

            if (changed) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return changed;
        }

        private static T Ensure<T>(string prefab, Transform parent, ref bool changed) where T : Component
        {
            var found = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            if (found != null) return found;
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(ScreenFolder + "/" + prefab + ".prefab");
            if (p == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p, parent);
            go.transform.SetAsLastSibling();
            changed = true;
            return go.GetComponent<T>();
        }

        /// <summary>장면 스크립트(TitleScreen 등)의 view 칸이 비어 있으면 연결.</summary>
        private static bool Link<TScreen>(Component view) where TScreen : MonoBehaviour
        {
            if (view == null) return false;
            var screen = Object.FindAnyObjectByType<TScreen>(FindObjectsInactive.Include);
            if (screen == null) return false;
            var so = new SerializedObject(screen);
            var prop = so.FindProperty("view");
            if (prop == null || prop.objectReferenceValue != null) return false;
            prop.objectReferenceValue = view;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        // ---------------- 만들기 도우미 ----------------

        private static void FolderOf(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            FolderOf(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        internal static RectTransform ScreenRoot(string name)
        {
            var rt = Rect(name);
            Stretch(rt);
            return rt;
        }

        /// <summary>글자 하나(가운데 기준 자리·너비). key가 있으면 번역 키(UIText).</summary>
        internal static TextMeshProUGUI Text(Transform parent, string name, string key, float size, Color color, Vector2 pos, float width = 960f,
            TextAlignmentOptions align = TextAlignmentOptions.Center, string sample = null)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(width, size * 1.5f);
            rt.anchoredPosition = pos;
            var t = AddText(rt, UIKitBuilder.Font, size, sample ?? key ?? "");
            t.color = color;
            t.alignment = align;
            if (!string.IsNullOrEmpty(key)) SetKey(t, key);
            return t;
        }

        internal static void SetKey(TMP_Text t, string key)
        {
            var ui = t.GetComponent<UIText>();
            if (ui == null) ui = t.gameObject.AddComponent<UIText>();
            var so = new SerializedObject(ui);
            so.FindProperty("key").stringValue = key;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>공용 부품 프리팹을 중첩으로 넣는다(부품을 고치면 화면에도 반영).</summary>
        internal static GameObject Kit(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(name), parent);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        internal static void Assign(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static Image Fill(RectTransform rt, Color c)
        {
            var img = AddImage(rt, null, c, false);
            img.raycastTarget = false;
            return img;
        }

        // ---------------- 화면 ----------------

        /// <summary>타이틀 글자: 제목·부제·"화면을 터치하세요"·버전. (별·지구·UFO는 게임 그림이라 아직 코드)</summary>
        private static GameObject MakeTitle()
        {
            var root = ScreenRoot("Title_UI");
            var view = root.gameObject.AddComponent<TitleView>();
            view.title = Text(root, "Title", "game.title", 132f, new Color(0.65f, 0.95f, 1f), new Vector2(0f, 420f), 1000f);
            view.subtitle = Text(root, "Subtitle", "game.subtitle", 60f, new Color(1f, 0.85f, 0.45f), new Vector2(0f, 276f));
            view.touch = Text(root, "Touch", "ui.touch_to_start", 56f, Color.white, new Vector2(0f, -420f));
            var ver = Text(root, "Version", null, 40f, new Color(1f, 1f, 1f, 0.4f), Vector2.zero, 600f, TextAlignmentOptions.BottomRight, "v0.1 demo");
            var vrt = ver.rectTransform;
            vrt.anchorMin = vrt.anchorMax = vrt.pivot = new Vector2(1f, 0f);
            vrt.anchoredPosition = new Vector2(-36f, 24f);
            view.version = ver;
            return root.gameObject;
        }

        /// <summary>광과민성 경고: 화면 전체 어두운 바탕 + 노란 테두리 상자 + 제목·문단(세로 자동 정렬) + 터치 안내.</summary>
        private static GameObject MakeHealthWarning()
        {
            var root = ScreenRoot("HealthWarning_UI");
            var view = root.gameObject.AddComponent<HealthWarningView>();

            var back = Rect("Back", root);
            Stretch(back);
            AddImage(back, null, new Color(0.02f, 0.02f, 0.05f, 1f), false); // 뒤 화면 터치도 막음

            var safe = Rect("SafeArea", root);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var box = Rect("Box", safe);
            box.sizeDelta = new Vector2(1056f, 1872f);
            void Edge(string n, Vector2 min, Vector2 max)
            {
                var e = Rect(n, box);
                e.anchorMin = min; e.anchorMax = max;
                e.offsetMin = e.offsetMax = Vector2.zero;
                if (min.x == max.x) e.sizeDelta = new Vector2(Dot, 0f); else e.sizeDelta = new Vector2(0f, Dot);
                Fill(e, Yellow);
            }
            Edge("Top", new Vector2(0f, 1f), new Vector2(1f, 1f));
            Edge("Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f));
            Edge("Left", new Vector2(0f, 0f), new Vector2(0f, 1f));
            Edge("Right", new Vector2(1f, 0f), new Vector2(1f, 1f));

            var content = Rect("Paragraphs", box);
            Stretch(content, 48f);
            content.offsetMin = new Vector2(48f, 180f); // 아래는 터치 안내 자리
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 30f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Text(content, "Icon", null, 120f, new Color(1f, 0.85f, 0.35f), Vector2.zero, 960f, TextAlignmentOptions.Center, "!");
            Text(content, "Title", "warn.title", 64f, new Color(1f, 0.85f, 0.35f), Vector2.zero);
            var line = Rect("Line", content);
            Fill(line, new Color(1f, 0.8f, 0.3f, 0.6f));
            var le = line.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = le.minHeight = Dot;
            for (int i = 1; i <= 5; i++)
            {
                var c = i == 5 ? new Color(0.6f, 0.95f, 1f) : new Color(0.92f, 0.92f, 0.96f);
                Text(content, "P" + i, "warn.p" + i, 50f, c, Vector2.zero, 960f, TextAlignmentOptions.TopLeft);
            }

            var touch = Text(box, "Touch", "warn.touch", 52f, Color.white, Vector2.zero);
            var trt = touch.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0f);
            trt.anchoredPosition = new Vector2(0f, 90f);
            view.touch = touch;
            return root.gameObject;
        }

        /// <summary>로딩: "로딩 중" + 막대 + 팁. (별·지구는 게임 그림이라 아직 코드)</summary>
        private static GameObject MakeLoading()
        {
            var root = ScreenRoot("Loading_UI");
            var view = root.gameObject.AddComponent<LoadingView>();
            view.label = Text(root, "Label", "ui.loading", TitleSize, Color.white, new Vector2(0f, -144f));
            var bar = Kit("Bar", root, new Vector2(0f, -264f), new Vector2(780f, 72f));
            bar.name = "LoadingBar";
            var barLabel = bar.transform.Find("Label");
            if (barLabel != null) barLabel.gameObject.SetActive(false); // 로딩 막대엔 숫자 없음
            view.bar = bar.GetComponent<UIBar>();
            var tip = Text(root, "Tip", "tip.1", 48f, new Color(0.75f, 0.85f, 1f), new Vector2(0f, -456f), 960f);
            tip.rectTransform.sizeDelta = new Vector2(960f, 150f);
            view.tip = tip.GetComponent<UIText>();
            return root.gameObject;
        }

        /// <summary>결과: 창 + 제목·신기록·점수 + 기록 줄들 + 골드 줄들 + 경험치(조종사 자리·Lv·막대) + 다시 하기·로비 버튼.</summary>
        private static GameObject MakeResult()
        {
            var root = ScreenRoot("Result_UI");
            var view = root.gameObject.AddComponent<ResultView>();

            var win = Rect("Window", root);
            win.sizeDelta = new Vector2(960f, 1740f);
            AddImage(win, Ui(2), Color.white).raycastTarget = false;

            view.title = Text(root, "Title", "result.clear", 80f, new Color(0.6f, 1f, 0.6f), new Vector2(0f, 720f));
            view.newRecord = Text(root, "NewRecord", "ui.new_record", 64f, new Color(1f, 0.9f, 0.3f), new Vector2(0f, 612f));
            Text(root, "ScoreLabel", "ui.score", 48f, LabelBlue, new Vector2(0f, 528f));
            view.score = Text(root, "Score", null, 120f, Color.white, new Vector2(0f, 420f), 960f, TextAlignmentOptions.Center, "12345");

            view.best = Row(root, "Best", "ui.best", 288f, Color.white);
            view.round = Row(root, "Round", "launch.stage", 222f, Color.white);
            view.time = Row(root, "Time", "ui.time", 156f, Color.white);
            view.combo = Row(root, "Combo", "ui.result.combo", 90f, Color.white);
            view.meteorGold = Row(root, "Meteor", "ui.gold.meteor", 24f, GoldColor);
            view.stageGold = Row(root, "Stage", "ui.gold.stage", -42f, GoldColor);
            view.clearGold = Row(root, "Clear", "result.clear_gold", -108f, GoldColor);
            var sep = Rect("Separator", root);
            sep.sizeDelta = new Vector2(864f, Dot);
            sep.anchoredPosition = new Vector2(0f, -144f);
            Fill(sep, new Color(1f, 0.86f, 0.4f, 0.5f));
            view.totalGold = Row(root, "Total", "ui.gold.total", -180f, GoldColor);
            view.walletGold = Row(root, "Wallet", "ui.gold.wallet", -246f, new Color(0.8f, 0.8f, 0.85f));

            // 경험치: 왼쪽 조종사 얼굴 자리 + 오른쪽 경험치 줄·Lv·막대
            var pilot = Rect("PilotAnchor", root);
            pilot.sizeDelta = new Vector2(144f, 216f); // 24×36 도트 × 6 (얼굴은 Canvas 위에 코드가 그림)
            pilot.anchoredPosition = new Vector2(-348f, -372f);
            view.pilotAnchor = pilot;
            view.xp = Row(root, "Xp", "ui.result.xp", -324f, XpGreen, 102f, 660f);
            view.level = Text(root, "Level", null, 48f, Color.white, new Vector2(102f, -396f), 660f, TextAlignmentOptions.MidlineLeft, "Lv 1");
            var xpBar = Kit("Bar", root, new Vector2(102f, -456f), new Vector2(660f, 48f));
            xpBar.name = "XpBar";
            var xpLabel = xpBar.transform.Find("Label");
            if (xpLabel != null) xpLabel.gameObject.SetActive(false);
            var xpFill = xpBar.transform.Find("Fill");
            if (xpFill != null) xpFill.GetComponent<Image>().color = XpGreen;
            view.xpBar = xpBar.GetComponent<UIBar>();
            view.levelUp = Text(root, "LevelUp", "ui.result.levelup", 52f, XpGreen, new Vector2(0f, -528f));
            view.unlocked = Text(root, "Unlocked", "result.unlocked", 52f, new Color(1f, 0.9f, 0.5f), new Vector2(0f, -528f));
            view.unlocked.gameObject.SetActive(false);

            view.retry = KitButton(root, "Retry", "ui.retry", new Vector2(0f, -648f), new Vector2(720f, 132f), new Color(0.3f, 0.75f, 0.45f));
            view.lobby = KitButton(root, "Lobby", "ui.to_lobby", new Vector2(0f, -792f), new Vector2(720f, 108f), new Color(0.35f, 0.45f, 0.7f));
            return root.gameObject;
        }

        private static ResultRow Row(Transform parent, string name, string key, float y, Color valueColor, float x = 0f, float width = 864f)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(width, 66f);
            rt.anchoredPosition = new Vector2(x, y);
            var row = rt.gameObject.AddComponent<ResultRow>();
            row.label = Text(rt, "Label", key, 48f, LabelBlue, Vector2.zero, width, TextAlignmentOptions.MidlineLeft);
            Stretch(row.label.rectTransform);
            row.value = Text(rt, "Value", null, 48f, valueColor, Vector2.zero, width, TextAlignmentOptions.MidlineRight, "0");
            Stretch(row.value.rectTransform);
            return row;
        }

        internal static Button KitButton(Transform parent, string name, string key, Vector2 pos, Vector2 size, Color color)
        {
            var go = Kit("Button", parent, pos, size);
            go.name = name;
            go.GetComponent<Image>().color = color;
            var label = go.transform.Find("Content/Label");
            if (label != null) SetKey(label.GetComponent<TMP_Text>(), key);
            return go.GetComponent<Button>();
        }
    }
}
