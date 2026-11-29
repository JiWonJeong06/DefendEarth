using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static BouncyUFO.EditorTools.UIKitBuilder;
using static BouncyUFO.EditorTools.UIScreensBuilder;

namespace BouncyUFO.EditorTools
{
    /// <summary>
    /// 프리팹 UI 공사 3-1단계(11/29): 로비 화면(Lobby_UI)과 창 5개(확인·닉네임·프로필·꾸미기·순위표)를 "처음 한 번" 만들고 장면에 놓는다.
    /// 메뉴 [Bouncy UFO > UI 공사 > 3-1. 로비·공용 창 만들기].
    /// - 프리팹은 없을 때만 만든다. 장면에는 없는 것만 넣는다(창은 꺼진 채로 Canvas 바로 아래, 켜서 보며 고치면 된다).
    /// - Title 장면: 확인·닉네임 창. Lobby 장면: 로비 화면 + 창 5개. 두 장면의 Canvas에 UILegacyGuard(옛 창이 위면 Canvas 버튼 막기).
    /// </summary>
    public static class UIPanelsBuilder
    {
        public const string PanelFolder = Root + "/Prefabs/Panels";
        private const string SceneFolder = "Assets/Game/Scenes/";
        private const string CharacterSheet = "Assets/Art/Sheets/Character_24x36.png";
        private const string CurrencySheet = "Assets/Art/Sheets/Currency_16x16.png";
        private const string IconSheet = "Assets/Art/Sheets/Icons_16x16.png";

        private static readonly Color LabelBlue = new Color(0.75f, 0.8f, 1f);
        private static readonly Color ArrowBlue = new Color(0.3f, 0.4f, 0.7f);
        private static readonly Color XpGreen = new Color(0.6f, 1f, 0.7f);
        private static readonly Color LevelYellow = new Color(1f, 0.85f, 0.35f);

