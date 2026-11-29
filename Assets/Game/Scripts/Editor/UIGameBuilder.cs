using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static BouncyUFO.EditorTools.UIKitBuilder;
using static BouncyUFO.EditorTools.UIScreensBuilder;
using static BouncyUFO.EditorTools.UIPanelsBuilder;

namespace BouncyUFO.EditorTools
{
    /// <summary>
    /// 프리팹 UI 공사 4-2단계(11/29): 게임 장면의 일시정지(Pause_UI)·상점(Shop_UI)·튜토리얼(Tutorial_UI)을 "처음 한 번" 만들고,
    /// Game 장면에 놓는다(+ 설정·크레딧·닉네임·확인 창). 메뉴 [Bouncy UFO > UI 공사 > 4-2. 일시정지·상점·튜토리얼 만들기].
    /// Build All Scenes가 Game 장면을 새로 만들 때도 다시 넣는다 → 모양은 프리팹 파일에서 고친다.
    /// </summary>
    public static class UIGameBuilder
    {
        private const string SceneFolder = "Assets/Game/Scenes/";
        private static readonly Color Blue = new Color(0.3f, 0.4f, 0.7f);

        [MenuItem("Bouncy UFO/UI 공사/4-2. 일시정지·상점·튜토리얼 만들기")]
        public static void BuildMenu()
        {
            if (Prefab("UICanvas") == null || Prefab("Button") == null)
            {
                EditorUtility.DisplayDialog("Bouncy UFO", "공용 UI 부품이 없어요. 먼저 [UI 공사 > 1. 공용 UI 부품 만들기]를 눌러 주세요.", "확인");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            int made = BuildPrefabs() + UIPanelsBuilder.BuildPrefabs();
            string path = SceneFolder + SceneFlow.Game + ".unity";
            bool placed = false;
            if (File.Exists(path))
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                placed = UIScreensBuilder.InstallInOpenScene(SceneFlow.Game);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log($"[Bouncy UFO] 일시정지·상점·튜토리얼 프리팹 새로 {made}개, Game 장면에 넣음: {placed}");
            EditorUtility.DisplayDialog("Bouncy UFO",
                $"일시정지·상점·튜토리얼 화면을 만들었어요. 새로 만든 프리팹: {made}개 (이미 있던 건 그대로 둠)\n\n" +
                "Game 장면을 열어 두었어요. 모양은 프리팹 파일(Screens/Pause_UI·Tutorial_UI, Panels/Shop_UI)에서 고쳐 주세요.", "확인");
        }

        public static int BuildPrefabs()
        {
            int made = 0;
            made += SavePrefab("Pause_UI", MakePause, ScreenFolder);
            made += SavePrefab("Tutorial_UI", MakeTutorial, ScreenFolder);
            made += SavePrefab("Shop_UI", MakeShop, PanelFolder);
            return made;
        }

        /// <summary>Game 장면에 4-2 화면과 창들을 없을 때만 넣는다(UIScreensBuilder.InstallInOpenScene이 부른다).</summary>
        public static bool InstallInGame(GameObject canvas)
        {
            BuildPrefabs();
            bool changed = false;
            changed |= EnsureScreen<PauseMenu>("Pause_UI", canvas.transform);
            changed |= EnsurePanel<UIShopPanel>("Shop_UI", canvas.transform);
            changed |= EnsurePanel<UISettingsPanel>("Settings_UI", canvas.transform);
            changed |= EnsurePanel<UICreditsPanel>("Credits_UI", canvas.transform);
            changed |= EnsurePanel<UINicknamePanel>("Nickname_UI", canvas.transform);
            changed |= EnsureScreen<TutorialView>("Tutorial_UI", canvas.transform, false); // 튜토리얼 때만 TutorialDirector가 켠다
            changed |= EnsurePanel<UIConfirmPanel>("Confirm_UI", canvas.transform);
            return changed;
        }

        private static bool EnsureScreen<T>(string prefab, Transform parent, bool active = true) where T : Component
        {
            if (Object.FindAnyObjectByType<T>(FindObjectsInactive.Include) != null) return false;
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(ScreenFolder + "/" + prefab + ".prefab");
            if (p == null) return false;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p, parent);
            go.transform.SetAsLastSibling();
            go.SetActive(active);
            return true;
        }

        private static TMP_Text LabelOf(Button b)
        {
            var l = b.transform.Find("Content/Label");
            return l != null ? l.GetComponent<TMP_Text>() : null;
        }

