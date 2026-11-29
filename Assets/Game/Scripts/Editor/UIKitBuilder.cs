using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace BouncyUFO.EditorTools
{
    /// <summary>
    /// 프리팹 UI 공사 1단계(11/29): 공용 UI 부품을 프리팹으로 "처음 한 번" 만든다.
    /// 메뉴 [Bouncy UFO > UI 공사 > 1. 공용 UI 부품 만들기].
    /// - 이미 있는 파일은 절대 덮어쓰지 않는다(사용자가 손본 것을 지키기 위해, "추가만").
    /// - 만든 뒤에는 사용자가 Unity에서 직접 고친다. 고친 프리팹을 다시 만들고 싶으면 그 파일을 지우고 메뉴를 다시 누른다.
    /// 만드는 것: 글꼴 에셋(주아·M PLUS), Canvas(1080×1920), EventSystem, 글자 2종, 버튼, 아이콘 버튼, 탭, 창, 막대, 미리보기 장면.
    /// </summary>
    public static class UIKitBuilder
    {
        public const string Root = "Assets/Game/UI";
        public const string FontFolder = Root + "/Fonts";
        public const string KitFolder = Root + "/Prefabs/Kit";
        public const string PreviewScene = "Assets/Game/Scenes/UIKit_Preview.unity";
        private const string UiSheet = "Assets/Art/Sheets/UI_16x16.png";
        private const string RoundSheet = "Assets/Art/Sheets/UIRound_32x32.png";

        public const string JuaFontPath = FontFolder + "/Jua SDF.asset";
        public const string JaFontPath = FontFolder + "/MPLUSRounded1c SDF.asset";

        // UI 크기 기준(1080×1920). 도트 1칸 = 6
        public const float Dot = 6f;
        public const float TitleSize = 72f;
        public const float BodySize = 56f;

        [MenuItem("Bouncy UFO/UI 공사/1. 공용 UI 부품 만들기")]
        public static void BuildKit()
        {
            Folder(Root); Folder(FontFolder); Folder(Root + "/Prefabs"); Folder(KitFolder);
            AssetDatabase.ImportAsset(UiSheet, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(RoundSheet, ImportAssetOptions.ForceUpdate);

            var jua = LoadOrCreateFont("Assets/Art/Fonts/Jua/Jua-Regular.ttf", JuaFontPath, "Jua SDF");
            var ja = LoadOrCreateFont("Assets/Art/Fonts/MPLUSRounded1c/MPLUSRounded1c-Bold.ttf", JaFontPath, "MPLUSRounded1c SDF");
            if (jua != null && ja != null && (jua.fallbackFontAssetTable == null || !jua.fallbackFontAssetTable.Contains(ja)))
            {
                jua.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { ja };
                EditorUtility.SetDirty(jua);
            }

            int made = 0;
            made += SavePrefab("UICanvas", MakeCanvas);
            made += SavePrefab("EventSystem", MakeEventSystem);
            made += SavePrefab("Text_Title", () => MakeText("Text_Title", jua, TitleSize, "Title"));
            made += SavePrefab("Text_Body", () => MakeText("Text_Body", jua, BodySize, "Body"));
            made += SavePrefab("Button", () => MakeButton("Button", jua, new Vector2(600f, 132f), new Color(0.3f, 0.75f, 0.45f), "Button"));
            made += SavePrefab("IconButton", () => MakeIconButton(jua));
            made += SavePrefab("Tab", () => MakeTab(jua));
            made += SavePrefab("Bar", MakeBar);
            made += SavePrefab("Panel", () => MakePanel(jua));
            AssetDatabase.SaveAssets();

            bool scene = MakePreviewScene();
            Debug.Log($"[Bouncy UFO] 공용 UI 부품: 새로 만든 프리팹 {made}개 (이미 있던 건 그대로). 폴더 {KitFolder}" + (scene ? $", 미리보기 장면 {PreviewScene}" : ""));
            EditorUtility.DisplayDialog("Bouncy UFO",
                $"공용 UI 부품을 만들었어요.\n새로 만든 프리팹: {made}개 (이미 있던 건 그대로 둠)\n\n" +
                $"{KitFolder} 폴더에서 열어 고쳐 보세요.\n미리보기 장면: {PreviewScene}", "확인");
        }

        /// <summary>
        /// 이미 만든 UICanvas 프리팹을 카메라 방식(Screen Space - Camera)으로 바꾼다(11/29 사용자 요청).
        /// 바꾸는 것: Render Mode·Plane Distance·Sorting Order와 카메라 자동 연결 부품만. 나머지(사용자가 고친 것)는 그대로.
        /// </summary>
        [MenuItem("Bouncy UFO/UI 공사/1-1. Canvas를 카메라 방식으로")]
        public static void CanvasToCameraMode()
        {
            string path = KitFolder + "/UICanvas.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { EditorUtility.DisplayDialog("Bouncy UFO", "UICanvas 프리팹이 없어요. 1번 메뉴를 먼저 눌러 주세요.", "확인"); return; }
            var root = PrefabUtility.LoadPrefabContents(path);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 1000;
            if (root.GetComponent<UICanvasCamera>() == null) root.AddComponent<UICanvasCamera>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Bouncy UFO", "UICanvas를 카메라 방식(Screen Space - Camera)으로 바꿨어요.\n장면에 놓으면 Main Camera가 자동으로 연결돼요.", "확인");
        }

        // ---------------- 공통 ----------------

        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static Sprite Ui(int c) => Sheet(UiSheet, "UI_r0_c" + c);
        public static Sprite Round(int c) => Sheet(RoundSheet, "UIRound_r0_c" + c);

        private static Sprite Sheet(string path, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(s => s.name == name);

        public static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(JuaFontPath);

        /// <summary>프리팹이 없을 때만 만든다(있으면 0, 만들면 1).</summary>
        public static int SavePrefab(string name, System.Func<GameObject> make, string folder = KitFolder)
        {
            string path = folder + "/" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return 0;
            var go = make();
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return 1;
        }

        public static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(KitFolder + "/" + name + ".prefab");

        private static TMP_FontAsset LoadOrCreateFont(string ttfPath, string assetPath, string name)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null) { Debug.LogError("[Bouncy UFO] 글꼴 파일이 없습니다: " + ttfPath); return null; }
            // 필요한 글자만 그때그때 아틀라스에 추가(Dynamic). SDF라 어떤 크기에서도 또렷
            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = name;
            AssetDatabase.CreateAsset(fa, assetPath);
            for (int i = 0; i < fa.atlasTextures.Length; i++)
            {
                var t = fa.atlasTextures[i];
                if (t == null) continue;
                t.name = name + " Atlas" + (i > 0 ? " " + i : "");
                AssetDatabase.AddObjectToAsset(t, fa);
            }
            fa.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        public static RectTransform Rect(string name, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            if (parent != null) go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static Image AddImage(RectTransform rt, Sprite sprite, Color color, bool sliced = true)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 1f;
            return img;
        }

        public static TextMeshProUGUI AddText(RectTransform rt, TMP_FontAsset font, float size, string text, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.text = text;
            t.alignment = align;
            t.color = Color.white;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            rt.gameObject.AddComponent<UIText>();
            return t;
        }

        // ---------------- 부품 ----------------

        /// <summary>화면 전체 UI 판: 1080×1920 기준, 화면 비율이 달라도 다 보이게(Expand). 도트 1칸 = 6.</summary>
        private static GameObject MakeCanvas()
        {
            var go = new GameObject("UICanvas", typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; // 11/29 사용자 결정: 카메라 방식
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 1000; // 게임 물체(스프라이트)보다 위
            go.AddComponent<UICanvasCamera>();
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 96f; // 그림 PPU 16 × 6 → 도트 1칸 = UI 6
            go.AddComponent<GraphicRaycaster>();
            var safe = Rect("SafeArea", go.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            return go;
        }

        private static GameObject MakeEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
            return go;
        }

        private static GameObject MakeText(string name, TMP_FontAsset font, float size, string sample)
        {
            var rt = Rect(name);
            rt.sizeDelta = new Vector2(800f, size * 1.4f);
            AddText(rt, font, size, sample);
            return rt.gameObject;
        }

        /// <summary>버튼: 9칸 늘리기 그림(흰색 → Image 색으로 물들임), 누르면 눌린 그림·글자 1칸 내려감·딸깍.</summary>
        public static GameObject MakeButton(string name, TMP_FontAsset font, Vector2 size, Color color, string label)
        {
            var rt = Rect(name);
            rt.sizeDelta = size;
            var img = AddImage(rt, Ui(0), color);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { pressedSprite = Ui(1), selectedSprite = Ui(0), highlightedSprite = Ui(0), disabledSprite = Ui(1) };
            var content = Rect("Content", rt);
            Stretch(content);
            var labelRt = Rect("Label", content);
            Stretch(labelRt, Dot * 2f);
            var t = AddText(labelRt, font, BodySize, label);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            // 글자에 1칸 그림자(도트 느낌)
            t.fontStyle = FontStyles.Normal;
            rt.gameObject.AddComponent<UIButtonFx>();
            return rt.gameObject;
        }

        private static GameObject MakeIconButton(TMP_FontAsset font)
        {
            var go = MakeButton("IconButton", font, new Vector2(132f, 132f), new Color(0.35f, 0.55f, 0.9f), "");
            go.GetComponent<Image>().sprite = Ui(6);
            var content = go.transform.Find("Content");
            Object.DestroyImmediate(content.Find("Label").gameObject);
            var icon = Rect("Icon", content);
            icon.sizeDelta = new Vector2(96f, 96f); // 16칸 아이콘 × 6
            // 기본 아이콘(설정 톱니). 쓸 때 Image의 Source Image만 바꾸면 된다
            var gear = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Sheets/Icons_16x16.png").OfType<Sprite>().FirstOrDefault(s => s.name == "Icons_r0_c1");
            var img = AddImage(icon, gear, Color.white, false);
            img.raycastTarget = false;
            img.preserveAspect = true;
            return go;
        }

        private static GameObject MakeTab(TMP_FontAsset font)
        {
            var go = MakeButton("Tab", font, new Vector2(240f, 96f), new Color(0.3f, 0.4f, 0.7f), "Tab");
            go.GetComponent<Image>().sprite = Ui(3);
            return go;
        }

        /// <summary>막대: 틀(검은 안) + 채움(흰색 → 색). UIBar.Value로 길이.</summary>
        private static GameObject MakeBar()
        {
            var rt = Rect("Bar");
            rt.sizeDelta = new Vector2(600f, 72f);
            AddImage(rt, Ui(4), Color.white);
            var fill = Rect("Fill", rt);
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one;
            fill.offsetMin = new Vector2(Dot * 2f, Dot * 2f); fill.offsetMax = new Vector2(-Dot * 2f, -Dot * 2f);
            // 채움은 왼쪽 기준으로 줄어들게: 앵커 오른쪽을 값만큼
            var fillImg = AddImage(fill, Ui(5), new Color(0.9f, 0.15f, 0.25f));
            fillImg.raycastTarget = false;
            var bar = rt.gameObject.AddComponent<UIBar>();
            var so = new SerializedObject(bar);
            so.FindProperty("fill").objectReferenceValue = fill;
            so.ApplyModifiedPropertiesWithoutUndo();
            var label = Rect("Label", rt);
            Stretch(label);
            AddText(label, Font, BodySize * 0.8f, "75/100");
            return rt.gameObject;
        }

        /// <summary>창: Dim(뒤 어둡게) + Window(창 그림) + 제목 + 닫기 버튼 + Content. UIPanel이 열고 닫는다.</summary>
        private static GameObject MakePanel(TMP_FontAsset font)
        {
            var rt = Rect("Panel");
            Stretch(rt);
            var dim = Rect("Dim", rt);
            Stretch(dim);
            AddImage(dim, null, new Color(0f, 0f, 0.05f, 0.6f), false);

            var win = Rect("Window", rt);
            win.sizeDelta = new Vector2(960f, 1440f);
            AddImage(win, Ui(2), Color.white);

            var title = Rect("Title", win);
            title.anchorMin = new Vector2(0f, 1f); title.anchorMax = new Vector2(1f, 1f);
            title.pivot = new Vector2(0.5f, 1f);
            title.sizeDelta = new Vector2(-240f, 120f);
            title.anchoredPosition = new Vector2(0f, -36f);
            var tt = AddText(title, font, TitleSize, "Title");
            tt.color = new Color(1f, 0.9f, 0.5f);

            var close = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("IconButton"));
            GameObject closeGo;
            if (close != null) { PrefabUtility.UnpackPrefabInstance(close, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); closeGo = close; }
            else closeGo = MakeIconButton(font);
            closeGo.name = "CloseButton";
            var crt = (RectTransform)closeGo.transform;
            crt.SetParent(win, false);
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 1f);
            crt.sizeDelta = new Vector2(108f, 108f);
            crt.anchoredPosition = new Vector2(-30f, -30f);
            closeGo.GetComponent<Image>().color = new Color(0.85f, 0.35f, 0.4f);
            var oldIcon = crt.Find("Content/Icon");
            if (oldIcon != null) Object.DestroyImmediate(oldIcon.gameObject); // 닫기 버튼은 아이콘 대신 X 글자
            var x = Rect("X", crt.Find("Content"));
            Stretch(x);
            AddText(x, font, TitleSize, "X");

            var content = Rect("Content", win);
            Stretch(content, 48f);
            content.offsetMax = new Vector2(-48f, -180f);

            var panel = rt.gameObject.AddComponent<UIPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("window").objectReferenceValue = win;
            so.FindProperty("closeButton").objectReferenceValue = closeGo.GetComponent<Button>();
            so.FindProperty("openOnStart").boolValue = true; // 미리보기·편집할 때 보이게(실제 화면에선 코드가 연다)
            so.ApplyModifiedPropertiesWithoutUndo();
            return rt.gameObject;
        }

        // ---------------- 미리보기 장면 ----------------

        /// <summary>모든 부품을 한 화면에 늘어놓은 장면(빌드에는 안 들어감). 없을 때만 만든다.</summary>
        private static bool MakePreviewScene()
        {
            if (File.Exists(PreviewScene)) return false;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.04f, 0.1f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            PrefabUtility.InstantiatePrefab(Prefab("EventSystem"));
            var canvas = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("UICanvas"));
            var safe = canvas.transform.Find("SafeArea");

            Place("Text_Title", safe, new Vector2(0f, 820f));
            Place("Text_Body", safe, new Vector2(0f, 700f));
            Place("Button", safe, new Vector2(0f, 540f));
            Place("IconButton", safe, new Vector2(-200f, 360f));
            Place("Tab", safe, new Vector2(120f, 360f));
            Place("Bar", safe, new Vector2(0f, 200f));
            var panel = Place("Panel", safe, Vector2.zero);
            if (panel != null)
            {
                var prt = (RectTransform)panel.transform;
                Stretch(prt);
                prt.Find("Window").GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -400f);
                prt.Find("Window").GetComponent<RectTransform>().sizeDelta = new Vector2(960f, 800f);
            }
            EditorSceneManager.SaveScene(scene, PreviewScene);
            return true;
        }

        private static GameObject Place(string prefab, Transform parent, Vector2 pos)
        {
            var p = Prefab(prefab);
            if (p == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p, parent);
            ((RectTransform)go.transform).anchoredPosition = pos;
            return go;
        }
    }
}
