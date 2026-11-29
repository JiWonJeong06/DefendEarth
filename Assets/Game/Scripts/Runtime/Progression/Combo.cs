using System;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 콤보 (11/29 사용자 확정, 08 문서).
    /// - 처치 1번 = 콤보 +1 (일반 몬스터·보스·분열체·충격파로 잡은 것 모두). 운석은 영향 없음.
    /// - 끊기는 건 딱 하나(11/29 사용자 수정): 한 번 쏜 총알(3갈래면 3발 묶음)이 아무것도 못 맞히고 사라졌을 때 → 0.
    ///   몬스터·보스·운석·방패에 맞으면 "맞힘". 몬스터가 지구에 닿아도 콤보는 안 끊긴다(Bullets.Volley).
    ///   시간으로는 안 끊긴다(상점·보스전·보너스 타임을 지나도 유지). 라운드가 시작될 때 0.
    /// - 최대 30(기본). 30이 되면 숫자가 멈추고 그 단계 효과 유지, 이후 처치는 "MAX".
    /// - 단계: 1단계 0~9(하늘색), 2단계 10~19(연노랑, 약한 충격파·점수 ×1.5), 3단계 20~30(연분홍, 센 충격파·×2).
    ///   4단계(30~40, 연보라)는 최대 콤보가 늘어야 열린다(1월: 증강 '콤보 확장'·직업 '지휘관').
    /// 수치는 GameConfig「콤보」에서 조정.
    /// </summary>
    public static class Combo
    {
        /// <summary>지금 콤보 수.</summary>
        public static int Count { get; private set; }
        /// <summary>이번 판 최고 콤보(결과 화면).</summary>
        public static int Best { get; private set; }
        /// <summary>최대 콤보 추가(증강·직업, 1월). 기본 최대는 GameConfig.comboMax.</summary>
        public static int MaxBonus { get; set; }
        /// <summary>지금 단계(0 = 1단계 … 3 = 4단계).</summary>
        public static int Tier { get; private set; }
        public static bool IsMax => Count >= Max;

        public static int Max => Mathf.Max(1, (PlayArea.Config != null ? PlayArea.Config.comboMax : 30) + MaxBonus);

        /// <summary>콤보 수가 바뀜(처치·끊김). 인자 = 새 콤보 수.</summary>
        public static event Action<int> Changed;
        /// <summary>단계가 올랐다. 인자 = 새 단계.</summary>
        public static event Action<int> TierUp;
        /// <summary>끊겼다(총알이 빗나감). 인자 = 끊기기 전 콤보 수.</summary>
        public static event Action<int> Broken;
        /// <summary>최대에 닿은 뒤 처치(MAX 표시).</summary>
        public static event Action MaxedKill;

        /// <summary>판(라운드)을 새로 시작할 때.</summary>
        public static void Reset()
        {
            Count = 0;
            Best = 0;
            Tier = 0;
            MaxBonus = 0;
            Changed?.Invoke(0);
        }

        /// <summary>처치 1번. 운석은 부르지 않는다.</summary>
        public static void AddKill()
        {
            if (Count >= Max)
            {
                MaxedKill?.Invoke();
                return;
            }
            Count++;
            if (Count > Best) Best = Count;
            int tier = TierOf(Count);
            bool up = tier > Tier;
            Tier = tier;
            Changed?.Invoke(Count);
            if (up)
            {
                Sound.Play(Sfx.ComboUp);
                TierUp?.Invoke(tier);
            }
        }

        /// <summary>총알 묶음이 빗나감 → 0부터.</summary>
        public static void Break()
        {
            if (Count <= 0) return;
            int was = Count;
            Count = 0;
            Tier = 0;
            Sound.Play(Sfx.ComboBreak, 1f, 0.8f);
            Changed?.Invoke(0);
            Broken?.Invoke(was);
        }

        /// <summary>콤보 수 → 단계. 4단계는 최대 콤보가 30보다 클 때만.</summary>
        public static int TierOf(int count)
        {
            var c = PlayArea.Config;
            int[] starts = c != null && c.comboTierStarts != null && c.comboTierStarts.Length > 0 ? c.comboTierStarts : new[] { 0, 10, 20, 30 };
            int tier = 0;
            for (int i = 1; i < starts.Length; i++)
                if (count >= starts[i]) tier = i;
            // 4단계(30~)는 열렸을 때만(기본 최대 30이면 30은 3단계)
            if (tier >= 3 && Max <= starts[Mathf.Min(3, starts.Length - 1)]) tier = 2;
            return tier;
        }

        /// <summary>단계 색(네온 빛·콤보 숫자·충격파 고리).</summary>
        public static Color ColorOf(int tier)
        {
            var c = PlayArea.Config;
            if (c != null && c.comboTierColors != null && c.comboTierColors.Length > 0)
                return c.comboTierColors[Mathf.Clamp(tier, 0, c.comboTierColors.Length - 1)];
            return Color.cyan;
        }

        /// <summary>
        /// 처치하면 잡은 자리에서 터지는 콤보 충격파(2단계부터). 증강 '충격파' 1단계마다 반지름 +4·피해 +0.5(시너지).
        /// 증강 충격파와는 따로 터진다. 충격파로 잡힌 몬스터는 부르지 않는다(Monster가 막음).
        /// </summary>
        public static void Shockwave(Vector2 center)
        {
            var c = PlayArea.Config;
            if (c == null || Tier <= 0) return;
            float radius = Pick(c.comboShockRadiusPx, Tier);
            float damage = Pick(c.comboShockDamage, Tier);
            if (radius <= 0f || damage <= 0f) return;
            int augment = RunAugments.ShockwaveStacks;
            radius += c.comboShockAugmentRadiusPx * augment;
            damage += c.comboShockAugmentDamage * augment;
            Monster.Blast(center, radius, damage, ColorOf(Tier));
        }

        private static float Pick(float[] list, int i) => list != null && list.Length > 0 ? list[Mathf.Clamp(i, 0, list.Length - 1)] : 0f;
    }

    /// <summary>
    /// 점수 계산 (09 문서 4절: "점수는 콤보 수에 따라 달라짐". **아직 확정 아님** → 식은 여기 한곳, 숫자는 GameConfig「점수」).
    /// 지금 식: 처치 점수 = 기본 점수 × 콤보 단계 배율 + 지금 콤보 수 × 콤보 점수 비율. 보스는 × 보스 배율.
    ///   예) 콤보 5 → 10×1 + 5 = 15, 콤보 15 → 10×1.5 + 15 = 30, 콤보 30 → 10×2 + 30 = 50.
    /// 운석 파괴 점수는 GameConfig.scoreMeteor(기본 -1 = 몬스터 처치와 같은 점수).
    /// 식을 바꾸려면 Kill()만 고치면 된다(부르는 곳: WaveDirector.OnMonsterKilled).
    /// </summary>
    public static class ScoreRules
    {
        public static int Kill(bool boss)
        {
            var c = PlayArea.Config;
            float tierMul = c.scoreTierMultipliers != null && c.scoreTierMultipliers.Length > 0
                ? c.scoreTierMultipliers[Mathf.Clamp(Combo.Tier, 0, c.scoreTierMultipliers.Length - 1)] : 1f;
            float score = c.scoreBase * tierMul + Combo.Count * c.scoreComboFactor;
            if (boss) score *= c.scoreBossMultiplier;
            return Mathf.Max(0, Mathf.RoundToInt(score));
        }

        /// <summary>운석 점수(11/29: 몬스터 처치와 같은 식). 운석은 콤보를 올리지도 끊지도 않는다.</summary>
        public static int Meteor()
        {
            int s = PlayArea.Config.scoreMeteor;
            return s < 0 ? Kill(false) : s;
        }
    }
}
