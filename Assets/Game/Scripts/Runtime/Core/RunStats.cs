using System;

namespace BouncyUFO
{
    /// <summary>
    /// 한 판의 기록. 결과 화면에서 "운석 골드 + 단계 보상 = 합계"로 나눠 보여 준다.
    /// 점수 = 무언가 처치·파괴할 때만 오른다(몬스터·보스·운석의 점수). 시간으로는 오르지 않는다(11/27).
    /// </summary>
    public sealed class RunStats
    {
        public int Wave { get; set; }
        public int Kills { get; private set; }
        public int BossKills { get; private set; }
        public int MeteorGold { get; private set; }
        public int StageGold { get; private set; }
        public int TotalGold => MeteorGold + StageGold;
        public int Score { get; private set; }

        /// <summary>다이아(상점 재화). 이 판에서만 쓰고 저장하지 않는다(11/27 사용자 결정). 유료 재화 아님.</summary>
        public int Diamonds { get; private set; }

        /// <summary>다이아 조각(11/28). 몬스터가 가끔 떨군다. ShardsPerDiamond개 모이면 다이아 1개로 바뀐다.</summary>
        public int Shards { get; private set; }
        public const int ShardsPerDiamond = 5;
        public event Action<int> ShardsChanged;

        public event Action<int> GoldChanged;
        public event Action<int> DiamondsChanged;
        public event Action<int> ScoreChanged;

        public void AddKill(bool boss, int score)
        {
            Kills++;
            if (boss) BossKills++;
            AddScore(score);
        }

        /// <summary>처치가 아닌 파괴(운석) 점수.</summary>
        public void AddScore(int score)
        {
            if (score <= 0) return;
            Score += score;
            ScoreChanged?.Invoke(Score);
        }

        public void AddDiamonds(int amount)
        {
            if (amount <= 0) return;
            Diamonds += amount;
            DiamondsChanged?.Invoke(Diamonds);
        }

        public void AddShards(int amount)
        {
            if (amount <= 0) return;
            Shards += amount;
            int whole = Shards / ShardsPerDiamond;
            Shards %= ShardsPerDiamond;
            ShardsChanged?.Invoke(Shards);
            if (whole > 0) AddDiamonds(whole);
        }

        /// <summary>다이아를 쓴다. 모자라면 false(아무것도 안 바뀜).</summary>
        public bool SpendDiamonds(int amount)
        {
            if (amount < 0 || Diamonds < amount) return false;
            Diamonds -= amount;
            DiamondsChanged?.Invoke(Diamonds);
            return true;
        }

        private float goldCarry; // 증강 '골드 주머니'의 소수점 나머지(동전 1개씩 들어와도 정확히 +10%)

        /// <summary>증강 '골드 주머니'를 곱한 양.</summary>
        private int WithGoldBonus(int amount)
        {
            if (RunAugments.GoldBonus <= 0f) return amount;
            float extra = amount * RunAugments.GoldBonus + goldCarry;
            int whole = (int)Math.Floor(extra);
            goldCarry = extra - whole;
            return amount + whole;
        }

        public void AddMeteorGold(int amount)
        {
            if (amount <= 0) return;
            MeteorGold += WithGoldBonus(amount);
            GoldChanged?.Invoke(TotalGold);
        }

        public void AddStageGold(int amount)
        {
            if (amount <= 0) return;
            StageGold += WithGoldBonus(amount);
            GoldChanged?.Invoke(TotalGold);
        }
    }
}
