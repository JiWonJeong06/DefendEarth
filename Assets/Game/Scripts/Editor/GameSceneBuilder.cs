using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace BouncyUFO.EditorTools
{
    /// <summary>
    /// 메뉴 [Bouncy UFO > Build All Scenes] 한 번으로 5개 씬(타이틀·로비·로딩·게임·결과)을 새로 만들고
    /// 빌드 목록에 순서대로 넣는다. 씬 파일을 손으로 고치지 않고 코드로 다시 만들 수 있게 해 두었다.
    /// </summary>
    public static class GameSceneBuilder
    {
        private const string SceneFolder = "Assets/Game/Scenes/";
        private const string ConfigPath = "Assets/Game/Data/GameConfig.asset";
        private const string EarthSheetPath = "Assets/Art/Temp/Earth-Star.png";
        private const string UiSheetPath = "Assets/Art/Temp/UI.png";
        /// <summary>카테고리별 스프라이트 시트(11/28). 파일 이름 = 이름_칸가로x칸세로.png, 스프라이트 = 이름_r줄_c칸(위·왼쪽부터 0).</summary>
        private const string SheetPath = SheetImporter.Folder;
        private const string PlayerUfoSheet = "PlayerUfo_32x32";      // 옛 임시 그림(안 씀)
        private const string PlayerUfo48Sheet = "PlayerUfo_48x48";    // 11/29 사용자 그림: 줄 = UFO(기본·넓은접시·레이저·드릴·폭탄), 칸 = 스킨(색)
        private const string MonsterSheet = "Monsters_32x32";
        private const string BossSheet = "Bosses_48x48";
        private const string CurrencySheet = "Currency_16x16";
        private const string DecoSheet = "Decos_16x16";
        private const string BuildingSheet = "Buildings_32x32";
        private const string CharacterSheet = "Character_24x36";
        private const string IconSheet = "Icons_16x16";
        private const string DigitSheet = "Digits_3x5";
        private const string EffectSheet = "Effects_16x16";
        private const string ShopShipSheet = "ShopShip_40x24";

        /// <summary>시트의 r줄 c칸 스프라이트.</summary>
        private static Sprite Sheet(string sheet, int r, int c)
        {
            string name = sheet.Substring(0, sheet.LastIndexOf('_'));
            return FindSprite(SheetPath + sheet + ".png", name + "_r" + r + "_c" + c);
        }

        /// <summary>시트 PNG를 직접 읽어 무언가 그려진 칸 목록(줄 × 1000 + 칸)을 돌려준다(빈 칸 = 투명).</summary>
        private static System.Collections.Generic.HashSet<int> DrawnCells(string assetPath, int cw, int ch)
        {
            var set = new System.Collections.Generic.HashSet<int>();
            string full = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath) ?? "", assetPath);
            if (!System.IO.File.Exists(full)) return set;
            var tex = new Texture2D(2, 2);
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(full))) return set;
            var px = tex.GetPixels32();
            int w = tex.width, h = tex.height, rows = h / ch, cols = w / cw;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    bool any = false;
                    for (int y = 0; y < ch && !any; y++)
                        for (int x = 0; x < cw && !any; x++)
                        {
                            int ty = h - 1 - (r * ch + y); // 텍스처는 아래가 0
                            if (px[ty * w + c * cw + x].a > 0) any = true;
                        }
                    if (any) set.Add(r * 1000 + c);
                }
            Object.DestroyImmediate(tex);
            return set;
        }

        private static Sprite[] SheetRow(string sheet, int r, int count) =>
            Enumerable.Range(0, count).Select(c => Sheet(sheet, r, c)).ToArray();

        private static void ReimportFolder(string folder)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder.TrimEnd('/') }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        }

        private const string ArtPath = "Assets/Art/Temp/";
        private const string CardDataFolder = "Assets/Game/Data/Cards";
        private const string StringsPath = "Assets/Game/Data/Localization/strings.csv";
        private const string FontPath = "Assets/Art/Fonts/Galmuri/";
        // 11/29: 둥근 글꼴(매끈한 글자)이라 도트용 Bitmap 셰이더 대신 SDF(어떤 크기에서도 또렷)
        private const string TextShaderPath = "Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader";
        private const string MonsterDataFolder = "Assets/Game/Data/Monsters";
        private const string FlashShaderPath = "Assets/Game/Shaders/SpriteFlash.shader";
        private const string FlashMaterialPath = "Assets/Game/Data/SpriteFlash.mat";
        private const string GlowShaderPath = "Assets/Game/Shaders/SpriteGlow.shader";
        private const string GlowMaterialPath = "Assets/Game/Data/SpriteGlow.mat";
        private const string NeonShaderPath = "Assets/Game/Shaders/SpriteNeon.shader";
        private const string NeonMaterialPath = "Assets/Game/Data/SpriteNeon.mat";
        private const string BloomProfilePath = "Assets/Game/Data/NeonBloom.asset";
        private const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        /// <summary>빌드 순서. 0번(타이틀)이 앱을 켜면 처음 나오는 씬.</summary>
        private static readonly string[] SceneOrder = { SceneFlow.Title, SceneFlow.Lobby, SceneFlow.Loading, SceneFlow.Game, SceneFlow.Result };

        private static Material spriteMat;

        [MenuItem("Bouncy UFO/Build All Scenes")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Bouncy UFO",
                    "씬을 만들까요?\n- 모든 씬(Title·Lobby·Loading·Game·Result): Canvas UI가 이미 있으면 손본 화면은 그대로 두고 데이터(그림·설정)만 새로고침합니다.", "만들기", "취소"))
                return;

            // 11/29 프리팹 UI 2단계: Canvas 화면이 들어간 장면은 사람이 손보는 장면이라 다시 만들지 않는다
            BuildOrRefresh(SceneFlow.Title, BuildTitle);
            BuildOrRefresh(SceneFlow.Lobby, BuildLobby);
            BuildOrRefresh(SceneFlow.Loading, BuildLoading);
            BuildOrRefresh(SceneFlow.Game, BuildGame); // 11/29 5단계: Game 장면도 손보는 장면(사용자 결정)
            BuildOrRefresh(SceneFlow.Result, BuildResult);
            AppIconSetup.Apply(); // 앱 아이콘(도트 지구)

            EditorBuildSettings.scenes = SceneOrder.Select(n => new EditorBuildSettingsScene(SceneFolder + n + ".unity", true)).ToArray();
            EditorSceneManager.OpenScene(SceneFolder + SceneFlow.Title + ".unity");
            Debug.Log("[Bouncy UFO] 5개 씬을 만들고 빌드 목록에 넣었습니다. Title 씬에서 Play 하세요.");
        }

        /// <summary>
        /// 장면에 Canvas UI(UICanvasCamera)가 이미 있으면 = 사람이 손보는 장면: 데이터(GameRoot 설정·GameAssets 그림)만 새로고침하고 없는 UI만 채운다.
        /// 없으면 새로 만들고 화면 프리팹을 넣는다.
        /// </summary>
        private static void BuildOrRefresh(string name, System.Action<GameConfig, TapInput> content)
        {
            string path = SceneFolder + name + ".unity";
            if (System.IO.File.Exists(path))
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (Object.FindAnyObjectByType<UICanvasCamera>(FindObjectsInactive.Include) != null)
                {
                    GameConfig config = LoadOrCreateConfig();
                    PlayArea.Init(config);
                    spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
                    var root = Object.FindAnyObjectByType<GameRoot>(FindObjectsInactive.Include);
                    if (root != null) SetField(root, "config", config);
                    var assets = Object.FindAnyObjectByType<GameAssets>(FindObjectsInactive.Include);
                    if (assets != null) { FillAssets(assets); EditorUtility.SetDirty(assets); }
                    UIScreensBuilder.InstallInOpenScene(name);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    Debug.Log($"[Bouncy UFO] {name}: 손본 장면이라 데이터만 새로고침했어요.");
                    return;
                }
            }
            BuildScene(name, content, true);
        }

        private static void BuildScene(string name, System.Action<GameConfig, TapInput> content, bool installScreenUi = false)
        {
            GameConfig config = LoadOrCreateConfig();
            PlayArea.Init(config);
            spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var input = CreateCommon(config);
            content(config, input);
            if (installScreenUi) UIScreensBuilder.InstallInOpenScene(name);
            EditorSceneManager.SaveScene(scene, SceneFolder + name + ".unity");
        }

        /// <summary>모든 씬 공통: 설정·그림 모음, 카메라, 배경, 입력.</summary>
        private static TapInput CreateCommon(GameConfig config)
        {
            var rootGo = new GameObject("GameRoot");
            var root = rootGo.AddComponent<GameRoot>();
            SetField(root, "config", config);
            var assets = rootGo.AddComponent<GameAssets>();
            FillAssets(assets);

            // 카메라: 플레이 영역 전체가 보이게(정수 배율 도트)
            CreateCamera(config);
            return CreateBackgroundAndInput();
        }

        /// <summary>그림·글꼴·데이터 연결(모든 씬 공통). 손본 장면을 새로고침할 때도 이것만 다시 부른다.</summary>
        private static void FillAssets(GameAssets assets)
        {
            ReimportFolder(SheetPath); // 시트 자르기(SheetImporter)가 확실히 적용되게
            assets.sparkSprite = Sheet(EffectSheet, 0, 0);
            assets.pixelSprite = LoadSprite(ArtPath + "Pixel.png");
            assets.spriteMaterial = spriteMat;
            assets.flashMaterial = LoadOrCreateFlashMaterial();
            assets.glowMaterial = LoadOrCreateGlowMaterial();
            assets.neonMaterial = LoadOrCreateMaterial(NeonShaderPath, NeonMaterialPath, "SpriteNeon");
            assets.monsters = LoadOrCreateMonsters();
            assets.boss = LoadOrCreateBoss();
            LoadOrCreateStageBosses(assets);
            assets.meteor = LoadOrCreateMeteor();
            assets.diamondMeteor = LoadOrCreateDiamondMeteor();
            assets.coinSprite = Sheet(CurrencySheet, 0, 0);
            assets.digitSprites = SheetRow(DigitSheet, 0, 10);
            assets.cards = LoadOrCreateCards();
            RelinkArt(assets);
            assets.strings = AssetDatabase.LoadAssetAtPath<TextAsset>(StringsPath);
            assets.titleFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath + "Galmuri11.ttf");
            assets.bodyFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath + "Galmuri9.ttf");
            assets.textShader = AssetDatabase.LoadAssetAtPath<Shader>(TextShaderPath);
            assets.uiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/Jua/Jua-Regular.ttf");
            assets.uiFontJapanese = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MPLUSRounded1c/MPLUSRounded1c-Bold.ttf");
            if (assets.uiFont == null || assets.uiFontJapanese == null) Debug.LogWarning("[Bouncy UFO] 둥근 글꼴을 찾지 못했습니다: Assets/Art/Fonts/Jua, MPLUSRounded1c");
            assets.fontLicense = AssetDatabase.LoadAssetAtPath<TextAsset>(FontPath + "Galmuri-OFL.txt");
            assets.extraFontLicenses = new[]
            {
                AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Art/Fonts/Jua/OFL.txt"),
                AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Art/Fonts/MPLUSRounded1c/OFL.txt"),
            };
            // 플레이어 UFO(임시 그림, 사용자가 같은 시트에 새로 그릴 예정): 기본·넓은접시·자석·드릴
            // 11/29: 사용자 UFO 그림 48×48. 줄 5개 × 칸 7개(없는 칸은 null)
            // 빈 칸(투명)은 스킨이 아니므로 null로 둔다 → 스킨 수 = 그려진 칸 수(7·7·5·1·1)
            assets.ufoSkins = new Sprite[5 * GameAssets.UfoSkinStride];
            var drawn = DrawnCells(SheetPath + PlayerUfo48Sheet + ".png", 48, 48);
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < GameAssets.UfoSkinStride; c++)
                    if (drawn.Contains(r * 1000 + c)) assets.ufoSkins[r * GameAssets.UfoSkinStride + c] = Sheet(PlayerUfo48Sheet, r, c);
            assets.ufoSprites = new Sprite[5];
            for (int r = 0; r < 5; r++) assets.ufoSprites[r] = assets.ufoSkins[r * GameAssets.UfoSkinStride];
            assets.ufoSprite = assets.ufoSprites[0];
            assets.diamondSprite = Sheet(CurrencySheet, 0, 1);
            assets.shopShipSprite = Sheet(ShopShipSheet, 0, 0);
            // 11/29 5단계: 게임 물체 프리팹(없으면 비워 두고 코드가 만든다)
            assets.bulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ObjectFolder + "/Bullet.prefab");
            assets.monsterShotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ObjectFolder + "/MonsterShot.prefab");
            assets.bombPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ObjectFolder + "/Bomb.prefab");
            assets.shopShipPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ObjectFolder + "/ShopShip.prefab");
            assets.iconRanking = Sheet(IconSheet, 0, 0);
            assets.iconSettings = Sheet(IconSheet, 0, 1);
            assets.iconDex = Sheet(IconSheet, 0, 3);
            assets.iconDecorate = Sheet(IconSheet, 0, 2);
            assets.buildingPad = Sheet(BuildingSheet, 0, 0);
            assets.buildingTower = Sheet(BuildingSheet, 0, 1);
            assets.decoSprites = SheetRow(DecoSheet, 0, 6); // 바위·깃발·안테나·가로등·달 식물·작은 돔
            assets.earthSprite = FindSprite(EarthSheetPath, "Earth-Star_0");
            assets.loadingBarFrame = FindSprite(UiSheetPath, "UI_3");
            assets.loadingBarFill = FindSprite(UiSheetPath, "UI_4");
            assets.loadingBarEmpty = FindSprite(UiSheetPath, "UI_5");
            assets.shardSprite = Sheet(CurrencySheet, 0, 4);
            assets.joystickBase = FindSprite(UiSheetPath, "UI_0");
            assets.joystickKnob = FindSprite(UiSheetPath, "UI_1");
            assets.starSprite = FindSprite(EarthSheetPath, "Earth-Star_2");
            // 캐릭터 시트: 줄마다 한 부품(r0 몸통, r1 뒷머리, r2 앞머리, r3 눈, r4 옷, r5 머리 장식)
            assets.charBody = Sheet(CharacterSheet, 0, 0);
            assets.charHairBack = SheetRow(CharacterSheet, 1, 3);
            assets.charHairFront = SheetRow(CharacterSheet, 2, 3);
            assets.charEyes = SheetRow(CharacterSheet, 3, 3);
            assets.charOutfits = SheetRow(CharacterSheet, 4, 4);
            assets.charHeadwear = SheetRow(CharacterSheet, 5, 4);             // 여우 귀, 토끼 귀, 고글, 모자
            assets.charHeadwearUsesHairColor = new[] { true, true, false, false }; // 동물 귀는 머리색
            if (assets.titleFont == null || assets.bodyFont == null || assets.textShader == null)
                Debug.LogWarning("[Bouncy UFO] 폰트나 글자 셰이더를 찾지 못했습니다. Assets/Art/Fonts/Galmuri, " + TextShaderPath + " 확인");
            if (assets.strings == null) Debug.LogWarning("[Bouncy UFO] 번역표가 없습니다: " + StringsPath);
        }

        private static void CreateCamera(GameConfig config)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.01f, 0.03f); // 여백(판정 없음) 색
            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = config.pixelsPerUnit;
            ppc.refResolutionX = config.playAreaPixels.x;
            ppc.refResolutionY = config.playAreaPixels.y;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.None;
            camGo.AddComponent<PlayAreaCamera>();
            // 화면 효과(블룸) 켜기: 장면에 Volume이 있을 때만(게임 장면) 실제로 걸린다
            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
        }

        private static TapInput CreateBackgroundAndInput()
        {
            // 플레이 영역 배경 (여백과 구분되는 남색)
            Sprite bgSprite = FindSprite(EarthSheetPath, "Earth-Star_9");
            var bg = CreateSprite("PlayAreaBackground", bgSprite, spriteMat, SortOrder.Background);
            if (bgSprite != null)
            {
                Vector2 s = bgSprite.bounds.size;
                bg.transform.localScale = new Vector3(PlayArea.Size.x / s.x, PlayArea.Size.y / s.y, 1f);
            }

            // 입력(터치·마우스). 버튼과 UFO가 함께 듣는다
            return new GameObject("Input").AddComponent<TapInput>();
        }

        private static void BuildTitle(GameConfig config, TapInput input) => new GameObject("TitleScreen").AddComponent<TitleScreen>();
        private static void BuildLobby(GameConfig config, TapInput input) => new GameObject("LobbyScreen").AddComponent<LobbyScreen>();
        private static void BuildLoading(GameConfig config, TapInput input) => new GameObject("LoadingScreen").AddComponent<LoadingScreen>();
        private static void BuildResult(GameConfig config, TapInput input) => new GameObject("ResultScene").AddComponent<ResultScene>();

        private static void BuildGame(GameConfig config, TapInput input)
        {
            var session = GameObject.Find("GameRoot").AddComponent<GameSession>();
            new GameObject("Effects").AddComponent<Effects>();

            // 지구 (화면 아래를 꽉 채우고 윗부분만 보이는 큰 지구, 스스로 돈다). 체력 바는 Game_HUD(Canvas, 11/29 4-1)
            var earthGo = new GameObject("Earth");
            var earth = earthGo.AddComponent<Earth>();
            SetField(session, "earth", earth);

            // UFO (좌우 이동 + 자동 발사·탄창·장전 + 통통 연출, 11/29). 5단계: 프리팹 UFO.prefab이 있으면 그것을 놓는다
            GameObject ufo;
            var ufoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ObjectFolder + "/UFO.prefab");
            if (ufoPrefab != null) ufo = (GameObject)PrefabUtility.InstantiatePrefab(ufoPrefab);
            else ufo = MakeUfo(config);
            ufo.name = "UFO";
            var controller = ufo.GetComponent<UfoController>();
            var squash = ufo.GetComponentInChildren<SquashStretch>();
            SetField(controller, "input", input);
            ufo.transform.position = new Vector3(0f, PlayArea.Bottom + config.PixelsToUnits(config.ufoHeightFromBottomPx), 0f);
            new GameObject("Bullets").AddComponent<Bullets>();
            new GameObject("MonsterShots").AddComponent<MonsterShots>(); // 수수·투투·레레 투사체
            new GameObject("NightEvent").AddComponent<NightEvent>();     // 4스테이지 밤 이벤트(고고)
            // 네온 빛 번짐(블룸): 1보다 밝은 것(빛 셰이더)만 번진다
            var bloomGo = new GameObject("NeonBloom");
            var volume = bloomGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = LoadOrCreateBloomProfile();
            bloomGo.AddComponent<NeonBloom>();
            // 조이스틱·발사 버튼(MoveButtons)은 Game_HUD(Canvas, 11/29 4-1)

            // 몬스터 등장
            var spawner = new GameObject("MonsterSpawner").AddComponent<MonsterSpawner>();
            var warning = new GameObject("WarningFlash").AddComponent<WarningFlash>();
            var gold = new GameObject("GoldDrops").AddComponent<GoldDrops>();
            SetField(gold, "target", ufo.transform);
            var waves = new GameObject("WaveDirector").AddComponent<WaveDirector>();
            SetField(waves, "spawner", spawner);
            SetField(waves, "warning", warning);
            SetField(waves, "gold", gold);

            // 위쪽 표시(골드·점수·라운드·콤보·보스 바)는 Game_HUD(Canvas, 11/29 4-1)

            // 판 안 성장: 경험치·레벨업 카드
            var levels = new GameObject("LevelSystem").AddComponent<LevelSystem>();
            SetField(levels, "ufo", controller);
            SetField(levels, "ufoVisual", squash);
            SetField(waves, "ufo", controller);
            SetField(waves, "levels", levels); // 상점(증강) 연결

            // 간단 튜토리얼(처음 한 번), 일시정지
            var tutorial = new GameObject("TutorialDirector").AddComponent<TutorialDirector>();
            SetField(tutorial, "ufo", controller);
            SetField(tutorial, "waves", waves);
            // 일시정지(PauseMenu)는 Canvas 프리팹 Pause_UI(11/29 4-2)
        }

        /// <summary>
        /// 몬스터·운석·증강 데이터가 이미 있으면 "새로 만들 때"의 그림 설정이 다시 돌지 않으므로,
        /// 장면을 만들 때마다 시트 그림으로 다시 연결한다(그림 파일을 바꿔도 데이터가 따라오게).
        /// </summary>
        private static void RelinkArt(GameAssets assets)
        {
            void Set(MonsterDefinition d, Sprite main, Sprite[] variants)
            {
                if (d == null) return;
                d.sprite = main;
                d.colorVariants = variants ?? new Sprite[0];
                EditorUtility.SetDirty(d);
            }
            // 일반 몬스터(11/29, 09 문서). 시트: r0 톤톤(4색), r1 로로(3색), r6 c0 푸푸 + c1 방패 조각, r5 라라 큰·중간·작은
            // (r2·r3·r4 = 옛 덩치형·적 UFO·별 그림, 지금은 안 씀)
            var m = assets.monsters;
            if (m != null && m.Length >= 4)
            {
                Set(m[0], Sheet(MonsterSheet, 0, 0), SheetRow(MonsterSheet, 0, 4)); // 톤톤
                Set(m[1], Sheet(MonsterSheet, 1, 0), SheetRow(MonsterSheet, 1, 3)); // 로로
                Set(m[2], Sheet(MonsterSheet, 6, 0), null);                         // 푸푸
                if (m[2] != null) m[2].shieldOrbSprite = Sheet(MonsterSheet, 6, 1);
                Set(m[3], Sheet(MonsterSheet, 5, 0), null);                         // 라라(큰)
            }
            // 11/29 나머지: r7 수수·투투·레레·고고 (방패 조합은 같은 그림 + 방패 조각)
            if (m != null && m.Length >= 11)
            {
                var orb = Sheet(MonsterSheet, 6, 1);
                Set(m[4], Sheet(MonsterSheet, 7, 0), null);                         // 수수
                Set(m[5], Sheet(MonsterSheet, 1, 0), SheetRow(MonsterSheet, 1, 3)); // 로로(방패)
                Set(m[6], Sheet(MonsterSheet, 7, 1), null);                         // 투투
                Set(m[7], Sheet(MonsterSheet, 7, 2), null);                         // 레레
                Set(m[8], Sheet(MonsterSheet, 7, 0), null);                         // 수수(방패)
                Set(m[9], Sheet(MonsterSheet, 7, 3), null);                         // 고고
                Set(m[10], Sheet(MonsterSheet, 7, 3), null);                        // 고고(방패)
                foreach (int i in new[] { 5, 8, 10 }) if (m[i] != null) m[i].shieldOrbSprite = orb;
            }
            // 방패 몬스터(푸푸·로로/수수/고고 방패)는 방패 1개·크게로 맞춘다(이미 만든 데이터도)
            if (m != null)
                foreach (var d in m)
                    if (d != null && d.shieldOrbs > 0) { ShieldOrb(d); EditorUtility.SetDirty(d); }
            assets.monsterShotSprite = Sheet(MonsterSheet, 8, 0);
            // 11/29: 총알·폭탄 그림 시트(임시, 사용자가 다시 그릴 예정)
            assets.bulletSprite = Sheet("Projectiles_16x16", 0, 0);
            assets.bulletThickSprite = Sheet("Projectiles_16x16", 0, 1);
            assets.bombSprite = Sheet("Projectiles_16x16", 0, 2);
            Set(LoadMonster("LaLaMid"), Sheet(MonsterSheet, 5, 1), null);
            Set(LoadMonster("LaLaSmall"), Sheet(MonsterSheet, 5, 2), null);
            Set(assets.boss, Sheet(BossSheet, 0, 0), null);
            // 보스 시트: r0 = 스테이지 1~4 보스, r1 = 진보스, r2 c3 = 4스테이지 분열 새끼
            for (int i = 0; i < 4; i++)
            {
                if (assets.stageBosses != null && i < assets.stageBosses.Length) Set(assets.stageBosses[i], Sheet(BossSheet, 0, i), null);
                if (assets.finalBosses != null && i < assets.finalBosses.Length) Set(assets.finalBosses[i], Sheet(BossSheet, 1, i), null);
            }
            if (assets.stageBosses != null && assets.stageBosses.Length >= 4 && assets.stageBosses[3] != null)
                Set(assets.stageBosses[3].splitInto, Sheet(BossSheet, 2, 3), null);
            if (assets.finalBosses != null && assets.finalBosses.Length >= 4)
                for (int i = 2; i < 4; i++)
                    if (assets.finalBosses[i] != null) Set(assets.finalBosses[i].splitInto, Sheet(BossSheet, 1, i), null); // 진보스 새끼 = 같은 그림 1배
            Set(assets.meteor, Sheet(CurrencySheet, 0, 2), null);
            Set(assets.diamondMeteor, Sheet(CurrencySheet, 0, 3), null);

            // 11/29 사용자 결정: "맞히기만 하면 되는 게임" — 일반 몬스터·운석은 전부 한 방(레레만 긴 다리일 때 두 방, 코드에서).
            // 이미 만든 데이터도 빌드할 때마다 맞춘다. 보스는 여러 방 그대로.
            void OneHit(MonsterDefinition d)
            {
                if (d == null || d.kind == MonsterDefinition.Kind.Boss) return;
                if (d.special != MonsterDefinition.Special.Tentacle) d.maxHp = 1;
                EditorUtility.SetDirty(d);
            }
            if (m != null) foreach (var d in m) OneHit(d);
            // 11/29 사용자 결정: 머무는 몬스터는 위에서 50~60%, 보스는 40%에서 오가기 시작(샷건 사거리 안).
            // 이미 만든 데이터도 맞춘다. (코드 규칙 UfoTypes.MinHoverFromTop이 한 번 더 지킨다)
            void Hover(MonsterDefinition d)
            {
                if (d == null) return;
                if (d.kind == MonsterDefinition.Kind.Boss) d.patrolStartFraction = 0.4f;
                else if (d.special == MonsterDefinition.Special.Shooter) { d.patrolStartFraction = 0.5f; d.patrolStartMax = 0.6f; }
                else if (d.special == MonsterDefinition.Special.Tentacle) d.tentacleHeight = new Vector2(0.5f, 0.6f);
                EditorUtility.SetDirty(d);
            }
            if (m != null) foreach (var d in m) Hover(d);
            Hover(assets.boss);
            if (assets.stageBosses != null) foreach (var d in assets.stageBosses) { Hover(d); if (d != null) Hover(d.splitInto); }
            if (assets.finalBosses != null) foreach (var d in assets.finalBosses) { Hover(d); if (d != null) Hover(d.splitInto); }
            // 11/29 사용자 결정: 고고는 라이트 0.95초면 터진다(이미 만든 데이터도)
            if (m != null) foreach (var d in m) if (d != null && d.special == MonsterDefinition.Special.Ghost) { d.lightKillSeconds = 0.95f; EditorUtility.SetDirty(d); }
            // 11/29 사용자 결정: 투투가 터질 때 투사체는 1발(지구 쪽으로 똑바로). 이미 만든 데이터도 맞춘다
            if (m != null) foreach (var d in m) if (d != null && d.special == MonsterDefinition.Special.Exploder) { d.explodeShots = 1; EditorUtility.SetDirty(d); }
            OneHit(LoadMonster("LaLaMid"));
            OneHit(LoadMonster("LaLaSmall"));
            OneHit(assets.meteor);
            OneHit(assets.diamondMeteor);

            // 증강: 아이콘(Icons 시트 r1, 칸 = 효과 번호) + 등급별 가격(11/28 사용자 결정: 최소 1, 가장 비싼 것 25~30).
            // 가격은 빌드할 때마다 이 표로 맞춘다(바꾸려면 여기 숫자를 고친다).
            if (assets.cards != null)
                foreach (var c in assets.cards)
                {
                    if (c == null) continue;
                    c.icon = Sheet(IconSheet, 1, (int)c.effect);
                    c.price = PriceFor(c.effect);
                    EditorUtility.SetDirty(c);
                }
            AssetDatabase.SaveAssets();
        }

        /// <summary>증강 가격표(다이아). 약함 1~6 / 중간 8~15 / 강함 18~30. 같은 증강을 다시 사면 +1씩.</summary>
        private static int PriceFor(CardDefinition.Effect e)
        {
            switch (e)
            {
                case CardDefinition.Effect.FireRate: return 3;
                case CardDefinition.Effect.HealEarth: return 4;
                case CardDefinition.Effect.Magnet: return 5;
                case CardDefinition.Effect.BulletSpeed: return 6;
                case CardDefinition.Effect.BulletSize: return 10;
                case CardDefinition.Effect.PierceUp: return 12;
                case CardDefinition.Effect.SmallReload: return 5;
                case CardDefinition.Effect.Shockwave: return 20;
                case CardDefinition.Effect.EarthShield: return 28;
                // 11/28 추가
                case CardDefinition.Effect.SmallMagazine: return 1;
                case CardDefinition.Effect.SmallRepair: return 1;
                case CardDefinition.Effect.SmallFireRate: return 1;
                case CardDefinition.Effect.GoldBag: return 2;
                case CardDefinition.Effect.LuckyShard: return 1;
                case CardDefinition.Effect.SmallBulletSize: return 2;
                case CardDefinition.Effect.SlowRay: return 2;
                case CardDefinition.Effect.MeteorHunter: return 1;
                case CardDefinition.Effect.BounceShot: return 8;
                case CardDefinition.Effect.Frost: return 9;
                case CardDefinition.Effect.LeechRepair: return 10;
                case CardDefinition.Effect.BossHunter: return 12;
                case CardDefinition.Effect.BiggerMagazine: return 25;
                case CardDefinition.Effect.PoisonCloud: return 18;
                case CardDefinition.Effect.FastReload: return 22;
                case CardDefinition.Effect.EarthTurret: return 30;
                default: return 5;
            }
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning("[Bouncy UFO] 스프라이트를 찾지 못했습니다: " + path);
            return sprite;
        }

        /// <summary>
        /// 블룸 프로필(11/29). 값은 빌드할 때마다 여기 숫자로 맞춘다.
        /// 기준(threshold) 1.05: 밝기 1 이하인 보통 그림은 안 번지고, 빛 셰이더(2배 이상 밝게)만 번진다.
        /// </summary>
        private static VolumeProfile LoadOrCreateBloomProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(BloomProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, BloomProfilePath);
            }
            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
                bloom.name = "Bloom";
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.active = true;
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(1.6f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(Color.white);
            bloom.highQualityFiltering.Override(false); // 저사양 폰
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        /// <summary>셰이더로 재질을 만든다(이미 있으면 그대로).</summary>
        private static Material LoadOrCreateMaterial(string shaderPath, string materialPath, string name)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (mat != null) return mat;
            AssetDatabase.ImportAsset(shaderPath);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
            if (shader == null) { Debug.LogError("[Bouncy UFO] 셰이더가 없습니다: " + shaderPath); return null; }
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, materialPath);
            return mat;
        }

        /// <summary>네온 빛(더하기) 재질(11/29).</summary>
        private static Material LoadOrCreateGlowMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GlowMaterialPath);
            if (mat != null) return mat;
            AssetDatabase.ImportAsset(GlowShaderPath);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(GlowShaderPath);
            if (shader == null) { Debug.LogError("[Bouncy UFO] 셰이더가 없습니다: " + GlowShaderPath); return null; }
            mat = new Material(shader) { name = "SpriteGlow" };
            AssetDatabase.CreateAsset(mat, GlowMaterialPath);
            return mat;
        }

        private static Material LoadOrCreateFlashMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(FlashMaterialPath);
            if (mat != null) return mat;
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(FlashShaderPath);
            if (shader == null) { Debug.LogError("[Bouncy UFO] 셰이더가 없습니다: " + FlashShaderPath); return null; }
            mat = new Material(shader) { name = "SpriteFlash" };
            AssetDatabase.CreateAsset(mat, FlashMaterialPath);
            return mat;
        }

        /// <summary>
        /// 일반 몬스터 (11/29, 09 문서): 톤톤·로로·푸푸·라라(+ 라라 중간·작은). 이미 있으면 그대로 쓴다(Inspector에서 고친 값 유지).
        /// 체력 = 기본 탄 몇 발에 죽는지. 처음 나오는 라운드: 톤톤 1-1, 로로 1-2, 라라 1-3, 푸푸 2-1 (unlockWave = 라운드 번호 + 1).
        /// 옛 떼거리·돌진·덩치형·적 UFO·별 몬스터 데이터는 지웠다(박치기 버전은 git 브랜치 ram-version).
        /// </summary>
        private static MonsterDefinition[] LoadOrCreateMonsters()
        {
            if (!AssetDatabase.IsValidFolder(MonsterDataFolder))
                AssetDatabase.CreateFolder("Assets/Game/Data", "Monsters");

            // 일반형: 그냥 내려온다. 가장 많이 나옴
            var tonton = LoadOrCreateMonster("TonTon", d =>
            {
                d.nameKey = "monster.swarm"; d.scale = 1f; d.hitRadiusPx = 7f;
                d.maxHp = 1; d.earthDamage = 5; d.speed = 0.09f; d.knockbackScale = 1f;
                d.groupSize = 1; d.spawnWeight = 4f; d.unlockWave = 1;
                d.exp = 1; d.score = 10;
            });
            // 돌진형: 화면 위쪽 절반 아무 데서나 딱 한 번, 0.5초 멈칫(떨림) → 0.6초 빠르게 → 원래 속도
            var roro = LoadOrCreateMonster("RoRo", d =>
            {
                d.nameKey = "monster.charger"; d.scale = 1f; d.hitRadiusPx = 9f;
                d.maxHp = 2; d.earthDamage = 3; d.speed = 0.07f; d.knockbackScale = 0.9f;
                d.pattern = MonsterDefinition.MovePattern.Charge;
                d.chargeTriggerFraction = 0.1f; d.chargeTriggerMax = 0.5f; d.chargeWindup = 0.5f; d.chargeSpeed = 0.3f; d.chargeDuration = 0.6f;
                d.groupSize = 1; d.spawnWeight = 2.5f; d.unlockWave = 2;
                d.exp = 2; d.score = 10;
            });
            // 방패형: 몸 주위를 도는 방패 조각 3개(2초에 한 바퀴), 조각 사이 틈으로 쏴야 몸에 맞음
            var pupu = LoadOrCreateMonster("PuPu", d =>
            {
                d.nameKey = "monster.tank"; d.scale = 1f; d.hitRadiusPx = 8f;
                d.maxHp = 3; d.earthDamage = 10; d.speed = 0.05f; d.knockbackScale = 0.5f;
                ShieldOrb(d);
                d.groupSize = 1; d.spawnWeight = 1.5f; d.unlockWave = 6;
                d.exp = 3; d.score = 10;
            });
            // 분열형: 큰 1 → 중간 2 → 작은 4 (한 마리에서 처치 7번). 중간·작은은 직접 나오지 않는다
            var lalaSmall = LoadOrCreateMonster("LaLaSmall", d =>
            {
                d.nameKey = "monster.lala"; d.scale = 1f; d.hitRadiusPx = 5f;
                d.maxHp = 1; d.earthDamage = 1; d.speed = 0.10f; d.knockbackScale = 1f;
                d.spawnWeight = 0f; d.unlockWave = 99; d.exp = 1; d.score = 10;
            });
            var lalaMid = LoadOrCreateMonster("LaLaMid", d =>
            {
                d.nameKey = "monster.lala"; d.scale = 1f; d.hitRadiusPx = 8f;
                d.maxHp = 2; d.earthDamage = 3; d.speed = 0.08f; d.knockbackScale = 1f;
                d.splitInto = lalaSmall; d.splitCount = 2;
                d.spawnWeight = 0f; d.unlockWave = 99; d.exp = 1; d.score = 10;
            });
            var lala = LoadOrCreateMonster("LaLa", d =>
            {
                d.nameKey = "monster.lala"; d.scale = 1f; d.hitRadiusPx = 11f;
                d.maxHp = 3; d.earthDamage = 5; d.speed = 0.06f; d.knockbackScale = 0.8f;
                d.splitInto = lalaMid; d.splitCount = 2;
                d.groupSize = 1; d.spawnWeight = 1.5f; d.unlockWave = 3;
                d.exp = 2; d.score = 10;
            });
            // ---- 09 문서 나머지(11/29): 첫 등장 = 라운드마다 하나씩(사용자 결정) ----
            // 사격형: 위에서 25~35%까지 내려와 멈춰 좌우로 오가며 2.5초마다 투사체(2-2부터)
            var susu = LoadOrCreateMonster("SuSu", d => SuSu(d, false));
            // 방패 + 돌진(2-3부터)
            var roroShield = LoadOrCreateMonster("RoRoShield", d =>
            {
                d.nameKey = "monster.charger_shield"; d.scale = 1f; d.hitRadiusPx = 9f;
                d.maxHp = 2; d.earthDamage = 3; d.speed = 0.07f; d.knockbackScale = 0.9f;
                d.pattern = MonsterDefinition.MovePattern.Charge;
                d.chargeTriggerFraction = 0.1f; d.chargeTriggerMax = 0.5f; d.chargeWindup = 0.5f; d.chargeSpeed = 0.3f; d.chargeDuration = 0.6f;
                ShieldOrb(d);
                d.groupSize = 1; d.spawnWeight = 1.2f; d.unlockWave = 8;
                d.exp = 2; d.score = 10;
            });
            // 폭발형: 죽을 때 반지름 20 안 몬스터에 피해 2 + 지구 쪽 투사체 3발(각 지구 피해 2) (3-1부터)
            var tutu = LoadOrCreateMonster("TuTu", d =>
            {
                d.nameKey = "monster.tutu"; d.special = MonsterDefinition.Special.Exploder;
                d.scale = 1f; d.hitRadiusPx = 9f;
                d.maxHp = 2; d.earthDamage = 3; d.speed = 0.08f; d.knockbackScale = 1f;
                d.explodeRadiusPx = 20f; d.explodeDamage = 2f; d.explodeShots = 1; d.shotDamage = 2; d.shotSpeed = 0.12f;
                d.groupSize = 1; d.spawnWeight = 1.5f; d.unlockWave = 11;
                d.exp = 2; d.score = 10;
            });
            // 문어다리형: 벽에 붙어 다리가 자람(6초마다), 체력 = 다리 단계, 최대 다리는 총알을 막음 (3-2부터)
            var rere = LoadOrCreateMonster("ReRe", d =>
            {
                d.nameKey = "monster.rere"; d.special = MonsterDefinition.Special.Tentacle;
                d.pattern = MonsterDefinition.MovePattern.Static;
                d.scale = 1f; d.hitRadiusPx = 9f;
                d.maxHp = 3; d.earthDamage = 0; d.speed = 0f; d.knockbackScale = 0f;
                d.legStepSeconds = 6f; d.legThrowIntervals = new[] { 4f, 3f, 2f }; d.legMaxFraction = 0.25f;
                d.tentacleHeight = new Vector2(0.5f, 0.6f); d.shotDamage = 3; d.shotSpeed = 0.12f; // 11/29: 샷건 사거리 안
                d.groupSize = 1; d.spawnWeight = 0.8f; d.unlockWave = 12;
                d.exp = 3; d.score = 10;
            });
            // 방패 + 사격(3-3부터). 방패가 자기 투사체는 막지 않음
            var susuShield = LoadOrCreateMonster("SuSuShield", d => SuSu(d, true));
            // 유령형: 밤 이벤트에서만, 총알 통과, 라이트로 약 0.5초면 죽음 (4-1부터)
            var gogo = LoadOrCreateMonster("GoGo", d => GoGo(d, false));
            // 방패 + 유령(4-2부터): 조각이 라이트도 가림
            var gogoShield = LoadOrCreateMonster("GoGoShield", d => GoGo(d, true));

            // 지운 옛 몬스터 데이터(있으면)
            foreach (var old in new[] { "Swarm", "Charger", "Tank", "EnemyUfo", "Star" })
                AssetDatabase.DeleteAsset(MonsterDataFolder + "/" + old + ".asset");
            AssetDatabase.SaveAssets();
            // [0]은 꼭 톤톤(보스 부하·튜토리얼), [1] 로로, [2] 푸푸(튜토리얼 순서). 라라 중간·작은은 목록에 넣지 않는다(직접 안 나옴)
            return new[] { tonton, roro, pupu, lala, susu, roroShield, tutu, rere, susuShield, gogo, gogoShield };
        }

        /// <summary>
        /// 방패 조각 설정(11/29 사용자 수정: 3개는 너무 세서 **크게 1개**만 몸 주위를 빙빙). 푸푸·로로/수수/고고(방패) 공통.
        /// 이미 있는 데이터도 빌드할 때마다 이 값으로 맞춘다(RelinkArt).
        /// </summary>
        private static void ShieldOrb(MonsterDefinition d)
        {
            d.shieldOrbs = 1; d.shieldOrbitPx = 16f; d.shieldOrbRadiusPx = 6f; d.shieldOrbPeriod = 2f;
        }

        private static void SuSu(MonsterDefinition d, bool shield)
        {
            d.nameKey = shield ? "monster.susu_shield" : "monster.susu"; d.special = MonsterDefinition.Special.Shooter;
            d.scale = 1f; d.hitRadiusPx = 8f;
            d.maxHp = 2; d.earthDamage = 5; d.speed = 0.07f; d.knockbackScale = 0.8f;
            d.pattern = MonsterDefinition.MovePattern.Patrol;
            d.patrolStartFraction = 0.5f; d.patrolStartMax = 0.6f; d.patrolSpeed = 0.15f; d.patrolDescendSpeed = 0f; // 11/29: 샷건 사거리 안
            d.shotInterval = 2.5f; d.shotSpeed = 0.12f; d.shotDamage = 5;
            if (shield) { ShieldOrb(d); }
            d.groupSize = 1; d.spawnWeight = shield ? 1f : 1.5f; d.unlockWave = shield ? 13 : 7;
            d.exp = 2; d.score = 10;
        }

        private static void GoGo(MonsterDefinition d, bool shield)
        {
            d.nameKey = shield ? "monster.gogo_shield" : "monster.gogo"; d.special = MonsterDefinition.Special.Ghost;
            d.scale = 1f; d.hitRadiusPx = 8f;
            d.maxHp = 1; d.earthDamage = 5; d.speed = 0.06f; d.knockbackScale = 0f;
            d.wobbleAmplitudePx = 10f; d.wobbleFrequency = 0.5f; // 살랑살랑
            d.ghostAlpha = 0.6f; d.lightDamagePerSecond = 2f;
            if (shield) { ShieldOrb(d); }
            d.groupSize = 1; d.spawnWeight = shield ? 1f : 3f; d.unlockWave = shield ? 17 : 16;
            d.exp = 2; d.score = 10;
        }

        /// <summary>라라가 나뉘어 나오는 중간·작은 라라(목록에 없어서 그림 연결용으로 따로 찾는다).</summary>
        private static MonsterDefinition LoadMonster(string name) => AssetDatabase.LoadAssetAtPath<MonsterDefinition>(MonsterDataFolder + "/" + name + ".asset");

        /// <summary>보스 1종(더미 그림). 회차마다 체력이 늘어난다(GameConfig).</summary>
        private static MonsterDefinition LoadOrCreateBoss()
        {
            if (!AssetDatabase.IsValidFolder(MonsterDataFolder))
                AssetDatabase.CreateFolder("Assets/Game/Data", "Monsters");
            var boss = LoadOrCreateMonster("Boss", d =>
            {
                d.kind = MonsterDefinition.Kind.Boss;
                d.nameKey = "monster.boss1"; d.sprite = Sheet(BossSheet, 0, 0);
                d.scale = 1f; d.hitRadiusPx = 16f;
                d.maxHp = 40; d.earthDamage = 30; d.speed = 0.08f; d.knockbackScale = 0.25f;
                d.pattern = MonsterDefinition.MovePattern.Patrol;
                d.patrolStartFraction = 0.22f; d.patrolSpeed = 0.18f; d.patrolDescendSpeed = 0.006f;
                d.spawnWeight = 0f; d.unlockWave = 1;
                d.exp = 20; d.score = 500;
            });
            AssetDatabase.SaveAssets();
            return boss;
        }

        /// <summary>
        /// 스테이지별 보스(11/28). 1 = 기존 Boss(부하 부르기, 튜토리얼 보스), 2 = 좌우 돌진, 3 = 방패, 4 = 분열.
        /// 진보스는 2배 크기에 능력 2개 이상. 이미 있으면 그대로 쓴다(Inspector에서 고친 값 유지).
        /// </summary>
        private static void LoadOrCreateStageBosses(GameAssets assets)
        {
            const MonsterDefinition.BossTrait Summon = MonsterDefinition.BossTrait.Summon;
            const MonsterDefinition.BossTrait Dash = MonsterDefinition.BossTrait.SideCharge;
            const MonsterDefinition.BossTrait Shield = MonsterDefinition.BossTrait.Shield;
            const MonsterDefinition.BossTrait Split = MonsterDefinition.BossTrait.Split;

            void Base(MonsterDefinition d, string key, int row, int col, int scale, int hp, int score)
            {
                d.kind = MonsterDefinition.Kind.Boss;
                d.nameKey = key; d.sprite = Sheet(BossSheet, row, col);
                d.scale = scale; d.hitRadiusPx = 16f;
                d.maxHp = hp; d.earthDamage = 30 * scale; d.speed = 0.08f; d.knockbackScale = scale > 1 ? 0.15f : 0.25f;
                d.pattern = MonsterDefinition.MovePattern.Patrol;
                d.patrolStartFraction = scale > 1 ? 0.26f : 0.22f; d.patrolSpeed = 0.18f; d.patrolDescendSpeed = 0.006f;
                d.spawnWeight = 0f; d.unlockWave = 1;
                d.exp = 20 * scale; d.score = score;
            }

            // 분열 새끼들(다시 분열하지 않는다)
            var mini4 = LoadOrCreateMonster("Boss4Mini", d =>
            {
                Base(d, "monster.boss4.mini", 2, 3, 1, 14, 150);
                d.hitRadiusPx = 9f; d.earthDamage = 12; d.knockbackScale = 0.45f; d.patrolSpeed = 0.26f;
            });
            var final3Child = LoadOrCreateMonster("FinalBoss3Child", d =>
            {
                Base(d, "monster.final3.child", 1, 2, 1, 22, 250);
                d.bossTraits = Shield; d.shieldInterval = 6f; d.shieldDuration = 1.2f;
            });
            var final4Child = LoadOrCreateMonster("FinalBoss4Child", d =>
            {
                Base(d, "monster.final4.child", 1, 3, 1, 24, 300);
                d.bossTraits = Dash | Shield; d.dashInterval = 5f; d.shieldInterval = 6f; d.shieldDuration = 1.2f;
            });

            var boss2 = LoadOrCreateMonster("Boss2", d =>
            {
                Base(d, "monster.boss2", 0, 1, 1, 45, 600);
                d.bossTraits = Dash; d.dashInterval = 4f; d.dashWindup = 0.6f; d.dashSpeed = 1.1f; d.dashStepPx = 6f;
            });
            var boss3 = LoadOrCreateMonster("Boss3", d =>
            {
                Base(d, "monster.boss3", 0, 2, 1, 50, 700);
                d.bossTraits = Shield; d.shieldInterval = 5f; d.shieldDuration = 1.5f;
            });
            var boss4 = LoadOrCreateMonster("Boss4", d =>
            {
                Base(d, "monster.boss4", 0, 3, 1, 45, 800);
                d.bossTraits = Split; d.splitInto = mini4; d.splitCount = 2;
            });

            var final1 = LoadOrCreateMonster("FinalBoss1", d =>
            {
                Base(d, "monster.final1", 1, 0, 2, 50, 1500);
                d.bossTraits = Summon | Dash; d.summonInterval = 7f; d.summonCount = 2; d.dashInterval = 5f; d.dashSpeed = 0.9f;
            });
            var final2 = LoadOrCreateMonster("FinalBoss2", d =>
            {
                Base(d, "monster.final2", 1, 1, 2, 55, 2000);
                d.bossTraits = Dash | Shield; d.dashInterval = 4.5f; d.dashSpeed = 1f; d.shieldInterval = 6f; d.shieldDuration = 1.5f;
            });
            var final3 = LoadOrCreateMonster("FinalBoss3", d =>
            {
                Base(d, "monster.final3", 1, 2, 2, 60, 2500);
                d.bossTraits = Shield | Split; d.shieldInterval = 5f; d.shieldDuration = 1.5f; d.splitInto = final3Child; d.splitCount = 2;
            });
            var final4 = LoadOrCreateMonster("FinalBoss4", d =>
            {
                Base(d, "monster.final4", 1, 3, 2, 65, 3000);
                d.bossTraits = Dash | Shield | Split; d.dashInterval = 4.5f; d.dashSpeed = 1f;
                d.shieldInterval = 6f; d.shieldDuration = 1.5f; d.splitInto = final4Child; d.splitCount = 2;
            });
            AssetDatabase.SaveAssets();

            // 1스테이지 보스 = 기존 Boss(튜토리얼도 이 보스). 부하 부르기는 WaveDirector가 모든 보스에게 해 준다.
            assets.stageBosses = new[] { assets.boss, boss2, boss3, boss4 };
            assets.finalBosses = new[] { final1, final2, final3, final4 };
        }

        /// <summary>다이아 운석(하얀 수정). 지나가도 지구 피해 없음, 부수면 다이아(판 안 상점 재화).</summary>
        private static MonsterDefinition LoadOrCreateDiamondMeteor()
        {
            var gem = LoadOrCreateMonster("DiamondMeteor", d =>
            {
                d.kind = MonsterDefinition.Kind.Meteor;
                d.nameKey = "meteor.diamond"; d.sprite = Sheet(CurrencySheet, 0, 3);
                d.scale = 1f; d.hitRadiusPx = 7f;
                d.maxHp = 3; d.earthDamage = 0; d.speed = 0.07f;
                d.spawnWeight = 0f; d.unlockWave = 1;
                d.exp = 0; d.score = 10; d.gold = 0; d.diamonds = 2;
            });
            AssetDatabase.SaveAssets();
            return gem;
        }

        /// <summary>재화 운석 1종(더미 그림). 지나가도 지구 피해 없음, 부수면 골드.</summary>
        private static MonsterDefinition LoadOrCreateMeteor()
        {
            var meteor = LoadOrCreateMonster("Meteor", d =>
            {
                d.kind = MonsterDefinition.Kind.Meteor;
                d.nameKey = "meteor.gold"; d.sprite = Sheet(CurrencySheet, 0, 2);
                d.scale = 1f; d.hitRadiusPx = 7f;
                d.maxHp = 3; d.earthDamage = 0; d.speed = 0.08f;
                d.spawnWeight = 0f; d.unlockWave = 1;
                d.exp = 0; d.score = 5; d.gold = 8;
            });
            AssetDatabase.SaveAssets();
            return meteor;
        }

        /// <summary>첫 빌드 카드 5장. 이미 있으면 그대로 쓴다(Inspector에서 고친 값 유지).</summary>
        private static CardDefinition[] LoadOrCreateCards()
        {
            if (!AssetDatabase.IsValidFolder(CardDataFolder))
                AssetDatabase.CreateFolder("Assets/Game/Data", "Cards");

            var list = new[]
            {
                LoadOrCreateCard("DashPower", c =>
                {
                    // 11/29: 피해 요소 삭제 → 탄속 +20%
                    c.nameKey = "card.bspeed.name"; c.descKey = "card.bspeed.desc"; c.icon = Sheet(IconSheet, 1, (int)CardDefinition.Effect.BulletSpeed);
                    c.color = new Color(1f, 0.45f, 0.4f); c.effect = CardDefinition.Effect.BulletSpeed; c.value = 0.2f; c.maxStacks = 5; c.weight = 1f;
                }, true),
                LoadOrCreateCard("DashRange", c =>
                {
                    c.nameKey = "card.firerate.name"; c.descKey = "card.firerate.desc"; c.icon = Sheet(IconSheet, 1, (int)CardDefinition.Effect.FireRate);
                    c.color = new Color(1f, 0.85f, 0.3f); c.effect = CardDefinition.Effect.FireRate; c.value = 0.15f; c.maxStacks = 5; c.weight = 1f;
                }, true),
                LoadOrCreateCard("BodySize", c =>
                {
                    c.nameKey = "card.bsize.name"; c.descKey = "card.bsize.desc"; c.icon = Sheet(IconSheet, 1, (int)CardDefinition.Effect.BulletSize);
                    c.color = new Color(0.4f, 0.9f, 1f); c.effect = CardDefinition.Effect.BulletSize; c.value = 0.3f; c.maxStacks = 3; c.weight = 0.8f;
                }, true),
                LoadOrCreateCard("ChainDamage", c =>
                {
                    c.nameKey = "card.piercing.name"; c.descKey = "card.piercing.desc"; c.icon = Sheet(IconSheet, 1, (int)CardDefinition.Effect.PierceUp);
                    c.color = new Color(0.6f, 1f, 0.5f); c.effect = CardDefinition.Effect.PierceUp; c.value = 1f; c.maxStacks = 3; c.weight = 0.7f;
                }, true),
                LoadOrCreateCard("HealEarth", c =>
                {
                    c.nameKey = "card.heal.name"; c.descKey = "card.heal.desc"; c.icon = Sheet(IconSheet, 1, 4);
                    c.color = new Color(0.45f, 0.65f, 1f); c.effect = CardDefinition.Effect.HealEarth; c.value = 50f; c.price = 2; c.maxStacks = 0; c.weight = 0.7f;
                }),
                // 11/28 추가 증강
                LoadOrCreateCard("Shockwave", c =>
                {
                    c.nameKey = "card.shock.name"; c.descKey = "card.shock.desc";
                    c.color = new Color(1f, 0.6f, 0.3f); c.effect = CardDefinition.Effect.Shockwave; c.value = 3f; c.maxStacks = 3; c.weight = 0.6f;
                }),
                LoadOrCreateCard("Crit", c =>
                {
                    // 11/29: 치명타(피해 요소) 삭제 → 장전 시간 -15%
                    c.nameKey = "card.smallreload.name"; c.descKey = "card.smallreload.desc";
                    c.color = new Color(1f, 0.4f, 0.25f); c.effect = CardDefinition.Effect.SmallReload; c.value = 0.15f; c.maxStacks = 3; c.weight = 0.9f;
                }, true),
                LoadOrCreateCard("Magnet", c =>
                {
                    c.nameKey = "card.magnet.name"; c.descKey = "card.magnet.desc";
                    c.color = new Color(0.75f, 0.9f, 1f); c.effect = CardDefinition.Effect.Magnet; c.value = 0.15f; c.maxStacks = 3; c.weight = 0.9f;
                }),
                LoadOrCreateCard("EarthShield", c =>
                {
                    c.nameKey = "card.shield.name"; c.descKey = "card.shield.desc";
                    c.color = new Color(0.4f, 0.8f, 1f); c.effect = CardDefinition.Effect.EarthShield; c.value = 1f; c.maxStacks = 3; c.weight = 0.5f;
                }),
                // 11/28 추가 16종(싼 것 1~2 / 중간 8~12 / 강함 18~30)
                LoadOrCreateCard("SmallPower", c =>
                {
                    // 11/29: 피해 요소 삭제 → 탄창 +2
                    c.nameKey = "card.smallmag.name"; c.descKey = "card.smallmag.desc";
                    c.color = new Color(1f, 0.6f, 0.55f); c.effect = CardDefinition.Effect.SmallMagazine; c.value = 2f; c.maxStacks = 5; c.weight = 1f;
                }, true),
                LoadOrCreateCard("SmallRepair", c =>
                {
                    c.nameKey = "card.smallheal.name"; c.descKey = "card.smallheal.desc";
                    c.color = new Color(0.55f, 0.75f, 1f); c.effect = CardDefinition.Effect.SmallRepair; c.value = 15f; c.maxStacks = 5; c.weight = 1f;
                }),
                LoadOrCreateCard("SmallRange", c =>
                {
                    c.nameKey = "card.smallrate.name"; c.descKey = "card.smallrate.desc";
                    c.color = new Color(1f, 0.9f, 0.5f); c.effect = CardDefinition.Effect.SmallFireRate; c.value = 0.05f; c.maxStacks = 5; c.weight = 1f;
                }, true),
                LoadOrCreateCard("GoldBag", c =>
                {
                    c.nameKey = "card.goldbag.name"; c.descKey = "card.goldbag.desc";
                    c.color = new Color(1f, 0.8f, 0.25f); c.effect = CardDefinition.Effect.GoldBag; c.value = 0.1f; c.maxStacks = 5; c.weight = 0.9f;
                }),
                LoadOrCreateCard("LuckyShard", c =>
                {
                    c.nameKey = "card.lucky.name"; c.descKey = "card.lucky.desc";
                    c.color = new Color(0.7f, 1f, 0.6f); c.effect = CardDefinition.Effect.LuckyShard; c.value = 0.05f; c.maxStacks = 5; c.weight = 0.9f;
                }),
                LoadOrCreateCard("SmallBody", c =>
                {
                    c.nameKey = "card.smallsize.name"; c.descKey = "card.smallsize.desc";
                    c.color = new Color(0.55f, 0.95f, 1f); c.effect = CardDefinition.Effect.SmallBulletSize; c.value = 0.1f; c.maxStacks = 5; c.weight = 0.9f;
                }, true),
                LoadOrCreateCard("SlowRay", c =>
                {
                    c.nameKey = "card.slow.name"; c.descKey = "card.slow.desc";
                    c.color = new Color(0.75f, 0.6f, 1f); c.effect = CardDefinition.Effect.SlowRay; c.value = 0.03f; c.maxStacks = 5; c.weight = 0.9f;
                }),
                LoadOrCreateCard("MeteorHunter", c =>
                {
                    c.nameKey = "card.meteor.name"; c.descKey = "card.meteor.desc";
                    c.color = new Color(0.85f, 0.7f, 0.5f); c.effect = CardDefinition.Effect.MeteorHunter; c.value = 0.2f; c.maxStacks = 5; c.weight = 0.9f;
                }),
                LoadOrCreateCard("Rebound", c =>
                {
                    c.nameKey = "card.bounce.name"; c.descKey = "card.bounce.desc";
                    c.color = new Color(1f, 0.55f, 0.3f); c.effect = CardDefinition.Effect.BounceShot; c.value = 1f; c.maxStacks = 2; c.weight = 0.6f;
                }, true),
                LoadOrCreateCard("Frost", c =>
                {
                    c.nameKey = "card.frost.name"; c.descKey = "card.frost.desc";
                    c.color = new Color(0.6f, 0.9f, 1f); c.effect = CardDefinition.Effect.Frost; c.value = 2f; c.maxStacks = 2; c.weight = 0.6f;
                }),
                LoadOrCreateCard("LeechRepair", c =>
                {
                    c.nameKey = "card.leech.name"; c.descKey = "card.leech.desc";
                    c.color = new Color(0.9f, 0.35f, 0.45f); c.effect = CardDefinition.Effect.LeechRepair; c.value = 5f; c.maxStacks = 2; c.weight = 0.6f;
                }),
                LoadOrCreateCard("BossHunter", c =>
                {
                    c.nameKey = "card.boss.name"; c.descKey = "card.boss.desc";
                    // 11/29: 피해 요소라 상점에 안 나옴(weight 0)
                    c.color = new Color(1f, 0.35f, 0.35f); c.effect = CardDefinition.Effect.BossHunter; c.value = 3f; c.maxStacks = 3; c.weight = 0f;
                }, true),
                LoadOrCreateCard("DoubleDash", c =>
                {
                    c.nameKey = "card.magazine.name"; c.descKey = "card.magazine.desc";
                    c.color = new Color(0.45f, 1f, 1f); c.effect = CardDefinition.Effect.BiggerMagazine; c.value = 4f; c.maxStacks = 3; c.weight = 0.6f;
                }, true),
                LoadOrCreateCard("PoisonCloud", c =>
                {
                    c.nameKey = "card.poison.name"; c.descKey = "card.poison.desc";
                    // 11/29: 피해 요소라 상점에 안 나옴(weight 0)
                    c.color = new Color(0.55f, 1f, 0.35f); c.effect = CardDefinition.Effect.PoisonCloud; c.value = 1f; c.maxStacks = 2; c.weight = 0f;
                }, true),
                LoadOrCreateCard("Pierce", c =>
                {
                    c.nameKey = "card.reload.name"; c.descKey = "card.reload.desc";
                    c.color = new Color(0.9f, 0.9f, 1f); c.effect = CardDefinition.Effect.FastReload; c.value = 0.3f; c.maxStacks = 2; c.weight = 0.5f;
                }, true),
                LoadOrCreateCard("EarthTurret", c =>
                {
                    c.nameKey = "card.turret.name"; c.descKey = "card.turret.desc";
                    c.color = new Color(0.4f, 0.75f, 1f); c.effect = CardDefinition.Effect.EarthTurret; c.value = 2f; c.maxStacks = 2; c.weight = 0.25f;
                }),
            };
            AssetDatabase.SaveAssets();
            return list;
        }

        /// <param name="refresh">true면 이미 있어도 매번 init 값으로 다시 맞춘다(11/29 박치기 → 자동 발사로 효과가 바뀐 증강)</param>
        private static CardDefinition LoadOrCreateCard(string name, System.Action<CardDefinition> init, bool refresh = false)
        {
            string path = CardDataFolder + "/" + name + ".asset";
            var card = AssetDatabase.LoadAssetAtPath<CardDefinition>(path);
            if (card != null)
            {
                if (refresh) { init(card); EditorUtility.SetDirty(card); }
                return card;
            }
            card = ScriptableObject.CreateInstance<CardDefinition>();
            init(card);
            AssetDatabase.CreateAsset(card, path);
            return card;
        }


        private static MonsterDefinition LoadOrCreateMonster(string name, System.Action<MonsterDefinition> init)
        {
            string path = MonsterDataFolder + "/" + name + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<MonsterDefinition>(path);
            if (def != null) return def;
            def = ScriptableObject.CreateInstance<MonsterDefinition>();
            init(def);
            AssetDatabase.CreateAsset(def, path);
            return def;
        }

        /// <summary>테스트용: 이 PC의 저장(최고 기록·골드·튜토리얼 완료)을 지운다. 폰 저장은 그대로.</summary>
        [MenuItem("Bouncy UFO/Reset Save Data (this PC)")]
        public static void ResetSave()
        {
            string path = System.IO.Path.Combine(Application.persistentDataPath, "save.json");
            if (!System.IO.File.Exists(path)) { EditorUtility.DisplayDialog("Bouncy UFO", "지울 저장 파일이 없습니다.", "확인"); return; }
            if (!EditorUtility.DisplayDialog("Bouncy UFO", "이 PC의 저장(최고 기록·골드·튜토리얼 완료)을 지울까요?\n" + path, "지우기", "취소")) return;
            System.IO.File.Delete(path);
            Debug.Log("[Bouncy UFO] 저장을 지웠습니다. 다음 Play부터 튜토리얼이 다시 나옵니다.");
        }

        private static GameConfig LoadOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (config != null)
            {
                // 11/29: UFO 그림 48칸 × 0.8배(약 30×22)에 반 너비를 맞춘다(옛 값이 저장돼 있음)
                if (!Mathf.Approximately(config.ufoHalfWidthPx, 15f)) { config.ufoHalfWidthPx = 15f; EditorUtility.SetDirty(config); AssetDatabase.SaveAssets(); }
                return config;
            }
            config = ScriptableObject.CreateInstance<GameConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        private static Sprite FindSprite(string sheetPath, string name)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>().FirstOrDefault(s => s.name == name);
            if (sprite == null) Debug.LogWarning($"[Bouncy UFO] 스프라이트를 찾지 못했습니다: {sheetPath} / {name}");
            return sprite;
        }

        // ================= 5단계: 게임 물체 프리팹 (11/29) =================

        public const string ObjectFolder = "Assets/Game/Prefabs/Objects";
        public const string MonsterPrefabFolder = ObjectFolder + "/Monsters";

        /// <summary>
        /// 메뉴 [Bouncy UFO > UI 공사 > 5. 게임 물체 프리팹 만들기]: UFO·총알·몬스터 투사체·폭탄·상점 우주선·몬스터마다(운석·보스 포함) 프리팹을
        /// 없을 때만 만들고, 몬스터 데이터의 prefab 칸이 비어 있으면 연결한다. 그다음 Game 장면을 마지막으로 한 번 새로 만든다
        /// (이후 Build All Scenes는 Game 장면도 지키고 데이터만 새로고침).
        /// </summary>
        [MenuItem("Bouncy UFO/UI 공사/5. 게임 물체 프리팹 만들기")]
        public static void BuildObjectsMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Bouncy UFO",
                    "게임 물체(UFO·총알·투사체·폭탄·상점 우주선·몬스터마다)를 프리팹으로 만들고,\nGame 장면을 마지막으로 한 번 새로 만들어요(장면 안에서만 고친 건 사라져요).\n이후 Game 장면은 Build All Scenes가 다시 만들지 않아요.", "만들기", "취소"))
                return;
            GameConfig config = LoadOrCreateConfig();
            PlayArea.Init(config);
            spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            ReimportFolder(SheetPath);
            int made = BuildObjectPrefabs(config, out int linked);
            BuildScene(SceneFlow.Game, BuildGame, true);
            EditorSceneManager.OpenScene(SceneFolder + SceneFlow.Game + ".unity");
            Debug.Log($"[Bouncy UFO] 게임 물체 프리팹 새로 {made}개, 몬스터 데이터 연결 {linked}개. Game 장면을 새로 만들었어요.");
            EditorUtility.DisplayDialog("Bouncy UFO",
                $"게임 물체 프리팹을 만들었어요. 새로 만든 프리팹: {made}개, 몬스터 데이터에 연결: {linked}개\n\n" +
                $"폴더 {ObjectFolder}(몬스터는 Monsters 폴더). 프리팹을 열어 그림·크기를 고쳐 보세요.\n" +
                "몬스터는 노란 원 = 맞는 범위(데이터 hitRadiusPx). Keep Prefab Sprite를 켜면 Animator 애니메이션을 그대로 써요.", "확인");
        }

        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        /// <summary>없을 때만 프리팹으로 저장(있으면 0, 만들면 1). 만든 장면 물체는 지운다.</summary>
        private static int SaveObject(string path, System.Func<GameObject> make)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return 0;
            var go = make();
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return 1;
        }

        public static int BuildObjectPrefabs(GameConfig config, out int linked)
        {
            Folder(ObjectFolder);
            Folder(MonsterPrefabFolder);
            var glowMat = LoadOrCreateGlowMaterial();
            var flashMat = LoadOrCreateFlashMaterial();
            var pixel = LoadSprite(ArtPath + "Pixel.png");
            float px = pixel != null ? pixel.bounds.size.x : 1f;
            float U(float p) => config.PixelsToUnits(p);
            int made = 0;

            made += SaveObject(ObjectFolder + "/UFO.prefab", () => MakeUfo(config));

            made += SaveObject(ObjectFolder + "/Bullet.prefab", () =>
            {
                var go = new GameObject("Bullet");
                var glow = CreateSprite("Glow", null, glowMat, SortOrder.Ufo - 3);
                glow.transform.SetParent(go.transform, false);
                var core = CreateSprite("Core", null, glowMat, SortOrder.Ufo - 2);
                core.transform.SetParent(go.transform, false);
                var b = go.AddComponent<Bullet>();
                SetField(b, "core", core.GetComponent<SpriteRenderer>());
                SetField(b, "glow", glow.GetComponent<SpriteRenderer>());
                return go;
            });

            made += SaveObject(ObjectFolder + "/MonsterShot.prefab", () =>
            {
                var go = CreateSprite("MonsterShot", Sheet(MonsterSheet, 8, 0), spriteMat, SortOrder.MonsterHpBar - 2);
                var glow = CreateSprite("Glow", null, glowMat, SortOrder.MonsterHpBar - 3); // 빛은 코드가 그린 그림(실행할 때 채움)
                glow.transform.SetParent(go.transform, false);
                var s = go.AddComponent<MonsterShot>();
                SetField(s, "sr", go.GetComponent<SpriteRenderer>());
                SetField(s, "glow", glow.GetComponent<SpriteRenderer>());
                return go;
            });

            made += SaveObject(ObjectFolder + "/Bomb.prefab", () =>
            {
                var go = new GameObject("Bomb");
                var glow = CreateSprite("Glow", null, glowMat, SortOrder.Ufo - 5);
                glow.transform.SetParent(go.transform, false);
                var body = CreateSprite("Body", Sheet("Projectiles_16x16", 0, 2), spriteMat, SortOrder.Ufo - 4);
                body.transform.SetParent(go.transform, false);
                var b = go.AddComponent<BombShot>();
                SetField(b, "glow", glow.GetComponent<SpriteRenderer>());
                SetField(b, "body", body.GetComponent<SpriteRenderer>());
                return go;
            });

            made += SaveObject(ObjectFolder + "/ShopShip.prefab", () =>
            {
                var go = new GameObject("ShopShip");
                var ship = CreateSprite("Ship", Sheet(ShopShipSheet, 0, 0), spriteMat, SortOrder.Ufo - 2);
                ship.transform.SetParent(go.transform, false);
                var back = CreateSprite("TimerBack", pixel, spriteMat, SortOrder.Hud);
                back.transform.SetParent(go.transform, false);
                back.GetComponent<SpriteRenderer>().color = new Color(0.05f, 0.05f, 0.12f, 0.85f);
                back.transform.localScale = new Vector3(U(30f + 2f) / px, U(4f) / px, 1f); // 타이머 너비 30픽셀(ShopShip.TimerWidthPx)
                back.transform.localPosition = new Vector3(0f, -U(17f), 0f);
                var fill = CreateSprite("TimerFill", pixel, spriteMat, SortOrder.Hud + 1);
                fill.transform.SetParent(go.transform, false);
                fill.GetComponent<SpriteRenderer>().color = new Color(1f, 0.85f, 0.35f);
                var s = go.AddComponent<ShopShip>();
                SetField(s, "sprite", ship.GetComponent<SpriteRenderer>());
                SetField(s, "timerBack", back.GetComponent<SpriteRenderer>());
                SetField(s, "timerFill", fill.GetComponent<SpriteRenderer>());
                return go;
            });

            // 몬스터마다(일반·운석·보스 데이터 전부)
            linked = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:MonsterDefinition", new[] { "Assets/Game/Data" }))
            {
                var def = AssetDatabase.LoadAssetAtPath<MonsterDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (def == null) continue;
                string path = MonsterPrefabFolder + "/" + def.name + ".prefab";
                made += SaveObject(path, () =>
                {
                    var go = new GameObject(def.name);
                    var body = CreateSprite("Body", def.sprite, flashMat, def.kind == MonsterDefinition.Kind.Boss ? SortOrder.Boss : SortOrder.Monster);
                    body.transform.SetParent(go.transform, false);
                    var m = go.AddComponent<Monster>();
                    SetField(m, "body", body.GetComponent<SpriteRenderer>());
                    SetField(m, "data", def);
                    return go;
                });
                if (def.prefab == null)
                {
                    def.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    EditorUtility.SetDirty(def);
                    linked++;
                }
            }
            AssetDatabase.SaveAssets();
            return made;
        }

        /// <summary>코드로 UFO 한 대(프리팹 원본·프리팹이 없을 때): 몸통(UfoController) + Visual(그림·통통 연출).</summary>
        private static GameObject MakeUfo(GameConfig config)
        {
            var ufo = new GameObject("UFO");
            var controller = ufo.AddComponent<UfoController>();
            var visual = CreateSprite("Visual", Sheet(PlayerUfo48Sheet, 0, 0), spriteMat, SortOrder.Ufo);
            visual.transform.SetParent(ufo.transform, false);
            visual.transform.localScale = Vector3.one * config.ufoVisualScale; // 11/29: 0.8배(통통 연출은 이 크기를 기준으로)
            var squash = visual.AddComponent<SquashStretch>();
            SetField(controller, "visual", squash);
            return ufo;
        }

        private static GameObject CreateSprite(string name, Sprite sprite, Material mat, int order)
        {
            var go = new GameObject(name);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingOrder = order;
            return go;
        }

        private static void SetField(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
