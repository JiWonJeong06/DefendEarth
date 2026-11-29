using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BouncyUFO.EditorTools.UIKitBuilder;
using static BouncyUFO.EditorTools.UIScreensBuilder;
using static BouncyUFO.EditorTools.UIPanelsBuilder;

namespace BouncyUFO.EditorTools
{
    /// <summary>
    /// 프리팹 UI 공사 3-2단계(11/29): 출격 준비(Launch_UI)·설정(Settings_UI)·크레딧(Credits_UI)·도감(Encyclopedia_UI) + 공용 부품 Slider.
    /// 메뉴 [Bouncy UFO > UI 공사 > 3-2. 출격 준비·설정·도감 만들기] = 3-1 메뉴와 같은 일(없는 것만 만들고 장면에 넣기)을 한다.
    /// 위치 단위: UI 1080×1920 기준(도트 1칸 = 6), 옛 창의 픽셀 자리 × 6.
    /// </summary>
    public static class UIPanelsBuilder2
    {
        private static readonly Color LabelBlue = new Color(0.75f, 0.8f, 1f);
        private static readonly Color Blue = new Color(0.3f, 0.4f, 0.7f);
        private static readonly Color Red = new Color(0.8f, 0.35f, 0.35f);
        private static readonly Color Green = new Color(0.3f, 0.75f, 0.45f);
        private static readonly Color Purple = new Color(0.45f, 0.35f, 0.7f);

        [MenuItem("Bouncy UFO/UI 공사/3-2. 출격 준비·설정·도감 만들기")]
        public static void BuildMenu() => UIPanelsBuilder.BuildMenu();

        public static int BuildPrefabs()
        {
            int made = 0;
            made += SavePrefab("Slider", MakeSlider); // 공용 부품(Kit)에 추가만
            made += SavePrefab("Settings_UI", MakeSettings, PanelFolder);
            made += SavePrefab("Credits_UI", MakeCredits, PanelFolder);
            made += SavePrefab("Launch_UI", MakeLaunch, PanelFolder);
            made += SavePrefab("Encyclopedia_UI", MakeEncyclopedia, PanelFolder);
            return made;
        }

        // ---------------- 공용 부품: 슬라이더 ----------------

        /// <summary>슬라이더: 틀(UI c4) + 채움(UI c5) + 손잡이(UIRound c1). Value 0~1.</summary>
        private static GameObject MakeSlider()
        {
            var rt = Rect("Slider");
            rt.sizeDelta = new Vector2(600f, 72f);
            var back = Rect("Background", rt);
            Stretch(back);
            AddImage(back, Ui(4), Color.white);
            var fillArea = Rect("Fill Area", rt);
            Stretch(fillArea, Dot * 2f);
            var fill = Rect("Fill", fillArea);
            Stretch(fill);
            var fillImg = AddImage(fill, Ui(5), new Color(0.45f, 0.7f, 1f));
            fillImg.raycastTarget = false;
            var handleArea = Rect("Handle Slide Area", rt);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(36f, 0f);
            handleArea.offsetMax = new Vector2(-36f, 0f);
            var handle = Rect("Handle", handleArea);
            handle.sizeDelta = new Vector2(96f, 0f);
            handle.anchorMin = new Vector2(0f, 0f);
            handle.anchorMax = new Vector2(0f, 1f);
            handle.offsetMin = new Vector2(-48f, -12f);
            handle.offsetMax = new Vector2(48f, 12f);
            var knob = AddImage(handle, Round(1), Color.white, false);
            knob.preserveAspect = true;
            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fill;
            s.handleRect = handle;
            s.targetGraphic = knob;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.value = 0.7f;
            rt.gameObject.AddComponent<UISliderRelease>();
            return rt.gameObject;
        }

        // ---------------- 도우미 ----------------

        private static RectTransform Page(Transform window, string name)
        {
            var rt = Rect(name, window);
            Stretch(rt);
            return rt;
        }

        private static void Label(Transform parent, string key, float y, float width = 840f)
        {
            Text(parent, "Label", key, 48f, LabelBlue, new Vector2(0f, y), width, TextAlignmentOptions.MidlineLeft);
        }

        /// <summary>왼쪽 이름 + 오른쪽 켜기/끄기 버튼 한 줄.</summary>
        private static UISwitch SwitchRow(Transform page, string name, string key, float y)
        {
            Label(page, key, y);
            var b = KitButton(page, name, "ui.on", new Vector2(264f, y), new Vector2(324f, 96f), new Color(0.35f, 0.75f, 0.45f));
            var sw = b.gameObject.AddComponent<UISwitch>();
            var label = b.transform.Find("Content/Label");
            if (label != null) sw.label = label.GetComponent<TMP_Text>();
            return sw;
        }