        private static RectTransform Anchored(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = Rect(name, parent);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        // ---------------- 일시정지 ----------------

        private static GameObject MakePause()
        {
            var root = ScreenRoot("Pause_UI");
            var menu = root.gameObject.AddComponent<PauseMenu>();

            // 오른쪽 위 "II" 버튼
            var pause = Arrow(root, "PauseButton", "II", Vector2.zero, new Vector2(108f, 96f), new Color(0.3f, 0.35f, 0.55f));
            var prt = (RectTransform)pause.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(1f, 1f);
            prt.anchoredPosition = new Vector2(-60f, -54f);
            var pl = LabelOf(pause);
            if (pl != null) pl.fontSize = 52f;
            menu.pauseButton = pause;

            // 창: 계속하기 / 설정 / 나가기
            var panel = PanelBase<UIPanel>("PausePanel", new Vector2(780f, 780f), "ui.pause", false, out var win);
            panel.transform.SetParent(root, false);
            menu.panel = panel;
            menu.resume = KitButton(win, "Resume", "ui.pause.resume", new Vector2(0f, 120f), new Vector2(600f, 120f), new Color(0.3f, 0.75f, 0.45f));
            menu.settingsButton = KitButton(win, "Settings", "ui.settings", new Vector2(0f, -36f), new Vector2(600f, 120f), new Color(0.45f, 0.5f, 0.6f));
            menu.quit = KitButton(win, "Quit", "ui.pause.quit", new Vector2(0f, -192f), new Vector2(600f, 120f), new Color(0.8f, 0.35f, 0.35f));

            // 지구 함락(결과로 넘어가기 전 잠깐)
            var fallen = Rect("Fallen", root);
            Stretch(fallen);
            AddImage(fallen, null, new Color(0.15f, 0f, 0.02f, 0.55f), false);
            Text(fallen, "Text", "ui.result.title", 96f, new Color(1f, 0.6f, 0.55f), Vector2.zero, 1000f);
            fallen.gameObject.SetActive(false);
            menu.fallen = fallen.gameObject;
            return root.gameObject;
        }

        // ---------------- 튜토리얼 ----------------

        private static GameObject MakeTutorial()
        {
            var root = ScreenRoot("Tutorial_UI");
            var v = root.gameObject.AddComponent<TutorialView>();
            v.dims = new Image[4];
            v.frames = new Image[4];
            string[] sides = { "Top", "Bottom", "Left", "Right" };
            for (int i = 0; i < 4; i++)
            {
                var d = Anchored(root, "Dim" + sides[i], new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                v.dims[i] = Fill(d, new Color(0f, 0f, 0.04f, 0.62f));
                v.dims[i].raycastTarget = true; // 뒤 버튼(조이스틱·일시정지) 막기
            }
            for (int i = 0; i < 4; i++)
            {
                var f = Anchored(root, "Frame" + sides[i], new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                v.frames[i] = Fill(f, new Color(1f, 0.9f, 0.3f));
            }

            var hint = Text(root, "Hint", null, 48f, new Color(1f, 0.9f, 0.45f), Vector2.zero, 1020f, TextAlignmentOptions.Center, "← →");
            var hrt = hint.rectTransform;
            hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0f);
            hrt.anchoredPosition = new Vector2(0f, 624f);
            hrt.sizeDelta = new Vector2(1020f, 150f);
            v.hint = hint;

            var skip = KitButton(root, "Skip", "tut.skip", Vector2.zero, new Vector2(264f, 84f), new Color(0.35f, 0.4f, 0.6f));
            var srt = (RectTransform)skip.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(1f, 1f);
            srt.anchoredPosition = new Vector2(-150f, -180f);
            var sl = LabelOf(skip);
            if (sl != null) sl.fontSize = 40f;
            v.skip = skip;

            var box = Anchored(root, "TextBox", new Vector2(0.5f, 0.5f), new Vector2(0f, 240f), new Vector2(1008f, 432f));
            AddImage(box, Ui(2), Color.white).raycastTarget = false;
            var text = Text(box, "Text", null, 46f, Color.white, Vector2.zero, 900f, TextAlignmentOptions.TopLeft, "튜토리얼 글");
            Stretch(text.rectTransform, 42f);
            v.text = text;
            var arrow = Text(box, "Arrow", null, 40f, new Color(1f, 0.9f, 0.3f), Vector2.zero, 60f, TextAlignmentOptions.Center, "▼");
            var art = arrow.rectTransform;
            art.anchorMin = art.anchorMax = new Vector2(1f, 0f);
            art.anchoredPosition = new Vector2(-54f, 48f);
            v.arrow = arrow;
            v.box = box;
            box.gameObject.SetActive(false); // 고칠 땐 켜서 보고 다시 꺼 두기(실행하면 코드가 켬)
            hint.gameObject.SetActive(false);
            return root.gameObject;
        }

        // ---------------- 상점 ----------------

        private static GameObject MakeShop()
        {
            var p = PanelBase<UIShopPanel>("Shop_UI", new Vector2(1056f, 1284f), "shop.title", false, out var win);
            var gem = Anchored(win, "Gem", new Vector2(0.5f, 0.5f), new Vector2(-84f, 474f), new Vector2(72f, 72f));
            AddImage(gem, SheetSprite("Assets/Art/Sheets/Currency_16x16.png", "Currency_r0_c1"), Color.white, false).raycastTarget = false;
            p.diamonds = Text(win, "Diamonds", null, 64f, new Color(0.85f, 0.95f, 1f), new Vector2(84f, 474f), 240f, TextAlignmentOptions.MidlineLeft, "0");

            var row = Anchored(win, "Cards", new Vector2(0.5f, 0.5f), new Vector2(0f, 96f), new Vector2(1000f, 636f));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            p.cards = new ShopCard[4];
            for (int i = 0; i < 4; i++) p.cards[i] = Card(row, i);

            p.empty = Text(win, "Empty", "shop.empty", 48f, new Color(0.75f, 0.8f, 1f), new Vector2(0f, 96f), 900f);
            p.empty.rectTransform.sizeDelta = new Vector2(900f, 200f);

            p.refresh = Arrow(win, "Refresh", "Refresh 1", new Vector2(-240f, -528f), new Vector2(456f, 108f), new Color(0.45f, 0.4f, 0.75f));
            p.refreshLabel = LabelOf(p.refresh);
            if (p.refreshLabel != null) p.refreshLabel.fontSize = 44f;
            p.leave = KitButton(win, "Leave", "shop.next", new Vector2(240f, -528f), new Vector2(456f, 108f), new Color(0.45f, 0.5f, 0.6f));
            return p.gameObject;
        }

        /// <summary>카드: 테두리(카드 색) + 안쪽 + 아이콘·이름·설명·단계 점 + 아래 가격 버튼. 너비는 상점이 정한다.</summary>
        private static ShopCard Card(Transform row, int i)
        {
            var rt = Rect("Card" + (i + 1), row);
            rt.sizeDelta = new Vector2(312f, 636f);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 312f;
            var c = rt.gameObject.AddComponent<ShopCard>();

            var frame = Rect("Frame", rt);
            frame.anchorMin = new Vector2(0f, 1f); frame.anchorMax = new Vector2(1f, 1f);
            frame.pivot = new Vector2(0.5f, 1f);
            frame.sizeDelta = new Vector2(0f, 516f);
            frame.anchoredPosition = Vector2.zero;
            c.frame = Fill(frame, new Color(1f, 0.45f, 0.4f));
            var inner = Rect("Inner", frame);
            Stretch(inner, 12f);
            Fill(inner, new Color(0.1f, 0.1f, 0.18f));

            var icon = Rect("Icon", frame);
            icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 1f);
            icon.sizeDelta = new Vector2(192f, 192f);
            icon.anchoredPosition = new Vector2(0f, -120f);
            c.icon = AddImage(icon, null, Color.white, false);
            c.icon.raycastTarget = false;
            c.icon.preserveAspect = true;

            c.title = TopText(frame, "Name", -240f, 84f, 40f, Color.white);
            c.desc = TopText(frame, "Desc", -300f, 168f, 32f, new Color(0.78f, 0.82f, 0.95f));
            c.desc.alignment = TextAlignmentOptions.Top;

            var pips = Rect("Pips", frame);
            pips.anchorMin = pips.anchorMax = new Vector2(0.5f, 0f);
            pips.sizeDelta = new Vector2(240f, 18f);
            pips.anchoredPosition = new Vector2(0f, 36f);
            var pl = pips.gameObject.AddComponent<HorizontalLayoutGroup>();
            pl.spacing = 12f;
            pl.childAlignment = TextAnchor.MiddleCenter;
            pl.childControlWidth = pl.childControlHeight = false;
            pl.childForceExpandWidth = pl.childForceExpandHeight = false;
            c.pips = new Image[5];
            for (int k = 0; k < 5; k++)
            {
                var pip = Rect("Pip" + (k + 1), pips);
                pip.sizeDelta = new Vector2(18f, 18f);
                c.pips[k] = Fill(pip, new Color(0.3f, 0.3f, 0.4f));
            }

            // 가격 버튼(카드 아래): 다이아 그림 + 숫자(팔리면 "팔림")
            var buy = Arrow(rt, "Buy", "3", Vector2.zero, new Vector2(0f, 96f), new Color(0.3f, 0.6f, 0.85f));
            var brt = (RectTransform)buy.transform;
            brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.sizeDelta = new Vector2(0f, 96f);
            brt.anchoredPosition = Vector2.zero;
            c.buy = buy;
            c.priceLabel = LabelOf(buy);
            if (c.priceLabel != null) c.priceLabel.fontSize = 44f;
            var content = buy.transform.Find("Content");
            var g = Rect("Gem", content);
            g.anchorMin = g.anchorMax = new Vector2(0.5f, 0.5f);
            g.sizeDelta = new Vector2(48f, 48f);
            g.anchoredPosition = new Vector2(-60f, 0f);
            c.priceGem = AddImage(g, SheetSprite("Assets/Art/Sheets/Currency_16x16.png", "Currency_r0_c1"), Color.white, false);
            c.priceGem.raycastTarget = false;
            return c;
        }

        private static TMP_Text TopText(Transform parent, string name, float y, float height, float size, Color color)
        {
            var t = Text(parent, name, null, size, color, Vector2.zero, 0f, TextAlignmentOptions.Center, name);
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(-24f, height);
            rt.anchoredPosition = new Vector2(0f, y);
            return t;
        }
    }
}
