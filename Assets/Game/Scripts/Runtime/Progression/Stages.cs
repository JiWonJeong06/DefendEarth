using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 스테이지 방식(11/28 사용자 결정): 스테이지 4개 × 라운드 5개 = 20라운드, 라운드 하나 = 한 판.
    /// 라운드 번호(index)는 0~19: 스테이지 = index / 5, 라운드 = index % 5 (둘 다 0부터).
    /// 라운드 1~4: 4분 버티기 → 보스 → 4분 → 보스. 라운드 5: 그 뒤에 진보스(항상 1마리).
    /// 보스 수(동시에): 1스테이지 1, 2스테이지 2, 3스테이지 3, 4스테이지 3(더 셈).
    /// </summary>
    public static class Stages
    {
        public const int StageCount = 4;
        public const int RoundsPerStage = 5;
        public const int TotalRounds = StageCount * RoundsPerStage;

        private static readonly int[] BossCounts = { 1, 2, 3, 3 };

        public static int StageOf(int index) => Mathf.Clamp(index, 0, TotalRounds - 1) / RoundsPerStage;
        public static int RoundOf(int index) => Mathf.Clamp(index, 0, TotalRounds - 1) % RoundsPerStage;
        public static int IndexOf(int stage, int round) => Mathf.Clamp(stage, 0, StageCount - 1) * RoundsPerStage + Mathf.Clamp(round, 0, RoundsPerStage - 1);

        /// <summary>"1-3"처럼 보이는 이름.</summary>
        public static string Label(int index) => (StageOf(index) + 1) + "-" + (RoundOf(index) + 1);

        /// <summary>5라운드(진보스가 나오는 라운드)인가.</summary>
        public static bool IsFinalRound(int index) => RoundOf(index) == RoundsPerStage - 1;

        /// <summary>보스가 한 번에 몇 마리 나오는지(진보스는 항상 1).</summary>
        public static int BossCount(int index) => BossCounts[StageOf(index)];

        /// <summary>
        /// 일반 몬스터 체력 배율. 11/29 사용자 결정: 배율 없이 기본 체력 그대로(톤톤 늘 1발, 푸푸 늘 3발).
        /// 어려움은 몬스터 수·속도·종류로만 올린다. (옛 값: 1 + 0.45×스테이지 + 0.1×라운드, 소수 올림 → 너무 많다는 의견)
        /// 보스 체력 배율(BossHp)은 그대로.
        /// </summary>
        public static float MonsterHp(int index) => 1f;

        /// <summary>몬스터 속도 배율.</summary>
        public static float MonsterSpeed(int index) => Mathf.Min(1.5f, 1f + 0.06f * StageOf(index) + 0.02f * RoundOf(index));

        /// <summary>보스 체력 배율. 4스테이지는 같은 3마리라도 더 세다.</summary>
        public static float BossHp(int index)
        {
            int s = StageOf(index);
            float hp = 1f + 0.5f * s + 0.12f * RoundOf(index);
            if (s == 3) hp *= 1.4f;
            return hp;
        }

        /// <summary>진보스 체력 배율(일반 보스 배율에 곱함). (11/29부터 안 씀: BossHits)</summary>
        public const float FinalBossHp = 2.5f;

        /// <summary>
        /// 보스 한 마리를 잡는 데 맞혀야 하는 수(11/29 사용자 결정: 피해가 늘 1이라 15~20방).
        /// 스테이지 보스 = 15 + 스테이지(0~3) + 라운드/2 → 1-1 15방 … 4-5 20방. 진보스 = 늘 20방.
        /// 여러 마리가 함께 나오면 마리마다 이만큼.
        /// </summary>
        public static int BossHits(int index, bool final) =>
            final ? 20 : Mathf.Clamp(15 + StageOf(index) + RoundOf(index) / 2, 15, 20);

        /// <summary>분열 보스가 잡혀서 나오는 작은 보스 한 마리를 잡는 데 맞혀야 하는 수.</summary>
        public const int BossChildHits = 3;

        /// <summary>몬스터 종류를 고를 때 쓰는 "단계"(MonsterDefinition.unlockWave와 비교). 1~20.</summary>
        public static int MonsterTier(int index) => Mathf.Clamp(index, 0, TotalRounds - 1) + 1;

        /// <summary>처음 깨면 주는 골드. 뒤 라운드·스테이지일수록 많다.</summary>
        public static int FirstClearGold(int index) => 150 + 40 * RoundOf(index) + 200 * StageOf(index);

        /// <summary>다시 깨면 주는 골드(처음의 1/4).</summary>
        public static int ReplayGold(int index) => FirstClearGold(index) / 4;

        /// <summary>이 라운드를 할 수 있나(앞 라운드를 깼거나 첫 라운드).</summary>
        public static bool IsUnlocked(int index) => index >= 0 && index < TotalRounds && index <= SaveSystem.Data.roundsCleared;

        public static bool IsCleared(int index) => index >= 0 && index < SaveSystem.Data.roundsCleared;
    }
}