        /// <summary>글자를 코드가 넣는 버튼(키 비움).</summary>
        private static Button PlainButton(Transform parent, string name, string text, Vector2 pos, Vector2 size, Color color, float fontSize = 48f)
        {
            var b = Arrow(parent, name, text, pos, size, color);
            var l = b.transform.Find("Content/Label");
            if (l != null) l.GetComponent<TMP_Text>().fontSize = fontSize;
            return b;
        }

        private static TMP_Text LabelOf(Button b)
        {
            var l = b.transform.Find("Content/Label");
            return l != null ? l.GetComponent<TMP_Text>() : null;
        }

        private static void SectionTitle(Transform parent, string key, float y)
        {
            Text(parent, "Title_" + key, key, 48f, new Color(0.6f, 0.75f, 1f), new Vector2(0f, y), 900f, TextAlignmentOptions.MidlineLeft);
            var line = Rect("Line", parent);
            line.sizeDelta = new Vector2(840f, Dot);
            line.anchoredPosition = new Vector2(60f, y - 42f);
            Fill(line, new Color(0.3f, 0.4f, 0.7f, 0.6f));
        }

        // ---------------- 설정 ----------------

        private static GameObject MakeSettings()
        {
            var p = PanelBase<UISettingsPanel>("Settings_UI", new Vector2(984f, 1296f), "ui.settings", true, out var win);
            string[] tabKeys = { "ui.settings.tab.game", "ui.settings.tab.sound", "ui.settings.tab.account", "ui.settings.tab.info" };
            string[] pageNames = { "PageGame", "PageSound", "PageAccount", "PageInfo" };
            p.tabButtons = new Button[4];
            p.tabPages = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                p.tabButtons[i] = KitButton(win, "Tab" + i, tabKeys[i], new Vector2(-342f + 228f * i, 456f), new Vector2(216f, 96f), Blue);
                p.tabButtons[i].GetComponent<Image>().sprite = Ui(3);
                p.tabPages[i] = Page(win, pageNames[i]).gameObject;
            }

            // [게임]
            var g = p.tabPages[0].transform;
            p.shake = SwitchRow(g, "Shake", "ui.settings.shake", 312f);
            p.reduceGlow = SwitchRow(g, "ReduceGlow", "ui.settings.reduceglow", 180f);
            p.vibration = SwitchRow(g, "Vibration", "ui.settings.vibration", 48f);
            p.swapControls = SwitchRow(g, "Swap", "ui.settings.swap", -84f);
            p.guide = SwitchRow(g, "Guide", "ui.settings.guide", -216f);
            p.tutorial = KitButton(g, "Tutorial", "ui.settings.tutorial", new Vector2(0f, -396f), new Vector2(840f, 108f), Blue);

            // [소리]
            var s = p.tabPages[1].transform;
            p.sound = SwitchRow(s, "Sound", "ui.settings.sound", 312f);
            Label(s, "ui.settings.volume", 168f);
            var slider = Kit("Slider", s, new Vector2(120f, 168f), new Vector2(600f, 72f));
            slider.name = "Volume";
            p.volume = slider.GetComponent<Slider>();

            // [계정]
            var a = p.tabPages[2].transform;
            p.nickname = Text(a, "Nickname", null, 52f, LabelBlue, new Vector2(0f, 312f), 840f, TextAlignmentOptions.MidlineLeft, "Nickname");
            p.rename = KitButton(a, "Rename", "ui.settings.rename", new Vector2(264f, 312f), new Vector2(324f, 96f), Blue);
            Label(a, "ui.settings.language", 180f);
            string[] langNames = { "한국어", "English", "日本語" };
            p.languages = new Button[3];
            for (int i = 0; i < 3; i++)
                p.languages[i] = PlainButton(a, "Lang" + i, langNames[i], new Vector2(-300f + 300f * i, 84f), new Vector2(276f, 96f), Blue);
            p.reset = KitButton(a, "Reset", "ui.settings.reset", new Vector2(0f, -84f), new Vector2(840f, 108f), Red);

