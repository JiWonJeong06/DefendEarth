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
    /// 프리팹 UI 공사 4-1단계(11/29): 게임 화면 HUD(Game_HUD)를 "처음 한 번" 만들고 Game 장면에 놓는다.
    /// 메뉴 [Bouncy UFO > UI 공사 > 4-1. 게임 HUD 만들기]. Build All Scenes도 Game 장면을 새로 만들 때마다 이 프리팹을 다시 넣는다(사용자 결정).
    /// 그래서 HUD 모양은 프리팹 파일(Assets/Game/UI/Prefabs/Screens/Game_HUD)에서 고친다(장면에서만 고친 건 다시 만들 때 사라짐).
    /// 위치: UI 1080×1920 기준(도트 1칸 = 6), 옛 HUD의 픽셀 자리 × 6. 위 줄은 화면 위에, 아래 줄은 화면 아래에 붙는다.
    /// </summary>
    public static class UIHudBuilder
    {
        private const string SceneFolder = "Assets/Game/Scenes/";
        private const string RoundSheet = "Assets/Art/Sheets/UIRound_32x32.png";

        [MenuItem("Bouncy UFO/UI 공사/4-1. 게임 HUD 만들기")]
        public static void BuildMenu()
        {
            if (Prefab("UICanvas") == null || Prefab("Bar") == null)
            {
                EditorUtility.DisplayDialog("Bouncy UFO", "공용 UI 부품이 없어요. 먼저 [UI 공사 > 1. 공용 UI 부품 만들기]를 눌러 주세요.", "확인");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            int made = BuildPrefabs();
            string path = SceneFolder + SceneFlow.Game + ".unity";
            bool placed = false;
            if (File.Exists(path))
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                placed = UIScreensBuilder.InstallInOpenScene(SceneFlow.Game);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log($"[Bouncy UFO] 게임 HUD 프리팹 새로 {made}개, Game 장면에 넣음: {placed}");
            EditorUtility.DisplayDialog("Bouncy UFO",
                $"게임 HUD(Game_HUD)를 만들었어요. 새로 만든 프리팹: {made}개 (이미 있던 건 그대로 둠)\n\n" +
                $"Game 장면을 열어 두었어요. HUD 모양은 {ScreenFolder}/Game_HUD 프리팹을 열어 고쳐 주세요.\n" +
                "(Build All Scenes가 Game 장면을 새로 만들어도 프리팹에서 고친 건 그대로예요)", "확인");
        }

        public static int BuildPrefabs()
        {
            return SavePrefab("Game_HUD", MakeHud, ScreenFolder);
        }

        // ---------------- 도우미 ----------------

        private static Sprite RoundCell(int c) => SheetSprite(RoundSheet, "UIRound_r0_c" + c);

        private static RectTransform Anchored(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = Rect(name, parent);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>글자 + 도트 1칸 그림자(뒤). root를 돌려주고 앞 글자는 text로.</summary>
        private static RectTransform ShadowText(Transform parent, string name, Vector2 anchor, Vector2 pos, float width, float size, Color color, string sample, out TMP_Text text)
        {
            var root = Anchored(parent, name, anchor, pos, new Vector2(width, size * 1.5f));
            var shadow = Text(root, "Shadow", null, size, new Color(0f, 0f, 0.05f, 0.85f), new Vector2(Dot, -Dot), width, TextAlignmentOptions.Center, sample);
            Stretch(shadow.rectTransform);
            shadow.rectTransform.anchoredPosition = new Vector2(Dot, -Dot);
            text = Text(root, "Text", null, size, color, Vector2.zero, width, TextAlignmentOptions.Center, sample);
            Stretch(text.rectTransform);
            return root;
        }

        private static TMP_Text AnchoredText(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, float width, float size, Color color, TextAlignmentOptions align, string sample)
        {
            var t = Text(parent, name, null, size, color, Vector2.zero, width, align, sample);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            return t;
        }

        private static Image Icon(Transform parent, string name, Vector2 anchor, Vector2 pos, Sprite s, float size)
        {
            var rt = Anchored(parent, name, anchor, pos, new Vector2(size, size));
            var img = AddImage(rt, s, Color.white, false);
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        // ---------------- HUD ----------------

        private static GameObject MakeHud()
        {
            var root = ScreenRoot("Game_HUD");
            var hud = root.gameObject.AddComponent<GameHud>();
            var top = new Vector2(0f, 1f);
            var topCenter = new Vector2(0.5f, 1f);
            var topRight = new Vector2(1f, 1f);
            var center = new Vector2(0.5f, 0.5f);
            var bottom = new Vector2(0.5f, 0f);

            // ---- 위 줄: 골드·다이아·조각 / 점수 / 라운드 ----
            hud.coinIcon = Icon(root, "CoinIcon", top, new Vector2(54f, -48f), SheetSprite("Assets/Art/Sheets/Currency_16x16.png", "Currency_r0_c0"), 72f).rectTransform;
            hud.gold = AnchoredText(root, "Gold", top, new Vector2(0f, 0.5f), new Vector2(102f, -48f), 360f, 56f, new Color(1f, 0.88f, 0.4f), TextAlignmentOptions.MidlineLeft, "0");
            hud.diamondIcon = Icon(root, "DiamondIcon", top, new Vector2(54f, -114f), SheetSprite("Assets/Art/Sheets/Currency_16x16.png", "Currency_r0_c1"), 72f).rectTransform;
            hud.diamonds = AnchoredText(root, "Diamonds", top, new Vector2(0f, 0.5f), new Vector2(102f, -114f), 360f, 56f, new Color(0.8f, 0.95f, 1f), TextAlignmentOptions.MidlineLeft, "0");
            hud.shardPips = new Image[RunStats.ShardsPerDiamond];
            for (int i = 0; i < hud.shardPips.Length; i++)
            {
                var pip = Anchored(root, "ShardPip" + (i + 1), top, new Vector2(36f + i * 18f, -162f), new Vector2(12f, 12f));
                hud.shardPips[i] = Fill(pip, new Color(0.3f, 0.35f, 0.5f, 0.8f));
            }
            hud.score = AnchoredText(root, "Score", topCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -54f), 600f, 72f, Color.white, TextAlignmentOptions.Center, "0");
            hud.roundText = AnchoredText(root, "Round", topRight, new Vector2(1f, 0.5f), new Vector2(-132f, -48f), 420f, 48f, new Color(0.75f, 0.85f, 1f), TextAlignmentOptions.MidlineRight, "1-1 4:00");

            // ---- 콤보 숫자(점수 아래) ----
            hud.comboRoot = ShadowText(root, "Combo", topCenter, new Vector2(0f, -132f), 600f, 60f, new Color(0.55f, 0.9f, 1f), "12 COMBO", out var comboText);
            hud.comboText = comboText;

            // ---- 보스 체력 바(보스가 있을 때만) ----
            var boss = Kit("Bar", root, Vector2.zero, new Vector2(612f, 60f));
            boss.name = "BossBar";
            var brt = (RectTransform)boss.transform;
            brt.anchorMin = brt.anchorMax = topCenter;
            brt.anchoredPosition = new Vector2(0f, -210f);
            var bossFill = boss.transform.Find("Fill");
            if (bossFill != null) bossFill.GetComponent<Image>().color = new Color(0.75f, 0.4f, 1f);
            hud.bossRoot = boss;
            hud.bossBar = boss.GetComponent<UIBar>();
            var bossLabel = boss.transform.Find("Label");
            if (bossLabel != null)
            {
                hud.bossHp = bossLabel.GetComponent<TMP_Text>();
                hud.bossHp.text = "32/40";
            }

            // ---- 가운데 글자 ----
            hud.bannerRoot = ShadowText(root, "Banner", center, new Vector2(0f, 240f), 1000f, 110f, new Color(1f, 0.9f, 0.45f), "ROUND 1-1", out var banner);
            hud.banner = banner;
            hud.comboBannerRoot = ShadowText(root, "ComboBanner", center, new Vector2(0f, 360f), 1000f, 90f, Color.white, "COMBO UP!", out var comboBanner);
            hud.comboBanner = comboBanner;

            // ---- 아래 줄: [조이스틱][얼굴][Lv·닉네임 / 지구 체력][발사] ----
            var face = Anchored(root, "Profile", bottom, new Vector2(-228f, 120f), new Vector2(168f, 240f));
            AddImage(face, Ui(2), new Color(0.8f, 0.86f, 0.99f)).raycastTarget = false;
            hud.pilot = Pilot(face, Vector2.zero, 1);

            hud.nameLine = AnchoredText(root, "NameLine", bottom, new Vector2(0f, 0.5f), new Vector2(-132f, 156f), 480f, 44f, Color.white, TextAlignmentOptions.MidlineLeft, "<color=#FFD95A>Lv.1</color> Nickname");
            hud.nameLine.richText = true;

            var earth = Kit("Bar", root, Vector2.zero, new Vector2(444f, 84f));
            earth.name = "EarthBar";
            var ert = (RectTransform)earth.transform;
            ert.anchorMin = ert.anchorMax = bottom;
            ert.anchoredPosition = new Vector2(90f, 60f);
            hud.earthBarRoot = ert;
            hud.earthBar = earth.GetComponent<UIBar>();
            var earthLabel = earth.transform.Find("Label");
            if (earthLabel != null) hud.earthHp = earthLabel.GetComponent<TMP_Text>();

            // ---- 조이스틱·발사(MoveButtons) ----
            var move = root.gameObject.AddComponent<MoveButtons>();

            var stick = Anchored(root, "Joystick", bottom, new Vector2(-432f, 132f), new Vector2(288f, 288f));
            AddImage(stick, null, new Color(1f, 1f, 1f, 0f), false); // 누르는 칸(투명, 그림보다 넓게)
            var stickBase = Anchored(stick, "Base", center, Vector2.zero, new Vector2(216f, 216f));
            AddImage(stickBase, RoundCell(0), Color.white, false).raycastTarget = false;
            var knob = Anchored(stick, "Knob", center, Vector2.zero, new Vector2(96f, 96f));
            AddImage(knob, RoundCell(1), new Color(0.6f, 0.75f, 1f), false).raycastTarget = false;
            var joystick = stick.gameObject.AddComponent<UIJoystick>();
            joystick.knob = knob;
            move.joystick = joystick;

            var fire = Anchored(root, "FireButton", bottom, new Vector2(432f, 132f), new Vector2(288f, 288f));
            AddImage(fire, null, new Color(1f, 1f, 1f, 0f), false);
            var faceImg = Anchored(fire, "Face", center, Vector2.zero, new Vector2(216f, 216f));
            move.fireFace = AddImage(faceImg, RoundCell(2), new Color(0.95f, 0.35f, 0.4f), false);
            move.fireFace.raycastTarget = false;
            var content = Anchored(fire, "Content", center, Vector2.zero, new Vector2(216f, 216f));
            move.fireLabel = Text(content, "Label", "ui.fire", 48f, Color.white, new Vector2(0f, 24f), 216f);
            move.ammo = Text(content, "Ammo", null, 48f, new Color(1f, 0.92f, 0.6f), new Vector2(0f, -42f), 216f, TextAlignmentOptions.Center, "6");
            var hold = fire.gameObject.AddComponent<UIHoldButton>();
            hold.content = content;
            move.fire = hold;

            return root.gameObject;
        }
    }
}
