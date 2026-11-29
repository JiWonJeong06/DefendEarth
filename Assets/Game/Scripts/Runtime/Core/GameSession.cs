using System;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 한 판의 상태. 지구 체력이 0이 되거나 일시정지에서 '나가기'를 누르면 판이 끝난다(시간 제한 없음).
    /// 끝나면 점수·최고 기록·골드·플레이 경험치를 저장하고 결과 씬으로 넘어간다.
    /// </summary>
    [DefaultExecutionOrder(-800)]
    public sealed class GameSession : MonoBehaviour
    {
        public enum State { Playing, GameOver }

        public static GameSession Instance { get; private set; }

        [SerializeField] private Earth earth;

        public State Current { get; private set; } = State.Playing;
        public bool IsPlaying => Current == State.Playing;
        /// <summary>이번 판에서 버틴 시간(초).</summary>
        public float Elapsed { get; private set; }
        public Earth Earth => earth;
        public RunStats Stats { get; } = new RunStats();

        /// <summary>판이 끝남(골드 정산 전). 날아가던 동전 등을 여기서 마무리한다.</summary>
        public event Action GameOver;
        /// <summary>정산·저장까지 끝남.</summary>
        public event Action<RunResult> Finished;

        private int pauseCount;
        private float hitStopUntil;   // 실제 시간(초)
        private const float HitStopScale = 0.02f; // 0이면 입력이 막히므로 거의 0
        private float resultAt = -1f;

        /// <summary>잠깐 멈춤 중인지(레벨업 카드 고르기, 일시정지 창). 판은 계속 진행 중이다.</summary>
        public bool IsPaused => pauseCount > 0;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Combo.Reset(); // 라운드마다 콤보는 0부터
        }

        private void Start()
        {
            StarField.Create(transform, 40); // 반짝이는 별 배경
            // 콤보·점수 등 HUD는 Canvas 프리팹 Game_HUD(GameHud, 11/29 4-1)
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (earth != null) earth.Died += OnEarthDied;
        }

        private void OnDisable()
        {
            if (earth != null) earth.Died -= OnEarthDied;
        }

        /// <summary>역경직: 맞는 순간 아주 잠깐 시간을 거의 멈춘다. 여러 번 불리면 더 긴 쪽으로.</summary>
        public void HitStop(float seconds)
        {
            if (!IsPlaying || IsPaused || seconds <= 0f) return;
            hitStopUntil = Mathf.Max(hitStopUntil, Time.unscaledTime + seconds);
            Time.timeScale = HitStopScale;
        }

        private void Update()
        {
            if (hitStopUntil > 0f && Time.unscaledTime >= hitStopUntil)
            {
                hitStopUntil = 0f;
                if (IsPlaying && pauseCount == 0) Time.timeScale = 1f;
            }
            if (resultAt >= 0f && Time.unscaledTime >= resultAt)
            {
                resultAt = -1f;
                SceneFlow.GoResult();
                return;
            }
            if (!IsPlaying) return;
            Elapsed += Time.deltaTime;
        }

        private void OnEarthDied() => End(false, PlayArea.Config.gameOverDelay);

        /// <summary>일시정지의 '나가기': 지금까지 기록을 그대로 인정하고 결과로. 튜토리얼이면 건너뛰기와 같게(끝낸 것으로 치고 로비, 11/29).</summary>
        public void Quit()
        {
            if (SceneFlow.IsTutorial) { FinishTutorial(true); return; }
            End(true, 0f);
        }

        /// <summary>설정의 "튜토리얼 하기"(게임 중): 지금 판을 나가기처럼 저장하고 튜토리얼을 새로 시작.</summary>
        public void LeaveForTutorial()
        {
            if (IsPlaying)
            {
                Current = State.GameOver;
                Time.timeScale = 0f;
                GameOver?.Invoke(); // 날아가던 동전 정산
                if (SceneFlow.IsTutorial)
                {
                    SaveSystem.Data.gold += Stats.TotalGold;
                    SaveSystem.Data.playSeconds += Elapsed;
                    SaveSystem.Save();
                }
                else FinalizeRun(true);
            }
            SceneFlow.StartTutorial();
        }

        /// <summary>
        /// 튜토리얼 끝(다 봤거나 건너뜀 = completed, 중간에 나감 = false). 점수·순위는 남기지 않고
        /// 얻은 골드만 저장한 뒤 로비로 간다. completed면 다음부터 튜토리얼이 나오지 않는다.
        /// </summary>
        public void FinishTutorial(bool completed)
        {
            if (!IsPlaying) return;
            Current = State.GameOver;
            Time.timeScale = 0f;
            GameOver?.Invoke(); // 날아가던 동전 정산
            var save = SaveSystem.Data;
            save.gold += Stats.TotalGold;
            save.playSeconds += Elapsed;
            if (completed) save.tutorialDone = true;
            SaveSystem.Save();
            SceneFlow.GoLobby();
        }

        /// <summary>라운드를 깼다(마지막 보스 뒤 보너스 타임까지 끝남).</summary>
        public void ClearRound() => End(false, PlayArea.Config.gameOverDelay, true);

        private void End(bool quit, float delay, bool cleared = false)
        {
            if (!IsPlaying) return;
            Current = State.GameOver;
            Time.timeScale = 0f;
            if (cleared) Sound.Play(Sfx.LevelUp);
            else if (!quit) Sound.Play(Sfx.GameOver);
            GameOver?.Invoke();
            var result = FinalizeRun(quit, cleared);
            SceneFlow.LastResult = result;
            SceneFlow.HasResult = true;
            Finished?.Invoke(result);
            resultAt = Time.unscaledTime + delay;
        }

        /// <summary>최고 기록·골드·플레이 경험치·순위표를 기기에 저장한다. 판에서 져도(나가도) 유지.</summary>
        private RunResult FinalizeRun(bool quit, bool cleared = false)
        {
            var save = SaveSystem.Data;
            var before = Account.FromTotal(save.accountXp);
            int xpGained = Account.XpForRun(Stats.Kills, Stats.Wave, Elapsed);

            var r = new RunResult
            {
                quit = quit,
                score = Stats.Score,
                wave = Stats.Wave,
                seconds = Elapsed,
                kills = Stats.Kills,
                meteorGold = Stats.MeteorGold,
                stageGold = Stats.StageGold,
                totalGold = Stats.TotalGold,
                newBest = Stats.Score > save.bestScore,
                xpGained = xpGained,
                levelBefore = before.level,
                cleared = cleared,
                round = SceneFlow.Round,
                maxCombo = Combo.Best,
            };
            r.newBestCombo = Combo.Best > save.bestCombo;
            if (r.newBestCombo) save.bestCombo = Combo.Best;
            // 깨기 보상: 처음 깨면 크게(다음 라운드가 열림), 다시 깨면 조금
            int round = Mathf.Clamp(SceneFlow.Round, 0, Stages.TotalRounds - 1);
            if (cleared)
            {
                r.firstClear = !Stages.IsCleared(round);
                r.clearGold = r.firstClear ? Stages.FirstClearGold(round) : Stages.ReplayGold(round);
                save.gold += r.clearGold;
                if (r.firstClear) save.roundsCleared = Mathf.Max(save.roundsCleared, round + 1);
            }
            while (save.roundBest.Count < Stages.TotalRounds) save.roundBest.Add(0);
            r.newBest = Stats.Score > save.roundBest[round];
            if (r.newBest) save.roundBest[round] = Stats.Score;
            save.playSeconds += Elapsed;
            if (Stats.Score > save.bestScore) save.bestScore = Stats.Score;
            if (Stats.Wave > save.bestWave) save.bestWave = Stats.Wave;
            save.gold += Stats.TotalGold;
            save.totalRuns++;
            save.accountXp += xpGained;
            if (Stats.Score > 0) r.rank = SaveSystem.AddRoundScore(round, Stats.Score, Stats.Wave);
            SaveSystem.Save();

            var after = Account.FromTotal(save.accountXp);
            r.bestScore = save.roundBest[round];
            r.walletGold = save.gold;
            r.levelAfter = after.level;
            r.xpAfter = after.xp;
            r.xpNeedAfter = after.need;
            return r;
        }

        /// <summary>게임을 멈춘다. 여러 곳에서 불러도 모두 Resume해야 다시 움직인다.</summary>
        public void Pause()
        {
            pauseCount++;
            hitStopUntil = 0f;
            Time.timeScale = 0f;
        }

        public void Resume()
        {
            pauseCount = Mathf.Max(0, pauseCount - 1);
            if (pauseCount == 0 && IsPlaying) Time.timeScale = 1f;
        }

        /// <summary>같은 판을 처음부터(로딩 화면을 거쳐).</summary>
        public void Restart() => SceneFlow.StartGame();
    }
}