            // [정보]
            var info = p.tabPages[3].transform;
            p.credits = KitButton(info, "Credits", "ui.settings.credits", new Vector2(0f, 312f), new Vector2(840f, 108f), Blue);
            p.version = Text(info, "Version", null, 44f, new Color(0.6f, 0.65f, 0.8f), new Vector2(0f, 168f), 840f, TextAlignmentOptions.Center, "Bouncy UFO  v0.1 demo");
            p.quitGame = KitButton(info, "QuitGame", "ui.quit_game", new Vector2(0f, 12f), new Vector2(840f, 108f), Red);

            for (int i = 1; i < 4; i++) p.tabPages[i].SetActive(false); // 편집할 때는 [게임]만 보이게(탭 페이지를 켜서 고치면 됨)
            return p.gameObject;
        }

        // ---------------- 크레딧 ----------------

        /// <summary>크레딧: 스크롤(손가락으로 위아래) 안에 긴 글 + 라이선스 원문 보기 버튼.</summary>
        private static GameObject MakeCredits()
        {
            var p = PanelBase<UICreditsPanel>("Credits_UI", new Vector2(1020f, 1680f), "ui.settings.credits", true, out var win);

            var view = Rect("Scroll View", win);
            view.sizeDelta = new Vector2(900f, 1236f);
            view.anchoredPosition = new Vector2(0f, 48f);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            var viewport = Rect("Viewport", view);
            Stretch(viewport);
            AddImage(viewport, null, new Color(0f, 0f, 0f, 0.15f), false); // 끌기를 받는 바탕(살짝 어둡게)
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 24, 24);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var body = Text(content, "Body", "ui.credits.body", 44f, Color.white, Vector2.zero, 852f, TextAlignmentOptions.TopLeft);
            scroll.viewport = viewport;
            scroll.content = content;
            p.scroll = scroll;
            p.body = body;

