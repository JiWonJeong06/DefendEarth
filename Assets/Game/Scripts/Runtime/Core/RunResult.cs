namespace BouncyUFO
{
    /// <summary>한 판의 최종 결과(결과 씬에 보여 줄 것). 정산·저장이 끝난 값이다.</summary>
    public struct RunResult
    {
        /// <summary>일시정지에서 '나가기'로 끝냈는지(지구 함락이 아니라).</summary>
        public bool quit;
        /// <summary>라운드를 깼는지(11/28 스테이지 방식).</summary>
        public bool cleared;
        /// <summary>라운드 번호(0~19).</summary>
        public int round;
        /// <summary>처음 깬 것인지(보상이 큼).</summary>
        public bool firstClear;
        /// <summary>깨기 보상 골드(판 안에서 주운 골드와 별도).</summary>
        public int clearGold;
        /// <summary>이 라운드 순위표 등수(1부터, 못 들면 0).</summary>
        public int rank;
        /// <summary>이번 판 최고 콤보(11/29).</summary>
        public int maxCombo;
        /// <summary>지금까지 최고 콤보를 넘었는지.</summary>
        public bool newBestCombo;
        public int score;
        public int bestScore;
        public bool newBest;
        public int wave;
        public float seconds;
        public int kills;
        public int meteorGold;
        public int stageGold;
        public int totalGold;
        public int walletGold;

        // 플레이어 계정 레벨(플레이 경험치). 데모는 보여주기용
        public int xpGained;
        public int levelBefore;
        public int levelAfter;
        public int xpAfter;
        public int xpNeedAfter;
    }
}
