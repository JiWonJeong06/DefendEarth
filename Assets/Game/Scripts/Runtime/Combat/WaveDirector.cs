using System;
using System.Collections.Generic;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 한 라운드(한 판)의 흐름(11/28 스테이지 방식, 옛 무한 웨이브를 바꿈. 클래스 이름은 씬 연결 때문에 그대로).
    /// 라운드 1~4: [4분 버티기 → 보스] × 2. 라운드 5: 그 뒤에 진보스 1마리.
    /// - 버티기: 4분 동안 몬스터가 계속 나오고(뒤로 갈수록 빠르게), 끝나면 새 몬스터가 멈춘다. 화면의 몬스터가 다 없어지면 보스.
    ///   버티는 동안 25초마다 상점 우주선(열려 있는 동안 시계·게임이 멈춤). 마지막 20초는 러시.
    /// - 보스(스테이지마다 1·2·3·3마리 동시에)를 다 잡으면 보너스 타임(운석 비) → 상점 우주선 → 다음.
    ///   마지막 보스 뒤에는 보너스 타임 → 라운드 깸.
    /// 튜토리얼은 Scripted로 직접 보스·상점만 부른다.
    /// </summary>
    public sealed class WaveDirector : MonoBehaviour
    {
        private enum Phase { Intro, Survive, SurviveClear, BossWarning, Boss, BonusRain, Shop, Cleared }
        private enum Segment { Survive, Boss, FinalBoss }

        [SerializeField] private MonsterSpawner spawner;
        [SerializeField] private WarningFlash warning;
        [SerializeField] private GoldDrops gold;
        [SerializeField] private UfoController ufo;
        [SerializeField] private LevelSystem levels;

        /// <summary>지금 몇 번째 버티기인지(1부터). 점수 기록·경험치에 쓴다.</summary>
        public int Wave { get; private set; }
        /// <summary>이번 판의 보스 등장 횟수.</summary>
        public int BossRound { get; private set; }
        /// <summary>대표 보스(체력 바·튜토리얼). 여러 마리면 살아 있는 첫 보스.</summary>
        public Monster CurrentBoss
        {
            get
            {
                for (int i = 0; i < bosses.Count; i++) if (bosses[i] != null && bosses[i].IsAlive && bosses[i].IsBoss) return bosses[i];
                return null;
            }
        }
        /// <summary>살아 있는 보스들의 체력 합 / 최대 합(체력 바).</summary>
        public int BossHpTotal { get; private set; }
        public int BossMaxHpTotal { get; private set; }

        /// <summary>true인 동안 시작하지 않는다.</summary>
        public bool HoldStart { get; set; }
        /// <summary>튜토리얼: 스스로 내보내지 않고, 보스 싸움(부하 부르기)만 돌린다.</summary>
        public bool Scripted { get; set; }
        public MonsterSpawner Spawner => spawner;
        /// <summary>지금 판의 WaveDirector(개발 키가 쓴다).</summary>
        public static WaveDirector Current { get; private set; }

        /// <summary>이번 판 라운드(0~19).</summary>
        public int RoundIndex { get; private set; }
        /// <summary>버티기 남은 시간(초). 버티기가 아닐 때는 0.</summary>
        public float SurviveSecondsLeft => phase == Phase.Survive || (phase == Phase.Shop && resumeSurvive) ? Mathf.Max(0f, surviveLeft) : 0f;
        public bool InSurvive => phase == Phase.Survive || (phase == Phase.Shop && resumeSurvive);
        public bool InBossFight => phase == Phase.Boss || phase == Phase.BossWarning;

        /// <summary>새 버티기 시작(몇 번째).</summary>
        public event Action<int> WaveStarted;
        /// <summary>보스 등장(대표 보스, 회차).</summary>
        public event Action<Monster, int> BossAppeared;
        /// <summary>보스 싸움 끝(다 잡았는지).</summary>
        public event Action<bool> BossEnded;
        /// <summary>보스를 잡은 뒤 보너스 타임 시작.</summary>
        public event Action BonusStarted;
        /// <summary>상점 우주선이 떠났다(튜토리얼이 듣는다).</summary>
        public event Action ShopEnded;
        /// <summary>라운드를 깼다.</summary>
        public event Action RoundCleared;

        private readonly List<Segment> segments = new List<Segment>();
        private readonly List<Monster> bosses = new List<Monster>();
        private readonly HashSet<Monster> splitChildren = new HashSet<Monster>(); // 분열로 생긴 작은 보스(보상은 조금만)
        private int segmentIndex = -1;
        private Phase phase;
        private float phaseTimer;
        private float surviveLeft;
        private float nightAt = -1f; // 밤 이벤트가 시작될 버티기 경과 시간(초). -1이면 없음
        private float surviveElapsed;
        private float spawnTimer;
        private float shopTimer;
        private bool resumeSurvive;      // 상점이 끝나면 버티기로 돌아감
        private bool rushWarned;
        private float summonTimer;
        private float meteorTimer;
        private float diamondTimer;
        private float dropsAtLastShop;
        private float bonusTimer;
        private float bonusGoldTimer;
        private float bonusGemTimer;
        private bool bossKilledAll;
        private UIShopPanel shop;

        private GameConfig Config => PlayArea.Config;
        private int Stage => Stages.StageOf(RoundIndex);

        private void OnEnable()
        {
            Monster.Killed += OnMonsterKilled;
            Monster.BossChildSpawned += AddBoss; // 분열 보스의 새끼도 보스로 센다
        }

        private void OnDisable()
        {
            Monster.Killed -= OnMonsterKilled;
            Monster.BossChildSpawned -= AddBoss;
        }

        private void Start()
        {
            Current = this;
            RoundIndex = Mathf.Clamp(SceneFlow.Round, 0, Stages.TotalRounds - 1);
            segments.Clear();
            segments.Add(Segment.Survive);
            segments.Add(Segment.Boss);
            segments.Add(Segment.Survive);
            segments.Add(Segment.Boss);
            if (Stages.IsFinalRound(RoundIndex)) segments.Add(Segment.FinalBoss);

            phase = Phase.Intro;
            phaseTimer = 1f;
            meteorTimer = NextMeteorDelay();
            diamondTimer = NextDiamondDelay();
            shop = UIPanel.Find<UIShopPanel>(); // Canvas 프리팹 Shop_UI(11/29 4-2)
            if (shop != null) shop.levels = levels;
            else Debug.LogError("[Bouncy UFO] Shop_UI가 장면에 없어요. 메뉴 Bouncy UFO > UI 공사 > 4-2를 눌러 주세요.");
        }

        private void Update()
        {
            var session = GameSession.Instance;
            if (session == null || !session.IsPlaying) return;
            float dt = Time.deltaTime;

            if (Scripted)
            {
                if (phase == Phase.Boss) UpdateBoss(dt);
                return;
            }
            if (HoldStart && segmentIndex < 0) return;

            switch (phase)
            {
                case Phase.Intro:
                    phaseTimer -= dt;
                    if (phaseTimer <= 0f) NextSegment();
                    break;
                case Phase.Survive:
                    UpdateMeteors(dt);
                    UpdateSurvive(dt);
                    break;
                case Phase.SurviveClear:
                    UpdateMeteors(dt);
                    if (!AnyMonsterLeft(false)) NextSegment();
                    break;
                case Phase.BossWarning:
                    phaseTimer -= dt;
                    if (phaseTimer <= 0f) SpawnBosses(segments[segmentIndex] == Segment.FinalBoss);
                    break;
                case Phase.Boss:
                    UpdateMeteors(dt);
                    UpdateBoss(dt);
                    break;
                case Phase.BonusRain:
                    UpdateBonus(dt);
                    break;
            }
        }

        // ---------------- 진행 ----------------

        private void NextSegment()
        {
            segmentIndex++;
            if (segmentIndex >= segments.Count)
            {
                phase = Phase.Cleared;
                RoundCleared?.Invoke();
                GameSession.Instance?.ClearRound();
                return;
            }
            switch (segments[segmentIndex])
            {
                case Segment.Survive:
                    Wave++;
                    if (GameSession.Instance != null) GameSession.Instance.Stats.Wave = Wave;
                    RunAugments.RefillShields(); // 증강 '지구 방패'는 버티기마다 다시 채움
                    phase = Phase.Survive;
                    surviveLeft = Config.surviveSeconds;
                    surviveElapsed = 0f;
                    spawnTimer = 0.5f;
                    shopTimer = Config.shopInterval;
                    rushWarned = false;
                    // 밤 이벤트(11/29): 4스테이지 버티기마다 1번, 1분~2분 30초 사이 아무 때나
                    nightAt = Stage >= 3 && !Scripted ? UnityEngine.Random.Range(60f, 150f) : -1f;
                    WaveStarted?.Invoke(Wave);
                    break;
                default:
                    phase = Phase.BossWarning;
                    phaseTimer = Config.bossWarning;
                    if (warning != null) warning.Show(WarningFlash.Kind.Boss, Config.bossWarning);
                    break;
            }
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        /// <summary>개발 키 F3: 버티기 남은 시간을 3초로. 버티기 중이 아니면 false.</summary>
        public bool DevSkipSurvive()
        {
            if (!InSurvive || surviveLeft <= 3f) return false;
            surviveLeft = 3f;
            rushWarned = true; // 러시 경고는 건너뜀
            return true;
        }

        private bool IsLastSegment => segmentIndex >= segments.Count - 1;

        private void UpdateSurvive(float dt)
        {
            surviveLeft -= dt;
            surviveElapsed += dt;
            float t = Mathf.Clamp01(surviveElapsed / Mathf.Max(1f, Config.surviveSeconds));
            bool rush = surviveLeft <= Config.rushDuration;

            if (!rushWarned && surviveLeft <= Config.rushDuration + Config.rushWarning)
            {
                rushWarned = true;
                if (warning != null) warning.Show(WarningFlash.Kind.Rush, Config.rushWarning);
            }

            if (nightAt >= 0f && surviveElapsed >= nightAt)
            {
                nightAt = -1f;
                if (NightEvent.Current != null) NightEvent.Current.Begin();
            }

            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                float hp = Stages.MonsterHp(RoundIndex); // 11/29: 버티기 중 체력 증가 없음(기본 체력 그대로)
                float speed = Stages.MonsterSpeed(RoundIndex);
                int tier = Stages.MonsterTier(RoundIndex) + (t > 0.5f ? 1 : 0);
                if (spawner.TrySpawnGroup(spawner.PickMonster(tier, NightEvent.IsNight), hp, speed)) // 밤에는 고고만
                {
                    float interval = Mathf.Lerp(Config.spawnIntervalStart, Config.spawnIntervalEnd, t) * (1f - 0.08f * Stage);
                    if (rush) interval = Config.rushInterval;
                    spawnTimer = interval;
                }
                else spawnTimer = 0.15f; // 자리가 없으면 잠깐 뒤 다시
            }

            if (surviveLeft <= 0f)
            {
                phase = Phase.SurviveClear; // 새 몬스터 없음 → 다 없어지면 보스
                return;
            }

            // 25초마다 상점 우주선(마지막 러시 때는 안 옴)
            shopTimer -= dt;
            if (shopTimer <= 0f && !rush)
            {
                resumeSurvive = true;
                OpenShop();
            }
        }

        private void OpenShop()
        {
            TopUpDiamonds();
            StartShop(false, () =>
            {
                if (resumeSurvive)
                {
                    resumeSurvive = false;
                    phase = Phase.Survive;
                    shopTimer = Config.shopInterval;
                }
                else NextSegment();
            });
        }

        private static bool AnyMonsterLeft(bool includeMeteors)
        {
            var active = MonsterRegistry.Active;
            for (int i = 0; i < active.Count; i++)
                if (active[i].IsAlive && (includeMeteors || active[i].Kind != MonsterDefinition.Kind.Meteor)) return true;
            return false;
        }

        /// <summary>상점 우주선을 부른다. 떠나면 done(튜토리얼은 시간 제한 없음).</summary>
        public void StartShop(bool tutorial, Action done)
        {
            phase = Phase.Shop;
            ShopShip.Spawn(transform, ufo, shop, tutorial, () =>
            {
                ShopEnded?.Invoke();
                done?.Invoke();
            });
        }

        // ---------------- 보스 ----------------

        private MonsterDefinition BossDef(bool final)
        {
            var a = GameAssets.Instance;
            var list = final ? a.finalBosses : a.stageBosses;
            int s = Stage;
            if (list != null && s < list.Length && list[s] != null && list[s].sprite != null) return list[s];
            return a.boss;
        }

        private void SpawnBosses(bool final)
        {
            var def = BossDef(final);
            if (def == null) { NextSegment(); return; }
            int count = final ? 1 : Stages.BossCount(RoundIndex);
            // 11/29: 보스 체력 = 맞혀야 하는 수(15~20방, Stages.BossHits). 데이터의 maxHp에 곱할 배율로 바꿔 넘긴다
            float hp = Stages.BossHits(RoundIndex, final) / (float)Mathf.Max(1, def.maxHp);
            bosses.Clear();
            BossRound++;
            float radius = Config.PixelsToUnits(def.hitRadiusPx) * def.scale;
            float gap = Config.PixelsToUnits(52f);
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * 0.5f) * gap;
                var b = spawner.SpawnAt(def, new Vector2(PlayArea.ClampX(x, radius), PlayArea.Top + radius + i * Config.PixelsToUnits(10f)), hp, 1f);
                if (b != null) bosses.Add(b);
            }
            phase = Phase.Boss;
            summonTimer = Config.bossSummonInterval * 0.5f;
            bossKilledAll = true;
            RecountBossHp();
            BossAppeared?.Invoke(CurrentBoss, BossRound);
        }

        /// <summary>튜토리얼: 보스 한 마리를 바로 내보낸다(체력 바·부하 부르기·처치 보상 포함).</summary>
        public Monster StartBoss(float hpMultiplier)
        {
            var def = GameAssets.Instance.boss;
            if (def == null) return null;
            BossRound++;
            bosses.Clear();
            float radius = Config.PixelsToUnits(def.hitRadiusPx) * def.scale;
            var b = spawner.SpawnAt(def, new Vector2(0f, PlayArea.Top + radius), hpMultiplier, 1f);
            if (b != null) bosses.Add(b);
            phase = Phase.Boss;
            summonTimer = Config.bossSummonInterval * 0.5f;
            bossKilledAll = true;
            RecountBossHp();
            BossAppeared?.Invoke(b, BossRound);
            return b;
        }

        /// <summary>보스가 싸움 중에 새 보스를 만들면(분열 등) 같이 센다.</summary>
        public void AddBoss(Monster m)
        {
            if (m == null || bosses.Contains(m)) return;
            bosses.Add(m);
            splitChildren.Add(m);
        }

        private void RecountBossHp()
        {
            int hp = 0, max = 0;
            foreach (var b in bosses)
            {
                if (b == null) continue;
                max += Mathf.CeilToInt(b.MaxHp);
                if (b.IsAlive && b.IsBoss) hp += Mathf.CeilToInt(Mathf.Max(0f, b.Hp));
            }
            BossHpTotal = hp;
            BossMaxHpTotal = max;
        }

        private void UpdateBoss(float dt)
        {
            RecountBossHp();
            if (CurrentBoss == null)
            {
                EndBoss(bossKilledAll);
                return;
            }
            summonTimer -= dt;
            if (summonTimer <= 0f)
            {
                // 보스가 부하를 부른다(가장 약한 일반 몬스터 = 목록 첫 번째)
                var minion = GameAssets.Instance.monsters != null && GameAssets.Instance.monsters.Length > 0 ? GameAssets.Instance.monsters[0] : null;
                summonTimer = spawner.TrySpawnGroup(minion, Stages.MonsterHp(RoundIndex), Stages.MonsterSpeed(RoundIndex)) ? Config.bossSummonInterval : 0.3f;
            }
        }

        private void EndBoss(bool killed)
        {
            if (phase != Phase.Boss) return;
            bosses.Clear();
            splitChildren.Clear();
            BossEnded?.Invoke(killed);
            if (Scripted) { phase = Phase.Intro; return; }
            // 보스 뒤에는 반드시 보너스 타임 → (마지막이 아니면) 상점 → 다음
            phase = Phase.BonusRain;
            bonusTimer = Config.bonusRainSeconds;
            bonusGoldTimer = 0.3f;
            bonusGemTimer = 0.8f;
            BonusStarted?.Invoke();
        }

        private void OnMonsterKilled(Monster m)
        {
            var stats = GameSession.Instance != null ? GameSession.Instance.Stats : null;
            // 점수는 콤보로 정한다(09 문서 4절, 확정 아님 → 식은 ScoreRules 한곳). 콤보는 Monster가 이미 +1 했다
            if (stats != null)
            {
                if (m.Kind == MonsterDefinition.Kind.Meteor) { int s = ScoreRules.Meteor(); if (s > 0) stats.AddScore(s); }
                else stats.AddKill(m.IsBoss, ScoreRules.Kill(m.IsBoss));
            }

            if (m.IsBoss && splitChildren.Remove(m))
            {
                // 분열 조각: 골드만 조금(보스 보상을 여러 번 받지 않게)
                if (gold != null) gold.Burst(m.transform.position, Config.bossRewardBase / 4, GoldDrops.Source.Stage);
            }
            else if (m.IsBoss && bosses.Contains(m))
            {
                // 보스 보상: 스테이지·회차가 오를수록 커진다
                int reward = Config.bossRewardBase + Config.bossRewardStep * (BossRound - 1 + Stage * 2);
                if (gold != null)
                {
                    gold.Burst(m.transform.position, reward, GoldDrops.Source.Stage);
                    gold.Burst(m.transform.position, Config.bossDiamonds + Stage, GoldDrops.Source.Diamond);
                }
                Sound.Play(Sfx.BossDown);
            }
        }

        // ---------------- 보너스 타임·운석 ----------------

        private void UpdateBonus(float dt)
        {
            if (bonusTimer > 0f)
            {
                bonusTimer -= dt;
                var a = GameAssets.Instance;
                bonusGoldTimer -= dt;
                if (bonusGoldTimer <= 0f && a.meteor != null)
                    bonusGoldTimer = spawner.TrySpawnGroup(a.meteor, 1f, 1.3f) ? Config.bonusGoldInterval : 0.1f;
                bonusGemTimer -= dt;
                if (bonusGemTimer <= 0f && a.diamondMeteor != null)
                    bonusGemTimer = spawner.TrySpawnGroup(a.diamondMeteor, 1f, 1.3f) ? Config.bonusDiamondInterval : 0.1f;
                return;
            }
            // 쏟아진 운석·남은 부하까지 다 없어지면 다음으로
            if (AnyMonsterLeft(true)) return;
            if (IsLastSegment) { NextSegment(); return; } // 마지막 보스 뒤: 라운드 깸
            resumeSurvive = false;
            OpenShop();
        }

        private void UpdateMeteors(float dt)
        {
            var def = GameAssets.Instance.meteor;
            if (def != null)
            {
                meteorTimer -= dt;
                if (meteorTimer <= 0f) meteorTimer = spawner.TrySpawnGroup(def, 1f, 1f) ? NextMeteorDelay() : 0.3f;
            }

            // 다이아 운석(상점 재화)
            var gem = GameAssets.Instance.diamondMeteor;
            if (gem == null) return;
            diamondTimer -= dt;
            if (diamondTimer > 0f) return;
            diamondTimer = spawner.TrySpawnGroup(gem, 1f, 1f) ? NextDiamondDelay() : 0.3f;
        }

        /// <summary>
        /// 상점마다 최소 다이아(11/28): 지난 상점 뒤로 나온 다이아(조각은 1/5)가 shopMinDiamonds + 스테이지보다 적으면
        /// 상점 우주선이 오기 전에 화면 위에서 모자란 만큼 떨어진다.
        /// </summary>
        private void TopUpDiamonds()
        {
            if (gold == null || Scripted) return;
            int target = Config.shopMinDiamonds + Stage;
            float got = gold.DiamondsDropped - dropsAtLastShop;
            int missing = Mathf.CeilToInt(target - got - 0.001f);
            if (missing > 0) gold.Burst(new Vector2(0f, PlayArea.Top - Config.PixelsToUnits(40f)), missing, GoldDrops.Source.Diamond);
            dropsAtLastShop = gold.DiamondsDropped;
        }

        private float NextDiamondDelay() => UnityEngine.Random.Range(Config.diamondMeteorIntervalRange.x, Config.diamondMeteorIntervalRange.y);

        private float NextMeteorDelay() => UnityEngine.Random.Range(Config.meteorIntervalRange.x, Config.meteorIntervalRange.y);
    }
}