        [MenuItem("Bouncy UFO/UI 공사/3-1. 로비·공용 창 만들기")]
        public static void BuildMenu()
        {
            if (Prefab("UICanvas") == null || Prefab("Button") == null)
            {
                EditorUtility.DisplayDialog("Bouncy UFO", "공용 UI 부품이 없어요. 먼저 [UI 공사 > 1. 공용 UI 부품 만들기]를 눌러 주세요.", "확인");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            int made = BuildPrefabs();
            int scenes = 0;
            foreach (var name in new[] { SceneFlow.Title, SceneFlow.Lobby })
            {
                string path = SceneFolder + name + ".unity";
                if (!File.Exists(path)) { Debug.LogWarning("[Bouncy UFO] 장면이 없어요: " + path); continue; }
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (UIScreensBuilder.InstallInOpenScene(name)) scenes++;
                EditorSceneManager.SaveScene(scene);
            }
            EditorSceneManager.OpenScene(SceneFolder + SceneFlow.Lobby + ".unity", OpenSceneMode.Single);
            Debug.Log($"[Bouncy UFO] 로비·공용 창 프리팹 새로 {made}개, 장면 {scenes}개에 넣었어요.");
            EditorUtility.DisplayDialog("Bouncy UFO",
                $"로비 화면과 창들(확인·닉네임·프로필·꾸미기·순위표·출격 준비·설정·크레딧·도감)을 만들었어요.\n새로 만든 프리팹: {made}개 (이미 있던 건 그대로 둠)\nUI를 새로 넣은 장면: {scenes}개\n\n" +
                $"Lobby 장면을 열어 두었어요. Hierarchy의 UICanvas 아래 창을 켜서 보며 고치고, 다 고치면 다시 꺼 두세요(켜 둬도 시작할 땐 닫혀요).", "확인");
        }

        public static int BuildPrefabs()
        {
            if (!AssetDatabase.IsValidFolder(PanelFolder)) AssetDatabase.CreateFolder(Root + "/Prefabs", "Panels");
            int made = 0;
            made += SavePrefab("Confirm_UI", MakeConfirm, PanelFolder);
            made += SavePrefab("Nickname_UI", MakeNickname, PanelFolder);
            made += SavePrefab("Profile_UI", MakeProfile, PanelFolder);
            made += SavePrefab("Customize_UI", MakeCustomize, PanelFolder);
            made += SavePrefab("Ranking_UI", MakeRanking, PanelFolder);
            made += SavePrefab("Lobby_UI", MakeLobby, ScreenFolder);
            made += UIPanelsBuilder2.BuildPrefabs(); // 3-2: 설정·크레딧·출격 준비·도감(+ 공용 부품 Slider)
            AssetDatabase.SaveAssets();
            return made;
        }

        /// <summary>장면에 맞는 창·로비 화면을 없을 때만 넣는다(UIScreensBuilder.InstallInOpenScene이 부른다).</summary>
        public static bool InstallInOpenScene(string sceneName, GameObject canvas, Transform safe)
        {
            if (sceneName != SceneFlow.Title && sceneName != SceneFlow.Lobby) return false;
            BuildPrefabs();
            bool changed = false;

            if (canvas.GetComponent<UILegacyGuard>() == null)
            {
                canvas.AddComponent<UILegacyGuard>(); // CanvasGroup도 같이 붙음
                changed = true;
            }

            if (sceneName == SceneFlow.Lobby)
            {
                var view = Object.FindAnyObjectByType<LobbyView>(FindObjectsInactive.Include);
                if (view == null)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ScreenFolder + "/Lobby_UI.prefab"), safe);
                    view = go.GetComponent<LobbyView>();
                    changed = true;
                }
                var screen = Object.FindAnyObjectByType<LobbyScreen>(FindObjectsInactive.Include);
                if (screen != null)
                {
                    var so = new SerializedObject(screen);
                    var prop = so.FindProperty("view");
                    if (prop != null && prop.objectReferenceValue == null)
                    {
                        prop.objectReferenceValue = view;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        changed = true;
                    }
                }
                changed |= EnsurePanel<UIProfilePanel>("Profile_UI", canvas.transform);
                changed |= EnsurePanel<UICustomizePanel>("Customize_UI", canvas.transform);
                changed |= EnsurePanel<UIRankingPanel>("Ranking_UI", canvas.transform);
                changed |= EnsurePanel<UILaunchPanel>("Launch_UI", canvas.transform);
                changed |= EnsurePanel<UISettingsPanel>("Settings_UI", canvas.transform);
                changed |= EnsurePanel<UICreditsPanel>("Credits_UI", canvas.transform);
                changed |= EnsurePanel<UIEncyclopediaPanel>("Encyclopedia_UI", canvas.transform);
            }
            changed |= EnsurePanel<UINicknamePanel>("Nickname_UI", canvas.transform);
            changed |= EnsurePanel<UIConfirmPanel>("Confirm_UI", canvas.transform); // 확인 창은 맨 뒤(다른 창 위에 뜨게)
            return changed;
        }

        internal static bool EnsurePanel<T>(string prefab, Transform canvas) where T : UIPanel
        {
            if (Object.FindAnyObjectByType<T>(FindObjectsInactive.Include) != null) return false;
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(PanelFolder + "/" + prefab + ".prefab");
            if (p == null) return false;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p, canvas);
            go.transform.SetAsLastSibling();
            go.SetActive(false); // 꺼진 채로(켜서 보며 고치기)
            return true;
        }

        // ---------------- 도우미 ----------------

        internal static Sprite SheetSprite(string path, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(s => s.name == name);

        private static Sprite CharacterPart(int row) => SheetSprite(CharacterSheet, "Character_r" + row + "_c0");

        /// <summary>창 틀: 화면 전체 Dim + 가운데 Window(UI 시트 c2) + 제목 + 닫기(X) 버튼. 부품 T를 붙여 돌려준다.</summary>
        internal static T PanelBase<T>(string name, Vector2 size, string titleKey, bool withClose, out RectTransform window) where T : UIPanel
        {
            var root = ScreenRoot(name);
            var dim = Rect("Dim", root);
            Stretch(dim);
            AddImage(dim, null, new Color(0f, 0f, 0.05f, 0.65f), false); // 뒤를 어둡게 + 뒤 버튼 막기

            window = Rect("Window", root);
            window.sizeDelta = size;
            AddImage(window, Ui(2), Color.white);

            if (!string.IsNullOrEmpty(titleKey))
            {
                var t = Text(window, "Title", titleKey, TitleSize, new Color(0.75f, 0.85f, 1f), Vector2.zero, size.x - 240f);
                var trt = t.rectTransform;
                trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
                trt.pivot = new Vector2(0.5f, 1f);
                trt.anchoredPosition = new Vector2(0f, -36f);
            }

            Button close = null;
            if (withClose)
            {
                close = Arrow(window, "CloseButton", "X", Vector2.zero, new Vector2(108f, 108f), new Color(0.85f, 0.35f, 0.4f));
                var crt = (RectTransform)close.transform;
                crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(1f, 1f);
                crt.anchoredPosition = new Vector2(-30f, -30f);
            }

            var panel = root.gameObject.AddComponent<T>();
            var so = new SerializedObject(panel);
            so.FindProperty("window").objectReferenceValue = window;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        /// <summary>글자가 정해진(번역 안 하는) 작은 버튼: &lt; &gt; X 등.</summary>
        internal static Button Arrow(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color color)
        {
            var go = Kit("Button", parent, pos, size);
            go.name = name;
            go.GetComponent<Image>().color = color;
            var l = go.transform.Find("Content/Label");
            if (l != null)
            {
                var t = l.GetComponent<TMP_Text>();
                SetKey(t, "");
                t.text = label;
                t.fontSize = TitleSize;
            }
            return go.GetComponent<Button>();
        }

        /// <summary>Canvas 조종사: 6부품 Image(꽉 차게). 1배 = 144×216. 편집용으로 각 부품 첫 칸 그림을 넣어 둔다.</summary>
        internal static UIPilot Pilot(Transform parent, Vector2 pos, int scale)
        {
            var rt = Rect("Pilot", parent);
            rt.sizeDelta = new Vector2(24f * Dot * scale, 36f * Dot * scale);
            rt.anchoredPosition = pos;
            var p = rt.gameObject.AddComponent<UIPilot>();
            Image Part(string n, Sprite s)
            {
                var c = Rect(n, rt);
                Stretch(c);
                var img = AddImage(c, s, Color.white, false);
                img.raycastTarget = false;
                img.enabled = s != null;
                return img;
            }
            p.backHair = Part("BackHair", CharacterPart(1));
            p.body = Part("Body", CharacterPart(0));
            p.outfit = Part("Outfit", CharacterPart(4));
            p.eyes = Part("Eyes", CharacterPart(3));
            p.frontHair = Part("FrontHair", CharacterPart(2));
            p.headwear = Part("Headwear", null);
            return p;
        }

        internal static UIBar Bar(Transform parent, string name, Vector2 pos, Vector2 size, Color fill)
        {
            var go = Kit("Bar", parent, pos, size);
            go.name = name;
            var label = go.transform.Find("Label");
            if (label != null) label.gameObject.SetActive(false);
            var f = go.transform.Find("Fill");
            if (f != null) f.GetComponent<Image>().color = fill;
            return go.GetComponent<UIBar>();
        }

        /// <summary>왼쪽 이름(번역 키) + 오른쪽 값 한 줄. 값 글자를 돌려준다.</summary>
        internal static TMP_Text StatRow(Transform parent, string name, string key, float y, float width)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(width, 66f);
            rt.anchoredPosition = new Vector2(0f, y);
            var label = Text(rt, "Label", key, 48f, LabelBlue, Vector2.zero, width, TextAlignmentOptions.MidlineLeft);
            Stretch(label.rectTransform);
            var value = Text(rt, "Value", null, 48f, Color.white, Vector2.zero, width, TextAlignmentOptions.MidlineRight, "0");
            Stretch(value.rectTransform);
            return value;
        }

        // ---------------- 창 ----------------

        private static GameObject MakeConfirm()
        {
            var p = PanelBase<UIConfirmPanel>("Confirm_UI", new Vector2(900f, 540f), null, false, out var win);
            p.message = Text(win, "Message", "ui.quit_confirm", 60f, Color.white, new Vector2(0f, 90f), 816f);
            p.message.rectTransform.sizeDelta = new Vector2(816f, 220f);
            p.yes = KitButton(win, "Yes", "ui.yes", new Vector2(-204f, -150f), new Vector2(348f, 120f), new Color(0.8f, 0.35f, 0.35f));
            p.no = KitButton(win, "No", "ui.no", new Vector2(204f, -150f), new Vector2(348f, 120f), new Color(0.35f, 0.45f, 0.7f));
            return p.gameObject;
        }

        private static GameObject MakeNickname()
        {
            var p = PanelBase<UINicknamePanel>("Nickname_UI", new Vector2(1032f, 800f), "nick.title", true, out var win);

            // 입력 칸(TMP 기본 입력 칸): 배경 + 글자 영역(Text Area) 안에 안내 글(Placeholder)과 글자(Text)
            var fieldRt = Rect("InputField", win);
            fieldRt.sizeDelta = new Vector2(888f, 132f);
            fieldRt.anchoredPosition = new Vector2(0f, 130f);
            var bg = AddImage(fieldRt, Ui(4), new Color(0.6f, 0.7f, 1f));
            var area = Rect("Text Area", fieldRt);
            Stretch(area, 30f);
            area.gameObject.AddComponent<RectMask2D>();
            var placeholder = Rect("Placeholder", area);
            Stretch(placeholder);
            var ph = AddText(placeholder, UIKitBuilder.Font, 60f, "...", TextAlignmentOptions.MidlineLeft);
            ph.color = new Color(1f, 1f, 1f, 0.35f);
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            var textRt = Rect("Text", area);
            Stretch(textRt);
            var tx = AddText(textRt, UIKitBuilder.Font, 60f, "", TextAlignmentOptions.MidlineLeft);
            tx.textWrappingMode = TextWrappingModes.NoWrap;
            Object.DestroyImmediate(textRt.GetComponent<UIText>()); // 입력 글자는 번역하지 않음
            Object.DestroyImmediate(placeholder.GetComponent<UIText>());
            var field = fieldRt.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = bg;
            field.textViewport = area;
            field.textComponent = tx;
            field.placeholder = ph;
            field.fontAsset = UIKitBuilder.Font;
            field.pointSize = 60f;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.characterLimit = Nickname.InputLimit;
            field.caretWidth = 6;
            field.customCaretColor = true;
            field.caretColor = Color.white;
            field.selectionColor = new Color(0.4f, 0.6f, 1f, 0.5f);
            p.field = field;

            p.message = Text(win, "Message", "nick.rules", 46f, LabelBlue, new Vector2(0f, -30f), 900f);
            p.message.rectTransform.sizeDelta = new Vector2(900f, 200f);
            p.apply = KitButton(win, "Apply", "nick.apply", new Vector2(-204f, -270f), new Vector2(348f, 120f), new Color(0.3f, 0.75f, 0.45f));
            p.cancel = KitButton(win, "Cancel", "ui.cancel", new Vector2(204f, -270f), new Vector2(348f, 120f), new Color(0.45f, 0.5f, 0.6f));
            return p.gameObject;
        }

        private static GameObject MakeProfile()
        {
            var p = PanelBase<UIProfilePanel>("Profile_UI", new Vector2(984f, 1560f), "profile.title", true, out var win);
            p.pilot = Pilot(win, new Vector2(0f, 432f), 2);
            p.nickname = Text(win, "Nickname", null, TitleSize, Color.white, new Vector2(-84f, 150f), 624f, TextAlignmentOptions.Center, "Nickname");
            p.rename = KitButton(win, "Rename", "ui.settings.rename", new Vector2(336f, 150f), new Vector2(228f, 96f), ArrowBlue);
            p.level = Text(win, "Level", null, 52f, LevelYellow, new Vector2(0f, 60f), 600f, TextAlignmentOptions.Center, "Lv 1");
            p.xpBar = Bar(win, "XpBar", new Vector2(0f, -6f), new Vector2(600f, 48f), XpGreen);
            p.xpText = Text(win, "XpText", null, 44f, new Color(0.7f, 0.8f, 0.95f), new Vector2(0f, -72f), 600f, TextAlignmentOptions.Center, "0 / 100 XP");
            p.playTime = StatRow(win, "PlayTime", "profile.playtime", -180f, 840f);
            p.runs = StatRow(win, "Runs", "profile.runs", -270f, 840f);
            p.bestScore = StatRow(win, "BestScore", "profile.best", -360f, 840f);
            p.bestCombo = StatRow(win, "BestCombo", "ui.profile.combo", -450f, 840f);
            p.customize = KitButton(win, "Customize", "ui.custom", new Vector2(0f, -630f), new Vector2(720f, 120f), new Color(0.75f, 0.45f, 0.8f));
            return p.gameObject;
        }

        private static readonly string[] CustomKeys =
        {
            "ui.custom.hairstyle", "ui.custom.haircolor", "ui.custom.headwear", "ui.custom.eyes",
            "ui.custom.eyecolor", "ui.custom.skin", "ui.custom.outfit",
        };

        private static GameObject MakeCustomize()
        {
            var p = PanelBase<UICustomizePanel>("Customize_UI", new Vector2(1020f, 1740f), "ui.custom", true, out var win);
            p.preview = Pilot(win, new Vector2(0f, 500f), 2);
            p.preview.refreshOnEnable = false; // 창이 고르는 중인 모습을 넣는다
            int n = UICustomizePanel.Parts;
            p.values = new TMP_Text[n];
            p.prevButtons = new Button[n];
            p.nextButtons = new Button[n];
            for (int i = 0; i < n; i++)
            {
                float y = 210f - i * 108f;
                var row = Rect("Row" + i, win);
                row.sizeDelta = new Vector2(900f, 96f);
                row.anchoredPosition = new Vector2(0f, y);
                var label = Text(row, "Label", CustomKeys[i], 48f, LabelBlue, Vector2.zero, 900f, TextAlignmentOptions.MidlineLeft);
                Stretch(label.rectTransform);
                p.prevButtons[i] = Arrow(row, "Prev", "<", new Vector2(84f, 0f), new Vector2(108f, 90f), ArrowBlue);
                p.values[i] = Text(row, "Value", null, 48f, Color.white, new Vector2(240f, 0f), 200f, TextAlignmentOptions.Center, "1 / 3");
                p.nextButtons[i] = Arrow(row, "Next", ">", new Vector2(396f, 0f), new Vector2(108f, 90f), ArrowBlue);
            }
            p.revert = KitButton(win, "Revert", "ui.custom.revert", new Vector2(-228f, -600f), new Vector2(408f, 108f), new Color(0.45f, 0.5f, 0.6f));
            p.apply = KitButton(win, "Apply", "ui.custom.apply", new Vector2(228f, -600f), new Vector2(408f, 108f), new Color(0.3f, 0.75f, 0.45f));
            var note = Text(win, "Note", "ui.custom.note", 40f, new Color(0.6f, 0.65f, 0.8f), new Vector2(0f, -740f), 900f);
            note.rectTransform.sizeDelta = new Vector2(900f, 120f);
            return p.gameObject;
        }

        private static GameObject MakeRanking()
        {
            var p = PanelBase<UIRankingPanel>("Ranking_UI", new Vector2(1020f, 1500f), "ui.ranking", true, out var win);
            p.prev = Arrow(win, "Prev", "<", new Vector2(-240f, 560f), new Vector2(96f, 84f), ArrowBlue);
            p.next = Arrow(win, "Next", ">", new Vector2(240f, 560f), new Vector2(96f, 84f), ArrowBlue);
            p.roundLabel = Text(win, "Round", null, TitleSize, new Color(1f, 0.9f, 0.5f), new Vector2(0f, 560f), 360f, TextAlignmentOptions.Center, "1-1");

            var header = Rect("Header", win);
            header.sizeDelta = new Vector2(900f, 66f);
            header.anchoredPosition = new Vector2(0f, 460f);
            Stretch(Text(header, "Rank", null, 44f, LabelBlue, Vector2.zero, 900f, TextAlignmentOptions.MidlineLeft, "#").rectTransform);
            var hs = Text(header, "Score", "ui.score", 44f, LabelBlue, new Vector2(-36f, 0f), 540f, TextAlignmentOptions.MidlineRight);
            Stretch(Text(header, "Date", "ui.date", 44f, LabelBlue, Vector2.zero, 900f, TextAlignmentOptions.MidlineRight).rectTransform);
            hs.rectTransform.sizeDelta = new Vector2(540f, 66f);

            p.rows = new RankingRow[10];
            for (int i = 0; i < 10; i++)
            {
                var rt = Rect("Row" + (i + 1), win);
                rt.sizeDelta = new Vector2(900f, 84f);
                rt.anchoredPosition = new Vector2(0f, 370f - i * 90f);
                var row = rt.gameObject.AddComponent<RankingRow>();
                row.rank = Text(rt, "Rank", null, 48f, Color.white, Vector2.zero, 900f, TextAlignmentOptions.MidlineLeft, (i + 1).ToString());
                Stretch(row.rank.rectTransform);
                row.score = Text(rt, "Score", null, 60f, Color.white, new Vector2(-36f, 0f), 540f, TextAlignmentOptions.MidlineRight, "12345");
                row.date = Text(rt, "Date", null, 44f, Color.white, Vector2.zero, 900f, TextAlignmentOptions.MidlineRight, "11-29");
                Stretch(row.date.rectTransform);
                p.rows[i] = row;
            }
            p.empty = Text(win, "Empty", "ui.ranking.empty", 50f, LabelBlue, new Vector2(0f, 120f), 860f);
            p.empty.rectTransform.sizeDelta = new Vector2(860f, 200f);
            return p.gameObject;
        }

        // ---------------- 로비 화면 ----------------

        /// <summary>로비 UI: 프로필 카드·골드·세로 아이콘·시작 버튼. (가운데 UFO·지구·별은 게임 그림이라 코드)</summary>
        private static GameObject MakeLobby()
        {
            var root = ScreenRoot("Lobby_UI");
            var v = root.gameObject.AddComponent<LobbyView>();

            // 왼쪽 위 프로필 카드(누르면 프로필 창)
            var card = Kit("Button", root, Vector2.zero, new Vector2(636f, 240f));
            card.name = "ProfileCard";
            var crt = (RectTransform)card.transform;
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0f, 1f);
            crt.anchoredPosition = new Vector2(12f, -12f);
            card.GetComponent<Image>().color = new Color(0.16f, 0.2f, 0.42f, 0.75f);
            var cardLabel = card.transform.Find("Content/Label");
            if (cardLabel != null) cardLabel.gameObject.SetActive(false);
            var content = card.transform.Find("Content");
            v.profileCard = card.GetComponent<Button>();
            v.pilot = Pilot(content, Vector2.zero, 1);
            var prt = (RectTransform)v.pilot.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0f, 0.5f);
            prt.pivot = new Vector2(0f, 0.5f);
            prt.anchoredPosition = new Vector2(18f, 0f);
            v.nickname = Text(content, "Nickname", null, 56f, Color.white, Vector2.zero, 430f, TextAlignmentOptions.MidlineLeft, "Nickname");
            TopLeft(v.nickname.rectTransform, new Vector2(180f, -30f));
            v.level = Text(content, "Level", null, 48f, LevelYellow, Vector2.zero, 150f, TextAlignmentOptions.MidlineLeft, "Lv 1");
            TopLeft(v.level.rectTransform, new Vector2(180f, -138f));
            v.xpBar = Bar(content, "XpBar", Vector2.zero, new Vector2(270f, 42f), XpGreen);
            TopLeft((RectTransform)v.xpBar.transform, new Vector2(336f, -156f));

            // 오른쪽 위 골드
            var coin = Rect("Coin", root);
            coin.anchorMin = coin.anchorMax = new Vector2(1f, 1f);
            coin.sizeDelta = new Vector2(96f, 96f);
            coin.anchoredPosition = new Vector2(-396f, -84f);
            AddImage(coin, SheetSprite(CurrencySheet, "Currency_r0_c0"), Color.white, false).raycastTarget = false;
            v.gold = Text(root, "Gold", null, TitleSize, new Color(1f, 0.86f, 0.4f), Vector2.zero, 330f, TextAlignmentOptions.MidlineRight, "1234");
            var grt = v.gold.rectTransform;
            grt.anchorMin = grt.anchorMax = new Vector2(1f, 1f);
            grt.pivot = new Vector2(1f, 0.5f);
            grt.anchoredPosition = new Vector2(-36f, -84f);

            // 오른쪽 세로 아이콘: 순위표·설정·도감
            v.ranking = Icon(root, "Ranking", 0, 0, new Color(0.35f, 0.55f, 0.9f));
            v.settings = Icon(root, "Settings", 1, 1, new Color(0.45f, 0.5f, 0.6f));
            v.dex = Icon(root, "Dex", 2, 3, new Color(0.35f, 0.7f, 0.55f));

            // 아래 시작 버튼(누르면 출격 준비)
            v.start = KitButton(root, "Start", "ui.start", new Vector2(0f, -852f), new Vector2(744f, 156f), new Color(0.3f, 0.75f, 0.45f));
            var startLabel = v.start.transform.Find("Content/Label");
            if (startLabel != null) startLabel.GetComponent<TMP_Text>().fontSize = TitleSize;
            return root.gameObject;
        }

        private static void TopLeft(RectTransform rt, Vector2 pos)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
        }

        private static Button Icon(Transform parent, string name, int slot, int iconCell, Color color)
        {
            var go = Kit("IconButton", parent, Vector2.zero, new Vector2(132f, 132f));
            go.name = name;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-90f, -246f - slot * 156f);
            go.GetComponent<Image>().color = color;
            var icon = go.transform.Find("Content/Icon");
            if (icon != null) icon.GetComponent<Image>().sprite = SheetSprite(IconSheet, "Icons_r0_c" + iconCell);
            return go.GetComponent<Button>();
        }
    }
}
