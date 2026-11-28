using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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
        private const string PlayerUfoSheet = "PlayerUfo_32x32";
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
        private const string TextShaderPath = "Assets/TextMesh Pro/Shaders/TMP_Bitmap-Mobile.shader";
        private const string MonsterDataFolder = "Assets/Game/Data/Monsters";
        private const string FlashShaderPath = "Assets/Game/Shaders/SpriteFlash.shader";
        private const string FlashMaterialPath = "Assets/Game/Data/SpriteFlash.mat";
        private const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        /// <summary>빌드 순서. 0번(타이틀)이 앱을 켜면 처음 나오는 씬.</summary>
        private static readonly string[] SceneOrder = { SceneFlow.Title, SceneFlow.Lobby, SceneFlow.Loading, SceneFlow.Game, SceneFlow.Result };

        private static Material spriteMat;

        [MenuItem("Bouncy UFO/Build All Scenes")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Bouncy UFO",
                    "5개 씬(Title, Lobby, Loading, Game, Result)을 새로 만들까요?\n있던 씬 파일은 덮어씁니다.", "새로 만들기", "취소"))
                return;

            BuildScene(SceneFlow.Title, BuildTitle);
            BuildScene(SceneFlow.Lobby, BuildLobby);
            BuildScene(SceneFlow.Loading, BuildLoading);
            BuildScene(SceneFlow.Game, BuildGame);
            BuildScene(SceneFlow.Result, BuildResult);
            AppIconSetup.Apply(); // 앱 아이콘(도트 지구)

            EditorBuildSettings.scenes = SceneOrder.Select(n => new EditorBuildSettingsScene(SceneFolder + n + ".unity", true)).ToArray();
            EditorSceneManager.OpenScene(SceneFolder + SceneFlow.Title + ".unity");
            Debug.Log("[Bouncy UFO] 5개 씬을 만들고 빌드 목록에 넣었습니다. Title 씬에서 Play 하세요.");
        }

        private static void BuildScene(string name, System.Action<GameConfig, TapInput> content)
        {
            GameConfig config = LoadOrCreateConfig();
            PlayArea.Init(config);
            spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var input = CreateCommon(config);
            content(config, input);
            EditorSceneManager.SaveScene(scene, SceneFolder + name + ".unity");
        }

        /// <summary>모든 씬 공통: 설정·그림 모음, 카메라, 배경, 입력.</summary>
        private static TapInput CreateCommon(GameConfig config)
        {
            var rootGo = new GameObject("GameRoot");
            var root = rootGo.AddComponent<GameRoot>();
            SetField(root, "config", config);
            var assets = rootGo.AddComponent<GameAssets>();
            ReimportFolder(SheetPath); // 시트 자르기(SheetImporter)가 확실히 적용되게
            assets.sparkSprite = Sheet(EffectSheet, 0, 0);
            assets.pixelSprite = LoadSprite(ArtPath + "Pixel.png");
            assets.spriteMaterial = spriteMat;
            assets.flashMaterial = LoadOrCreateFlashMaterial();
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
            assets.fontLicense = AssetDatabase.LoadAssetAtPath<TextAsset>(FontPath + "Galmuri-OFL.txt");
            // 플레이어 UFO(임시 그림, 사용자가 같은 시트에 새로 그릴 예정): 기본·넓은접시·자석·드릴
            assets.ufoSprites = SheetRow(PlayerUfoSheet, 0, 4);
            assets.ufoSprite = assets.ufoSprites[0];
            assets.diamondSprite = Sheet(CurrencySheet, 0, 1);
            assets.shopShipSprite = Sheet(ShopShipSheet, 0, 0);
            assets.iconRanking = Sheet(IconSheet, 0, 0);
            assets.iconSettings = Sheet(IconSheet, 0, 1);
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

            // 카메라: 플레이 영역 전체가 보이게(정수 배율 도트)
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

            // 지구 (화면 아래를 꽉 채우고 윗부분만 보이는 큰 지구, 스스로 돈다) + 체력 바
            var earthGo = new GameObject("Earth");
            var earth = earthGo.AddComponent<Earth>();
            SetField(session, "earth", earth);
            var bar = new GameObject("EarthHealthBar").AddComponent<EarthHealthBar>();
            SetField(bar, "earth", earth);

            // UFO (조준·돌진·몸통 박치기 + 통통 연출)
            var ufo = new GameObject("UFO");
            var controller = ufo.AddComponent<UfoController>();
            var visual = CreateSprite("Visual", Sheet(PlayerUfoSheet, 0, 0), spriteMat, SortOrder.Ufo);
            visual.transform.SetParent(ufo.transform, false);
            var squash = visual.AddComponent<SquashStretch>();
            SetField(controller, "input", input);
            SetField(controller, "visual", squash);
            ufo.transform.position = new Vector3(0f, PlayArea.Bottom + config.PixelsToUnits(config.ufoHeightFromBottomPx), 0f);

            // 몬스터 등장
            var spawner = new GameObject("MonsterSpawner").AddComponent<MonsterSpawner>();
            var warning = new GameObject("WarningFlash").AddComponent<WarningFlash>();
            var gold = new GameObject("GoldDrops").AddComponent<GoldDrops>();
            SetField(gold, "target", ufo.transform);
            var waves = new GameObject("WaveDirector").AddComponent<WaveDirector>();
            SetField(waves, "spawner", spawner);
            SetField(waves, "warning", warning);
            SetField(waves, "gold", gold);

            // 위쪽 표시: 골드·점수·웨이브, 보스 체력 바
            var hud = new GameObject("TopHud").AddComponent<TopHud>();
            SetField(hud, "waves", waves);
            var bossBar = new GameObject("BossHealthBar").AddComponent<BossHealthBar>();
            SetField(bossBar, "waves", waves);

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
            new GameObject("PauseMenu").AddComponent<PauseMenu>();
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
            var m = assets.monsters;
            if (m != null && m.Length >= 3)
            {
                Set(m[0], Sheet(MonsterSheet, 0, 0), SheetRow(MonsterSheet, 0, 4)); // 떼거리형
                Set(m[1], Sheet(MonsterSheet, 1, 1), SheetRow(MonsterSheet, 1, 3)); // 돌진형
                Set(m[2], Sheet(MonsterSheet, 2, 1), SheetRow(MonsterSheet, 2, 3)); // 덩치형
            }
            if (m != null && m.Length >= 5)
            {
                Set(m[3], Sheet(MonsterSheet, 3, 0), SheetRow(MonsterSheet, 3, 3)); // 적 UFO
                Set(m[4], Sheet(MonsterSheet, 4, 0), SheetRow(MonsterSheet, 4, 3)); // 별 몬스터
            }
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
                case CardDefinition.Effect.DashRange: return 3;
                case CardDefinition.Effect.HealEarth: return 4;
                case CardDefinition.Effect.Magnet: return 5;
                case CardDefinition.Effect.DashPower: return 6;
                case CardDefinition.Effect.BodySize: return 10;
                case CardDefinition.Effect.ChainDamage: return 12;
                case CardDefinition.Effect.Crit: return 15;
                case CardDefinition.Effect.Shockwave: return 20;
                case CardDefinition.Effect.EarthShield: return 28;
                // 11/28 추가
                case CardDefinition.Effect.SmallPower: return 1;
                case CardDefinition.Effect.SmallRepair: return 1;
                case CardDefinition.Effect.SmallRange: return 1;
                case CardDefinition.Effect.GoldBag: return 2;
                case CardDefinition.Effect.LuckyShard: return 1;
                case CardDefinition.Effect.SmallBody: return 2;
                case CardDefinition.Effect.SlowRay: return 2;
                case CardDefinition.Effect.MeteorHunter: return 1;
                case CardDefinition.Effect.Rebound: return 8;
                case CardDefinition.Effect.Frost: return 9;
                case CardDefinition.Effect.LeechRepair: return 10;
                case CardDefinition.Effect.BossHunter: return 12;
                case CardDefinition.Effect.DoubleDash: return 25;
                case CardDefinition.Effect.PoisonCloud: return 18;
                case CardDefinition.Effect.Pierce: return 22;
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

        /// <summary>첫 빌드 몬스터 3종. 이미 있으면 그대로 쓴다(Inspector에서 고친 값 유지).</summary>
        private static MonsterDefinition[] LoadOrCreateMonsters()
        {
            if (!AssetDatabase.IsValidFolder(MonsterDataFolder))
                AssetDatabase.CreateFolder("Assets/Game/Data", "Monsters");

            var swarm = LoadOrCreateMonster("Swarm", d =>
            {
                d.nameKey = "monster.swarm"; d.sprite = Sheet(MonsterSheet, 0, 0); d.colorVariants = SheetRow(MonsterSheet, 0, 4);
                d.scale = 1f; d.hitRadiusPx = 6f;
                d.maxHp = 2; d.earthDamage = 3; d.speed = 0.09f; d.knockbackScale = 1f;
                d.wobbleAmplitudePx = 6f; d.wobbleFrequency = 0.8f;
                d.groupSize = 1; d.groupSpreadPx = 56f; d.spawnWeight = 4f; d.unlockWave = 1;
                d.exp = 1; d.score = 10;
            });
            var charger = LoadOrCreateMonster("Charger", d =>
            {
                d.nameKey = "monster.charger"; d.sprite = Sheet(MonsterSheet, 1, 1); d.colorVariants = SheetRow(MonsterSheet, 1, 3);
                d.scale = 1f; d.hitRadiusPx = 8f;
                d.maxHp = 4; d.earthDamage = 6; d.speed = 0.08f; d.knockbackScale = 0.9f;
                d.pattern = MonsterDefinition.MovePattern.Charge;
                d.chargeTriggerFraction = 0.3f; d.chargeWindup = 0.5f; d.chargeSpeed = 0.6f;
                d.groupSize = 1; d.spawnWeight = 3f; d.unlockWave = 2;
                d.exp = 2; d.score = 25;
            });
            var tank = LoadOrCreateMonster("Tank", d =>
            {
                d.nameKey = "monster.tank"; d.sprite = Sheet(MonsterSheet, 2, 1); d.colorVariants = SheetRow(MonsterSheet, 2, 3);
                d.scale = 1f; d.hitRadiusPx = 13f;
                d.maxHp = 10; d.earthDamage = 15; d.speed = 0.04f; d.knockbackScale = 0.5f;
                d.groupSize = 1; d.spawnWeight = 1.5f; d.unlockWave = 3;
                d.exp = 6; d.score = 80;
            });
            // 11/28 추가: 적 UFO(좌우로 크게 오가며 내려옴), 별 몬스터(빠르고 약함, 갈지자)
            var ufo = LoadOrCreateMonster("EnemyUfo", d =>
            {
                d.nameKey = "monster.ufo"; d.sprite = Sheet(MonsterSheet, 3, 0); d.colorVariants = SheetRow(MonsterSheet, 3, 3);
                d.scale = 1f; d.hitRadiusPx = 11f;
                d.maxHp = 6; d.earthDamage = 8; d.speed = 0.06f; d.knockbackScale = 0.8f;
                d.wobbleAmplitudePx = 20f; d.wobbleFrequency = 0.35f;
                d.groupSize = 1; d.spawnWeight = 2f; d.unlockWave = 4;
                d.exp = 3; d.score = 40;
            });
            var star = LoadOrCreateMonster("Star", d =>
            {
                d.nameKey = "monster.star"; d.sprite = Sheet(MonsterSheet, 4, 0); d.colorVariants = SheetRow(MonsterSheet, 4, 3);
                d.scale = 1f; d.hitRadiusPx = 8f;
                d.maxHp = 2; d.earthDamage = 4; d.speed = 0.13f; d.knockbackScale = 1.1f;
                d.wobbleAmplitudePx = 12f; d.wobbleFrequency = 1.6f;
                d.groupSize = 1; d.spawnWeight = 2.5f; d.unlockWave = 6;
                d.exp = 2; d.score = 30;
            });
            AssetDatabase.SaveAssets();
            return new[] { swarm, charger, tank, ufo, star }; // [0]은 꼭 떼거리형(보스 부하)
        }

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
                    c.nameKey = "card.dash.name"; c.descKey = "card.dash.desc"; c.icon = Sheet(IconSheet, 1, 0);
                    c.color = new Color(1f, 0.45f, 0.4f); c.effect = CardDefinition.Effect.DashPower; c.value = 2f; c.maxStacks = 5; c.weight = 1f; c.price = 3;
                }),
                LoadOrCreateCard("DashRange", c =>
                {
                    c.nameKey = "card.range.name"; c.descKey = "card.range.desc"; c.icon = Sheet(IconSheet, 1, 1);
                    c.color = new Color(1f, 0.85f, 0.3f); c.effect = CardDefinition.Effect.DashRange; c.value = 0.2f; c.price = 2; c.maxStacks = 5; c.weight = 1f;
                }),
                LoadOrCreateCard("BodySize", c =>
                {
                    c.nameKey = "card.body.name"; c.descKey = "card.body.desc"; c.icon = Sheet(IconSheet, 1, 2);
                    c.color = new Color(0.4f, 0.9f, 1f); c.effect = CardDefinition.Effect.BodySize; c.value = 0.4f; c.maxStacks = 3; c.weight = 0.8f; c.price = 3;
                }),
                LoadOrCreateCard("ChainDamage", c =>
                {
                    c.nameKey = "card.chain.name"; c.descKey = "card.chain.desc"; c.icon = Sheet(IconSheet, 1, 3);
                    c.color = new Color(0.6f, 1f, 0.5f); c.effect = CardDefinition.Effect.ChainDamage; c.value = 2f; c.price = 3; c.maxStacks = 3; c.weight = 0.8f;
                }),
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
                    c.nameKey = "card.crit.name"; c.descKey = "card.crit.desc";
                    c.color = new Color(1f, 0.4f, 0.25f); c.effect = CardDefinition.Effect.Crit; c.value = 0.15f; c.maxStacks = 3; c.weight = 0.7f;
                }),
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
                    c.nameKey = "card.smallpower.name"; c.descKey = "card.smallpower.desc";
                    c.color = new Color(1f, 0.6f, 0.55f); c.effect = CardDefinition.Effect.SmallPower; c.value = 1f; c.maxStacks = 5; c.weight = 1f;
                }),
                LoadOrCreateCard("SmallRepair", c =>
                {
                    c.nameKey = "card.smallheal.name"; c.descKey = "card.smallheal.desc";
                    c.color = new Color(0.55f, 0.75f, 1f); c.effect = CardDefinition.Effect.SmallRepair; c.value = 15f; c.maxStacks = 5; c.weight = 1f;
                }),
                LoadOrCreateCard("SmallRange", c =>
                {
                    c.nameKey = "card.smallrange.name"; c.descKey = "card.smallrange.desc";
                    c.color = new Color(1f, 0.9f, 0.5f); c.effect = CardDefinition.Effect.SmallRange; c.value = 0.08f; c.maxStacks = 5; c.weight = 1f;
                }),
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
                    c.nameKey = "card.smallbody.name"; c.descKey = "card.smallbody.desc";
                    c.color = new Color(0.55f, 0.95f, 1f); c.effect = CardDefinition.Effect.SmallBody; c.value = 0.12f; c.maxStacks = 5; c.weight = 0.9f;
                }),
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
                    c.nameKey = "card.rebound.name"; c.descKey = "card.rebound.desc";
                    c.color = new Color(1f, 0.55f, 0.3f); c.effect = CardDefinition.Effect.Rebound; c.value = 2f; c.maxStacks = 3; c.weight = 0.6f;
                }),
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
                    c.color = new Color(1f, 0.35f, 0.35f); c.effect = CardDefinition.Effect.BossHunter; c.value = 3f; c.maxStacks = 3; c.weight = 0.5f;
                }),
                LoadOrCreateCard("DoubleDash", c =>
                {
                    c.nameKey = "card.double.name"; c.descKey = "card.double.desc";
                    c.color = new Color(0.45f, 1f, 1f); c.effect = CardDefinition.Effect.DoubleDash; c.value = 1f; c.maxStacks = 1; c.weight = 0.3f;
                }),
                LoadOrCreateCard("PoisonCloud", c =>
                {
                    c.nameKey = "card.poison.name"; c.descKey = "card.poison.desc";
                    c.color = new Color(0.55f, 1f, 0.35f); c.effect = CardDefinition.Effect.PoisonCloud; c.value = 1f; c.maxStacks = 2; c.weight = 0.35f;
                }),
                LoadOrCreateCard("Pierce", c =>
                {
                    c.nameKey = "card.pierce.name"; c.descKey = "card.pierce.desc";
                    c.color = new Color(0.9f, 0.9f, 1f); c.effect = CardDefinition.Effect.Pierce; c.value = 0.2f; c.maxStacks = 2; c.weight = 0.3f;
                }),
                LoadOrCreateCard("EarthTurret", c =>
                {
                    c.nameKey = "card.turret.name"; c.descKey = "card.turret.desc";
                    c.color = new Color(0.4f, 0.75f, 1f); c.effect = CardDefinition.Effect.EarthTurret; c.value = 2f; c.maxStacks = 2; c.weight = 0.25f;
                }),
            };
            AssetDatabase.SaveAssets();
            return list;
        }

        private static CardDefinition LoadOrCreateCard(string name, System.Action<CardDefinition> init)
        {
            string path = CardDataFolder + "/" + name + ".asset";
            var card = AssetDatabase.LoadAssetAtPath<CardDefinition>(path);
            if (card != null) return card;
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
            if (config != null) return config;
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
