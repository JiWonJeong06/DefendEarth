using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 밸런싱 수치를 한곳에 모은 데이터. 코드에 숫자를 박지 않고 여기서 조정한다.
    /// 거리·크기는 "기준 픽셀"(플레이 영역 180×320 기준) 또는 "플레이 영역 너비 비율"로 적는다.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Bouncy UFO/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("플레이 영역 (모든 기기에서 동일)")]
        [Tooltip("플레이 영역 크기(기준 픽셀). 9:16")]
        public Vector2Int playAreaPixels = new Vector2Int(180, 320);
        [Tooltip("모든 스프라이트의 Pixels Per Unit")]
        public int pixelsPerUnit = 16;

        [Header("UFO 위치·크기 (기준 픽셀)")]
        [Tooltip("플레이 영역 아래쪽 끝에서 UFO 중심까지 높이")]
        public float ufoHeightFromBottomPx = 56f;
        [Tooltip("UFO 몸체 반 너비. 화면 밖으로 나가지 않게 막는 데 쓴다")]
        public float ufoHalfWidthPx = 15f; // 11/29: 48칸 그림 × 0.8배
        [Tooltip("게임 안 UFO 그림 크기 배율(11/29 사용자 결정 0.8배: 정수가 아니라 도트가 살짝 고르지 않을 수 있음). 장면을 다시 만들 때 적용")]
        public float ufoVisualScale = 0.8f;

        [Header("조준·돌진(새총): 꾹 누른 채 뒤로 당긴 반대쪽으로 조준, 떼면 돌진. 게이지 없음")]
        [Tooltip("이만큼(기준 픽셀)보다 덜 당기고 떼면 돌진하지 않는다(취소)")]
        public float slingMinPullPx = 6f;
        [Tooltip("돌진 출발 속도(기준 픽셀/초). 클수록 멀리 날아간다. 로비 강화·카드로 배율이 붙는다")]
        public float dashSpeedPx = 460f;
        [Tooltip("중력(기준 픽셀/초²). 클수록 빨리 떨어진다")]
        public float dashGravityPx = 750f;
        [Tooltip("조준 각도의 최저치(수평에서 위로, 도). 이보다 아래로는 조준할 수 없다")]
        [Range(0f, 60f)] public float aimMinElevationDeg = 12f;
        [Tooltip("공중에서 손을 떼면 이 시간(초) 안에 착지할 때 바로 돌진")]
        public float dashBufferTime = 0.2f;
        [Tooltip("벽·천장에 부딪히면 남는 속도 비율")]
        [Range(0f, 1f)] public float wallBounce = 0.6f;
        [Tooltip("당기고 있는 동안 움츠리는 정도(모으는 느낌)")]
        public float squashOnCharge = 0.25f;
        [Tooltip("조준 점선 점 개수 / 점 사이 시간(초)")]
        public int aimDots = 12;
        public float aimDotStep = 0.04f;

        [Header("몸통 박치기")]
        [Tooltip("UFO 몸통 판정 반지름(기준 픽셀). 그림보다 살짝 크게")]
        public float ufoBodyRadiusPx = 11f; // 11/29: 48칸 그림 × 0.8배(약 30×22)
        [Tooltip("돌진 피해(카드 '돌진 힘'으로 늘어남)")]
        public int dashDamage = 1;
        [Tooltip("튕겨 나가는 몬스터 속도(기준 픽셀/초)")]
        public float knockSpeedPx = 380f;
        [Tooltip("튕겨 나간 몬스터가 느려지는 정도(초당 감속 비율)")]
        public float knockDrag = 2.2f;
        [Tooltip("이 속도(기준 픽셀/초) 아래로 느려지면 다시 내려오기 시작")]
        public float knockStopSpeedPx = 40f;
        [Tooltip("튕겨 나간 몬스터가 다른 몬스터와 부딪힐 때 주는 기본 피해(연쇄)")]
        public int chainDamage = 1;
        [Tooltip("연쇄가 이어지는 최대 단계(1이면 튕긴 몬스터가 한 번만 다른 몬스터를 침)")]
        public int chainMaxDepth = 2;
        [Tooltip("연쇄로 맞은 몬스터가 받는 튕김 비율")]
        [Range(0f, 1f)] public float chainKnockRatio = 0.6f;

        [Header("이동·자동 발사 (11/29: 박치기 대신 좌우 버튼 + 자동 발사)")]
        [Tooltip("좌우 이동 속도(플레이 영역 너비/초). UFO·직업 배율이 곱해진다")]
        public float moveSpeed = 0.55f;
        [Tooltip("이동을 시작·멈출 때 속도가 바뀌는 시간(초). 짧을수록 딱딱")]
        public float moveAccelTime = 0.07f;
        [Tooltip("움직일 때 통통 튀는 한 번의 시간(초)")]
        public float hopPeriod = 0.26f;
        [Tooltip("움직일 때 통통 튀는 높이(기준 픽셀)")]
        public float hopHeightPx = 3f;
        [Tooltip("이동을 시작·멈출 때 출렁이는 정도")]
        public float squashOnMove = 0.18f;
        [Tooltip("총알이 나가는 높이(UFO 가운데에서 위로, 기준 픽셀)")]
        public float muzzleHeightPx = 10f; // 11/29: 48칸 그림 × 0.8배의 돔 꼭대기 근처
        [Tooltip("총알 속도(기준 픽셀/초)")]
        public float bulletSpeedPx = 300f;
        [Tooltip("기본 총알 그림 크기(기준 픽셀, 너비·높이). 증강 '탄 크기'로 커진다")]
        public Vector2 bulletSizePx = new Vector2(4f, 8f);
        [Tooltip("총알 판정 반지름(기준 픽셀). 그림보다 살짝 크게")]
        public float bulletHitRadiusPx = 4f;
        [Tooltip("총알에 맞은 몬스터가 위로 밀리는 거리(기준 픽셀). 박치기 때보다 아주 조금")]
        public float bulletPushPx = 5f; // 11/29: 더 확실히 밀리게(2 → 5)
        [Tooltip("부채꼴 탄의 갈래 사이 각도(도)")]
        public float spreadAngleDeg = 14f;
        [Tooltip("UFO 아래 장전 바 너비(기준 픽셀)")]
        public float reloadBarWidthPx = 16f;

        [Header("통통 연출 (스쿼시·스트레치)")]
        [Tooltip("스프링 세기. 클수록 빨리 원래 모양으로 돌아온다")]
        public float squashStiffness = 260f;
        [Tooltip("스프링 감쇠. 작을수록 더 출렁인다")]
        public float squashDamping = 12f;
        [Tooltip("돌진할 때 늘어나는 정도")]
        public float squashOnDash = 0.3f;
        [Tooltip("착지할 때 납작하게 눌리는 정도")]
        public float squashOnLand = 0.3f;
        [Tooltip("몬스터를 들이받을 때 출렁이는 정도")]
        public float squashOnHit = 0.15f;

        [Header("지구")]
        public int earthMaxHp = 100;
        [Tooltip("지구 반지름(기준 픽셀). 화면보다 커서 윗부분만 보인다. 몬스터가 이 표면에 닿으면 지구 피해")]
        public float earthRadiusPx = 150f;
        [Tooltip("화면 아래 끝에서 지구 꼭대기까지 높이(기준 픽셀)")]
        public float earthVisiblePx = 44f;
        [Tooltip("지구가 한 바퀴 도는 시간(초)")]
        public float earthSpinSeconds = 90f;

        [Header("스테이지 라운드 (11/28)")]
        [Tooltip("버티기 한 번의 길이(초). 4분")]
        public float surviveSeconds = 240f;
        [Tooltip("버티기 중 상점 우주선 간격(초)")]
        public float shopInterval = 25f;
        [Tooltip("버티기 처음 몬스터 간격(초)")]
        public float spawnIntervalStart = 2.2f;
        [Tooltip("버티기 끝 무렵 몬스터 간격(초)")]
        public float spawnIntervalEnd = 1.1f;
        [Tooltip("(11/29부터 안 씀: 몬스터 체력은 기본 그대로) 버티기 동안 몬스터 체력이 늘어나는 정도")]
        public float surviveHpGrowth = 0.6f;
        [Tooltip("상점마다 최소로 나오는 다이아(+ 스테이지 번호). 모자라면 상점 전에 채워 준다")]
        public int shopMinDiamonds = 5;

        [Header("(옛 무한 웨이브, 안 씀)")]
        [Tooltip("웨이브 하나의 길이(초)")]
        public float waveDuration = 18f;
        [Tooltip("웨이브 사이 쉬는 시간(초)")]
        public float waveBreak = 2.5f;
        [Tooltip("1웨이브에 나오는 몬스터 수")]
        public int groupsPerWaveBase = 5;
        [Tooltip("웨이브마다 늘어나는 몬스터 수")]
        public float groupsPerWaveStep = 1f;
        [Tooltip("웨이브마다 몬스터 체력 증가(0.1 = +10%씩)")]
        public float hpGrowthPerWave = 0.1f;
        [Tooltip("웨이브마다 몬스터 속도 증가(0.03 = +3%씩)")]
        public float speedGrowthPerWave = 0.03f;
        [Tooltip("초반 웨이브 속도 배율(1웨이브, 2웨이브…). 그 뒤로는 1부터 웨이브마다 증가. 처음 하는 사람이 막히지 않게")]
        public float[] earlyWaveSpeed = { 0.75f, 0.88f };
        [Tooltip("몬스터 속도 배율 최대치")]
        public float speedMaxMultiplier = 1.6f;
        [Tooltip("플레이 영역 좌우 끝에서 이만큼(기준 픽셀) 안쪽에서 나온다")]
        public float spawnSideMarginPx = 14f;

        [Header("러시 (가끔 한꺼번에 몰려옴)")]
        [Tooltip("몇 웨이브마다 러시가 있는지 (보스 웨이브는 제외)")]
        public int rushEveryWaves = 3;
        [Tooltip("러시 길이(초). 웨이브 끝부분에 온다")]
        public float rushDuration = 20f; // 11/28: 버티기 마지막 20초가 러시
        [Tooltip("러시 중 몬스터 간격(초)")]
        public float rushInterval = 0.8f;
        [Tooltip("러시 전 경고 시간(초)")]
        public float rushWarning = 1.2f;

        [Header("보스")]
        [Tooltip("몇 웨이브마다 보스 웨이브인지 (4 = 4, 8, 12…웨이브)")]
        public int bossEveryWaves = 4;
        [Tooltip("보스 회차마다 체력 증가(0.6 = +60%씩)")]
        public float bossHpGrowth = 0.6f;
        [Tooltip("튜토리얼: 몬스터가 강조된 뒤(직접 잡을 때) 내려오는 속도 배율(느리게)")]
        public float tutorialMonsterSpeed = 1f; // 11/28: 너무 느리다는 의견으로 정상 속도
        [Tooltip("튜토리얼: UFO 몸통 판정 크기 배율(맞히기 쉽게)")]
        public float tutorialBodyScale = 1.3f;
        [Tooltip("튜토리얼: 총알 피해 + (잡기 쉽게)")]
        public int tutorialDamageBonus = 0;
        [Tooltip("튜토리얼 상점에서 최소한 가지고 있게 채워 주는 다이아(증강 하나는 살 수 있게)")]
        public int tutorialShopDiamonds = 5;
        [Tooltip("튜토리얼 보스 체력 배율(약하게)")]
        public float tutorialBossHpMultiplier = 0.3f;
        [Tooltip("보스 등장 전 경고 시간(초)")]
        public float bossWarning = 2f;
        [Tooltip("보스가 부하(떼거리형)를 부르는 간격(초)")]
        public float bossSummonInterval = 6f;
        [Tooltip("보스 처치 단계 보상 골드: 첫 회")]
        public int bossRewardBase = 50;
        [Tooltip("보스 회차마다 늘어나는 보상 골드")]
        public int bossRewardStep = 30;

        [Header("재화 운석")]
        [Tooltip("운석이 나오는 간격(초) 최소~최대 (보스 웨이브 포함)")]
        public Vector2 meteorIntervalRange = new Vector2(7f, 12f);
        [Tooltip("골드 동전이 UFO로 빨려 들어가기 시작하는 시간(초)")]
        public float coinMagnetDelay = 0.25f;
        [Tooltip("동전이 빨려 들어가는 최고 속도(플레이 영역 높이/초)")]
        public float coinMagnetSpeed = 1.6f;


        [Header("플레이어 계정 레벨 (플레이 경험치, 데모는 보여주기용)")]
        public float accountXpPerKill = 1f;
        public float accountXpPerWave = 5f;
        [Tooltip("버틴 1분당")]
        public float accountXpPerMinute = 10f;
        [Tooltip("레벨 1→2에 필요한 경험치")]
        public float accountXpBase = 60f;
        [Tooltip("레벨마다 더 필요한 경험치")]
        public float accountXpStep = 30f;

        [Header("다이아·상점 (11/27: 레벨업 대신 웨이브가 끝나면 상점 우주선)")]
        [Tooltip("다이아 운석이 나오는 간격(초) 최소~최대")]
        public Vector2 diamondMeteorIntervalRange = new Vector2(6f, 9f); // 11/28: 25초에 다이아 6~8개 목표
        [Tooltip("보스를 잡으면 주는 다이아")]
        public int bossDiamonds = 5;

        [Header("다이아 늘리기 (11/28)")]
        [Tooltip("일반 몬스터가 다이아 조각을 떨굴 확률(조각 5개 = 다이아 1개)")]
        public float shardChance = 0.45f;
        [Tooltip("웨이브마다 최소로 나오는 다이아(1웨이브). 모자라면 상점 우주선이 오기 전에 채워 준다")]
        public int waveDiamondsBase = 3;
        [Tooltip("몇 웨이브마다 최소 다이아 +1")]
        public int waveDiamondsStepEvery = 2;
        [Tooltip("다이아 운석이 몇 웨이브마다 다이아 +1")]
        public int diamondMeteorBonusEvery = 3;

        [Header("보스 뒤 보너스 타임 (11/28)")]
        [Tooltip("보스를 잡은 뒤 운석만 쏟아지는 시간(초)")]
        public float bonusRainSeconds = 8f;
        [Tooltip("골드 운석 간격(초)")]
        public float bonusGoldInterval = 0.45f;
        [Tooltip("다이아 운석 간격(초)")]
        public float bonusDiamondInterval = 1.4f;
        [Tooltip("상점 우주선이 내려오는 속도(기준 픽셀/초)")]
        public float shopShipDescendPx = 45f;
        [Tooltip("상점 우주선이 오른쪽으로 떠나는 속도(기준 픽셀/초)")]
        public float shopShipLeavePx = 80f;
        [Tooltip("새로고침 첫 가격(다이아). 누를 때마다 +1, 상점마다 다시 이 값부터")]
        public int shopRefreshBaseCost = 1;

        [Header("콤보 (11/29, 08 문서): 처치 +1, 지구에 닿으면 0")]
        [Tooltip("최대 콤보(기본 캐릭터). 증강·직업으로 늘어남(1월)")]
        public int comboMax = 30;
        [Tooltip("단계가 시작되는 콤보 수: 1단계 0, 2단계 10, 3단계 20, 4단계 30(최대가 30보다 클 때만)")]
        public int[] comboTierStarts = { 0, 10, 20, 30 };
        [Tooltip("단계 색: 하늘색 → 노란색 → 분홍색 → 보라색 (네온 빛·총알·콤보 숫자·충격파·처치 효과). 11/29: 확실히 구분되게 진하게")]
        public Color[] comboTierColors =
        {
            new Color(0.2f, 0.8f, 1f),
            new Color(1f, 0.85f, 0.1f),
            new Color(1f, 0.3f, 0.7f),
            new Color(0.65f, 0.4f, 1f),
        };
        [Tooltip("단계별 콤보 충격파 반지름(기준 픽셀). 1단계 0 = 없음")]
        public float[] comboShockRadiusPx = { 0f, 16f, 26f, 32f };
        [Tooltip("단계별 콤보 충격파 피해")]
        public float[] comboShockDamage = { 0f, 1f, 2f, 3f };
        [Tooltip("증강 '충격파' 1단계마다 콤보 충격파 반지름 +(시너지)")]
        public float comboShockAugmentRadiusPx = 4f;
        [Tooltip("증강 '충격파' 1단계마다 콤보 충격파 피해 +(시너지)")]
        public float comboShockAugmentDamage = 0.5f;

        [Header("점수 (09 문서 4절, 확정 아님): 처치 = 기본 × 단계 배율 + 콤보 수 × 콤보 비율, 보스 ×")]
        [Tooltip("처치 기본 점수")]
        public float scoreBase = 10f;
        [Tooltip("콤보 단계별 배율(1·2·3·4단계)")]
        public float[] scoreTierMultipliers = { 1f, 1.5f, 2f, 2.5f };
        [Tooltip("지금 콤보 수에 곱해서 더하는 비율(1 = 콤보 수 그대로 더함)")]
        public float scoreComboFactor = 1f;
        [Tooltip("보스 처치 점수 배율")]
        public float scoreBossMultiplier = 10f;
        [Tooltip("운석을 부술 때 점수. -1 = 몬스터 처치와 같은 점수(콤보 단계 배율 + 콤보 수, 11/29 사용자 결정), 0 = 없음")]
        public int scoreMeteor = -1;

        [Header("(옛 박치기 연쇄 보너스, 안 씀)")]
        [Tooltip("연쇄 한 단계마다 처치 점수 +비율(0.1 = +10%)")]
        public float chainScoreBonusPerStep = 0.1f;
        [Tooltip("처치 점수 보너스 최대(1 = +100%)")]
        public float chainScoreBonusMax = 1f;
        [Tooltip("이 연쇄 수부터 처치할 때마다 골드 동전")]
        public int chainGoldFrom = 3;
        [Tooltip("연쇄 골드 최대(한 마리당)")]
        public int chainGoldMax = 5;

        [Header("판 끝")]
        [Tooltip("지구가 함락된 뒤 결과 씬으로 넘어가기까지(초)")]
        public float gameOverDelay = 1.6f;

        [Header("판 안 성장 (경험치·레벨업)")]
        [Tooltip("레벨 1→2에 필요한 경험치")]
        public float xpBase = 6f;
        [Tooltip("레벨마다 더 필요한 경험치")]
        public float xpStep = 4f;
        [Tooltip("레벨이 높을수록 더 가파르게 (레벨-1)² × 이 값")]
        public float xpQuadratic = 0.3f;
        [Tooltip("카드 화면이 뜬 뒤 이 시간(초) 동안은 탭을 받지 않는다(이동하던 손가락으로 잘못 고르지 않게)")]
        public float cardInputDelay = 0.4f;
        [Tooltip("레벨업 때 UFO가 크게 통 튀는 정도")]
        public float squashOnLevelUp = 0.45f;

        [Header("몬스터 간격 (너무 밀집하지 않게)")]
        [Tooltip("몬스터끼리 가로 간격의 최소치(플레이 영역 너비 비율). 옛 '최소 점프 거리'와 같은 8%")]
        [Range(0.02f, 0.3f)] public float monsterMinGapFraction = 0.08f;
        [Tooltip("두 몬스터 판정이 닿지 않게 더 띄우는 여유(기준 픽셀)")]
        public float monsterExtraGapPx = 2f;
        [Tooltip("이 세로 거리(최소 간격 배율) 안에 있는 몬스터끼리만 가로 간격을 맞춘다")]
        public float monsterGapVerticalRange = 1.2f;
        [Tooltip("너무 가까우면 옆으로 벌어지는 속도(플레이 영역 너비/초)")]
        public float monsterSeparationSpeed = 0.35f;
        [Tooltip("새로 나올 때 이 높이(플레이 영역 높이 비율)까지의 몬스터와 겹치지 않는 자리를 찾는다")]
        [Range(0f, 1f)] public float spawnCheckBandFraction = 0.3f;

        // ---- 계산 값 ----
        /// <summary>두 몬스터 사이에 필요한 가로 간격(중심끼리, 유닛).</summary>
        public float MonsterGap(float radiusA, float radiusB)
        {
            return Mathf.Max(monsterMinGapFraction * PlayAreaSize.x, radiusA + radiusB + PixelsToUnits(monsterExtraGapPx));
        }

        public float PixelsToUnits(float px) => px / pixelsPerUnit;
        public Vector2 PlayAreaSize => new Vector2(playAreaPixels.x, playAreaPixels.y) / pixelsPerUnit;
    }
}
