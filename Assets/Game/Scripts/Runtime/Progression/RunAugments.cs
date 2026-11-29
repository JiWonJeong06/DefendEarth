using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 이번 판에 산 증강 중 UFO 밖(몬스터·동전·지구)에서 쓰는 값(11/28). 판이 시작될 때(LevelSystem.Awake) 0으로.
    /// </summary>
    public static class RunAugments
    {
        /// <summary>치명타 확률(0~1). 터지면 피해 2배.</summary>
        public static float CritChance;
        /// <summary>충격파: 몬스터를 잡으면 주변에 주는 피해(0이면 없음).</summary>
        public static float ShockwaveDamage;
        /// <summary>충격파 증강을 산 횟수(콤보 충격파 시너지, 11/29).</summary>
        public static int ShockwaveStacks;
        /// <summary>충격파 반지름(기준 픽셀).</summary>
        public static float ShockwaveRadiusPx;
        /// <summary>자석 수집: 다이아 조각이 나올 확률 +, 동전·보석을 빨리 끌어옴.</summary>
        public static float ShardChanceBonus;
        public static float MagnetBonus;
        /// <summary>지구 방패: 웨이브마다 지구에 닿는 일반 몬스터를 막아 주는 횟수와 이번 웨이브에 남은 횟수.</summary>
        public static int ShieldPerWave;
        public static int ShieldsLeft;

        // ---- 11/28 추가 증강 ----
        /// <summary>골드 주머니: 얻는 골드 +비율.</summary>
        public static float GoldBonus;
        /// <summary>운석 사냥꾼: 운석 골드 +비율.</summary>
        public static float MeteorGoldBonus;
        /// <summary>느림 광선: 모든 몬스터 이동 -비율.</summary>
        public static float MonsterSlow;
        /// <summary>얼음: 부딪힌 몬스터가 느려지는 시간(초). 그동안 속도 FrostSpeed배.</summary>
        public static float FrostSeconds;
        public const float FrostSpeed = 0.5f;
        /// <summary>독구름: 부딪힌 몬스터에 PoisonSeconds초 동안 1초마다 주는 피해.</summary>
        public static float PoisonDamage;
        public const float PoisonSeconds = 3f;
        /// <summary>보스 사냥꾼: 보스에게 주는 돌진 피해 +.</summary>
        public static float BossDamage;
        /// <summary>흡혈 수리: VampireEvery마리 잡을 때마다 지구 회복량, 지금까지 센 수.</summary>
        public static int VampireHeal;
        public static int VampireKills;
        public const int VampireEvery = 10;
        /// <summary>지구 포탑: TurretInterval초마다 지구에 가장 가까운 몬스터에 주는 피해.</summary>
        public static int TurretDamage;
        public const float TurretInterval = 5f;

        public static void Reset()
        {
            CritChance = 0f;
            ShockwaveDamage = 0f;
            ShockwaveStacks = 0;
            ShockwaveRadiusPx = 0f;
            ShardChanceBonus = 0f;
            MagnetBonus = 0f;
            ShieldPerWave = 0;
            ShieldsLeft = 0;
            GoldBonus = 0f;
            MeteorGoldBonus = 0f;
            MonsterSlow = 0f;
            FrostSeconds = 0f;
            PoisonDamage = 0;
            BossDamage = 0;
            VampireHeal = 0;
            VampireKills = 0;
            TurretDamage = 0;
        }

        /// <summary>웨이브가 시작될 때 방패를 다시 채운다.</summary>
        public static void RefillShields() => ShieldsLeft = ShieldPerWave;

        public static bool RollCrit() => CritChance > 0f && Random.value < CritChance;
    }
}
