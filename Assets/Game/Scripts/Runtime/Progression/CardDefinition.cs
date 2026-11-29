using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 판 안 증강(능력치) 한 가지의 데이터. 웨이브가 끝날 때 오는 상점 우주선에서 다이아로 산다. 판이 끝나면 초기화.
    /// 같은 증강을 여러 번 사면 쌓인다(최대 단계까지).
    /// </summary>
    [CreateAssetMenu(fileName = "Card", menuName = "Bouncy UFO/Card Definition")]
    public sealed class CardDefinition : ScriptableObject
    {
        public enum Effect
        {
            // 숫자 순서는 카드 데이터에 저장돼 있으니 바꾸지 않는다.
            // 11/29 자동 발사로 바뀌면서 박치기 전용 10개를 같은 번호·가격으로 교체(07 문서 5절, 옛 이름은 주석)
            /// <summary>탄속 +value(0.2 = 20% 빨리) (11/29 피해 요소 삭제로 바꿈. 옛: 탄 피해, 그 전: 돌진 힘)</summary>
            BulletSpeed = 0,
            /// <summary>연사 +value(0.15 = 15% 빨리 쏨) (옛 멀리 날기)</summary>
            FireRate = 1,
            /// <summary>탄 크기 +value(0.3 = 30% 큼, 판정도) (옛 큰 몸통)</summary>
            BulletSize = 2,
            /// <summary>관통 +value (옛 연쇄 충돌)</summary>
            PierceUp = 3,
            /// <summary>지구 체력 +value 회복</summary>
            HealEarth = 4,
            /// <summary>충격파: 몬스터를 잡으면 주변에 value 피해(11/28)</summary>
            Shockwave = 5,
            /// <summary>치명타: value 확률(0.15 = 15%)로 피해 2배(11/28)</summary>
            SmallReload = 6, // 11/29: 장전 시간 ×(1 - value). 옛: 치명타(피해 요소라 삭제)
            /// <summary>자석 수집: 다이아 조각 확률 +value, 동전·보석을 빨리 끌어옴(11/28)</summary>
            Magnet = 7,
            /// <summary>지구 방패: 웨이브마다 지구에 닿는 일반 몬스터 value마리를 막음(11/28)</summary>
            EarthShield = 8,
            // ---- 11/28 추가 16종(아이콘 칸 = 숫자) ----
            /// <summary>작은 탄창: 탄창 +value(2) (11/29. 옛: 작은 힘 = 탄 피해 +0.5)</summary>
            SmallMagazine = 9,
            /// <summary>작은 수리: 지구 체력 +value 회복</summary>
            SmallRepair = 10,
            /// <summary>조금 빨리: 연사 +value(0.05) (옛 조금 멀리)</summary>
            SmallFireRate = 11,
            /// <summary>골드 주머니: 이번 판에 얻는 골드 +value(0.1 = 10%)</summary>
            GoldBag = 12,
            /// <summary>행운 조각: 다이아 조각 확률 +value</summary>
            LuckyShard = 13,
            /// <summary>조금 큰 탄: 탄 크기 +value(0.1) (옛 작은 몸통)</summary>
            SmallBulletSize = 14,
            /// <summary>느림 광선: 모든 몬스터 value만큼 느려짐(0.03 = 3%)</summary>
            SlowRay = 15,
            /// <summary>운석 사냥꾼: 운석 골드 +value</summary>
            MeteorHunter = 16,
            /// <summary>벽 반사 탄: 총알이 벽·천장에 value번 튕김 (옛 반사 돌진)</summary>
            BounceShot = 17,
            /// <summary>얼음: 총알에 맞은 몬스터가 value초 동안 느려짐</summary>
            Frost = 18,
            /// <summary>흡혈 수리: 10마리 잡을 때마다 지구 +value</summary>
            LeechRepair = 19,
            /// <summary>보스 사냥꾼: 보스에게 주는 총알 피해 +value</summary>
            BossHunter = 20,
            /// <summary>탄창 +value(4) (옛 두 번 돌진)</summary>
            BiggerMagazine = 21,
            /// <summary>독구름: 총알에 맞은 몬스터가 3초 동안 매초 value 피해</summary>
            PoisonCloud = 22,
            /// <summary>빠른 장전: 장전 시간 ×(1 - value) (0.3 = 30% 빨리) (옛 관통)</summary>
            FastReload = 23,
            /// <summary>지구 포탑: 5초마다 지구에 가장 가까운 몬스터에 value 피해</summary>
            EarthTurret = 24,
        }

        [Tooltip("이름 번역 키 (strings.csv)")]
        public string nameKey;
        [Tooltip("설명 번역 키 (strings.csv)")]
        public string descKey;
        public Sprite icon;
        [Tooltip("카드 테두리 색")]
        public Color color = Color.white;

        public Effect effect;
        public float value = 1f;
        [Tooltip("이 판에서 고를 수 있는 최대 횟수. 0이면 제한 없음")]
        public int maxStacks = 5;
        [Tooltip("다른 카드와 비교한 등장 비중")]
        public float weight = 1f;
        [Tooltip("상점 기본 가격(다이아, 1~30). 같은 증강을 살 때마다 +1. 가진 다이아보다 비싼 증강은 진열되지 않는다")]
        public int price = 3;
    }
}