            p.license = KitButton(win, "License", "ui.credits.license", new Vector2(0f, -696f), new Vector2(720f, 108f), Blue);
            p.licenseLabel = LabelOf(p.license);
            return p.gameObject;
        }

        // ---------------- 출격 준비 ----------------

        private static GameObject MakeLaunch()
        {
            var p = PanelBase<UILaunchPanel>("Launch_UI", new Vector2(1032f, 1872f), "launch.title", true, out var win);

            // 위: 골드·Lv
            var coin = Rect("Coin", win);
            coin.sizeDelta = new Vector2(96f, 96f);
            coin.anchoredPosition = new Vector2(-444f, 768f);
            AddImage(coin, SheetSprite("Assets/Art/Sheets/Currency_16x16.png", "Currency_r0_c0"), Color.white, false).raycastTarget = false;
            p.gold = Text(win, "Gold", null, 48f, new Color(1f, 0.86f, 0.4f), new Vector2(-204f, 768f), 360f, TextAlignmentOptions.MidlineLeft, "1234");
            p.level = Text(win, "Level", null, 48f, new Color(1f, 0.85f, 0.35f), new Vector2(240f, 768f), 360f, TextAlignmentOptions.MidlineRight, "Lv 1");

            // 스테이지·라운드
            SectionTitle(win, "launch.stage", 672f);
            p.prevStage = Arrow(win, "PrevStage", "<", new Vector2(-288f, 576f), new Vector2(96f, 84f), Blue);
            p.nextStage = Arrow(win, "NextStage", ">", new Vector2(288f, 576f), new Vector2(96f, 84f), Blue);
            p.stageName = Text(win, "StageName", null, TitleSize, Color.white, new Vector2(0f, 576f), 456f, TextAlignmentOptions.Center, "STAGE 1");
            p.rounds = new Button[Stages.RoundsPerStage];
            for (int i = 0; i < p.rounds.Length; i++)
                p.rounds[i] = PlainButton(win, "Round" + (i + 1), (i + 1).ToString(), new Vector2(-360f + 180f * i, 468f), new Vector2(156f, 90f), Blue);
            p.roundInfo = Text(win, "RoundInfo", null, 40f, new Color(1f, 0.86f, 0.5f), new Vector2(0f, 372f), 960f, TextAlignmentOptions.Center, "1-1  Best 0  +100");

            // 직업
            SectionTitle(win, "launch.job", 264f);
            p.pilot = Pilot(win, new Vector2(-372f, 84f), 1);
            p.job = Section(win, "Job", 156f);

            // UFO
            SectionTitle(win, "launch.ufo", -276f);
            var pic = Rect("UfoPicture", win);
            pic.sizeDelta = new Vector2(288f, 288f); // 48칸 × 6
            pic.anchoredPosition = new Vector2(-372f, -456f);
            p.ufoPicture = AddImage(pic, SheetSprite("Assets/Art/Sheets/PlayerUfo_48x48.png", "PlayerUfo_r0_c0"), Color.white, false);
            p.ufoPicture.raycastTarget = false;
            p.ufoPicture.preserveAspect = true;
            p.ufo = Section(win, "Ufo", -384f);
            p.skinPrev = Arrow(win, "SkinPrev", "<", new Vector2(-474f, -630f), new Vector2(72f, 72f), Purple);
            p.skinNext = Arrow(win, "SkinNext", ">", new Vector2(-270f, -630f), new Vector2(72f, 72f), Purple);
            foreach (var b in new[] { p.skinPrev, p.skinNext }) { var l = LabelOf(b); if (l != null) l.fontSize = 48f; }
            p.skinLabel = Text(win, "Skin", null, 40f, new Color(0.85f, 0.8f, 1f), new Vector2(-372f, -630f), 144f, TextAlignmentOptions.Center, "1/7");

            p.launch = KitButton(win, "Launch", "launch.go", new Vector2(0f, -804f), new Vector2(840f, 132f), Green);
            return p.gameObject;
        }

        /// <summary>&lt; 이름 &gt; / 설명 / 상태 버튼 한 묶음. 왼쪽은 그림 자리.</summary>
        private static LaunchSection Section(Transform win, string name, float y)
        {
            var rt = Rect(name, win);
            rt.sizeDelta = Vector2.zero;
            var s = rt.gameObject.AddComponent<LaunchSection>();
            s.prev = Arrow(rt, "Prev", "<", new Vector2(-216f, y), new Vector2(96f, 96f), Blue);
            s.next = Arrow(rt, "Next", ">", new Vector2(432f, y), new Vector2(96f, 96f), Blue);
            s.title = Text(rt, "Name", null, 60f, Color.white, new Vector2(108f, y), 540f, TextAlignmentOptions.Center, name);
            s.desc = Text(rt, "Desc", null, 40f, LabelBlue, new Vector2(108f, y - 132f), 648f, TextAlignmentOptions.Center, "...");
            s.desc.rectTransform.sizeDelta = new Vector2(648f, 160f);
            s.action = PlainButton(rt, "Action", "OK", new Vector2(108f, y - 276f), new Vector2(600f, 96f), new Color(0.85f, 0.6f, 0.25f), 44f);
            s.actionLabel = LabelOf(s.action);
            return s;
        }

        // ---------------- 도감 ----------------

        private static GameObject MakeEncyclopedia()
        {
            var p = PanelBase<UIEncyclopediaPanel>("Encyclopedia_UI", new Vector2(1020f, 1680f), "dex.title", true, out var win);
            string[] keys = { "dex.tab.job", "dex.tab.ufo", "dex.tab.monster" };
            p.tabs = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                p.tabs[i] = KitButton(win, "Tab" + i, keys[i], new Vector2(-324f + 324f * i, 648f), new Vector2(300f, 96f), Blue);
                p.tabs[i].GetComponent<Image>().sprite = Ui(3);
            }
            var pic = Rect("Picture", win);
            pic.sizeDelta = new Vector2(384f, 384f);
            pic.anchoredPosition = new Vector2(0f, 396f);
            p.picture = AddImage(pic, null, Color.white, false);
            p.picture.raycastTarget = false;
            p.picture.preserveAspect = true;
            p.picture.enabled = false;
            p.pilot = Pilot(win, new Vector2(0f, 396f), 2);
            p.title = Text(win, "Name", null, 64f, new Color(1f, 0.9f, 0.5f), new Vector2(0f, 180f), 900f, TextAlignmentOptions.Center, "Name");
            p.body = Text(win, "Body", null, 44f, Color.white, Vector2.zero, 900f, TextAlignmentOptions.Top, "...");
            var brt = p.body.rectTransform;
            brt.pivot = new Vector2(0.5f, 1f);
            brt.sizeDelta = new Vector2(900f, 720f);
            brt.anchoredPosition = new Vector2(0f, 108f);
            p.prev = Arrow(win, "Prev", "<", new Vector2(-336f, -672f), new Vector2(180f, 96f), Blue);
            p.next = Arrow(win, "Next", ">", new Vector2(336f, -672f), new Vector2(180f, 96f), Blue);
            p.page = Text(win, "Page", null, 48f, Color.white, new Vector2(0f, -672f), 300f, TextAlignmentOptions.Center, "1 / 6");
            return p.gameObject;
        }
    }
}
