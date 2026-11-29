using UnityEngine;

namespace BouncyUFO
{
    /// <summary>총알 모양(11/29 자동 발사).</summary>
    public enum ShotPattern
    {
        /// <summary>직선 1줄.</summary>
        Single,
        /// <summary>부채꼴 3갈래.</summary>
        Spread3,
        /// <summary>굵은 직선 1줄(그림 너비 2배).</summary>
        Thick,
        /// <summary>레이저: 누르자마자 화면 위 끝까지 일자 레이저, 다 뚫음(방패에 막히면 거기까지). 11/29</summary>
        Laser,
        /// <summary>몸통 박치기: 발사 = 똑바로 위로 돌진, 닿은 몬스터를 모두 부수고 중력으로 내려옴. 11/29 드릴형</summary>
        Ram,
        /// <summary>폭탄: 위로 포물선, 발사 버튼이 '터뜨리기'로 바뀜. 닿거나 누르면 폭발, 지구에 떨어지면 지구 피해. 11/29</summary>
        Bomb,
    }

    /// <summary>
    /// UFO 종류 하나(11/29 자동 발사 기준으로 다시 정함, 07·09 문서). 강한 순서가 아니라 플레이 방식이 다르게.
    /// UFO마다 탄 모양·피해·발사 간격·탄창·장전 시간이 다르다.
    /// 직업 효과와 함께(곱하거나 더해서) 적용된다. 해금은 플레이 레벨 + 골드(로비 시작 → 출격 준비 창).
    /// </summary>
    public sealed class UfoType
    {
        public string nameKey;
        public string descKey;
        /// <summary>해금 조건(플레이 레벨 + 골드, 11/27). 기본형은 처음부터.</summary>
        public UnlockRule unlock = new UnlockRule();
        /// <summary>
        /// 그림 줄 = PlayerUfo_48x48 시트의 줄(11/29 사용자 그림: 0 기본·1 넓은접시·2 레이저·3 드릴·4 폭탄).
        /// 같은 줄의 칸 = 스킨(색). 칸 0(회색)이 기본(공짜), 나머지는 골드로 해금(UfoTypes.SkinPrice).
        /// </summary>
        public int sprite;
        /// <summary>그림 색 곱하기(같은 그림을 다르게 보이게, 임시).</summary>
        public Color tint = Color.white;
        // ---- 무기(11/29) ----
        public ShotPattern shot = ShotPattern.Single;
        /// <summary>총알 한 발 피해.</summary>
        public float bulletDamage = 1f;
        /// <summary>발사 간격(초).</summary>
        public float fireInterval = 0.35f;
        /// <summary>탄창(한 번 장전으로 쏘는 수).</summary>
        public int magazine = 12;
        /// <summary>장전 시간(초). 탄창이 비면 자동 장전.</summary>
        public float reloadTime = 1.2f;
        /// <summary>총알이 몬스터를 뚫고 지나가는 수(0 = 첫 몬스터에서 멈춤).</summary>
        public int pierce;
        /// <summary>단단한 몬스터(보스·체력 3 이상)에게 피해 +.</summary>
        public float heavyDamage;
        /// <summary>좌우 이동 속도 배율.</summary>
        public float moveSpeed = 1f;
        /// <summary>총알 속도 배율.</summary>
        public float bulletSpeed = 1f;
        /// <summary>[부채꼴] 바깥 탄 각도(도). 0이면 GameConfig.spreadAngleDeg.</summary>
        public float spreadDeg;
        /// <summary>[부채꼴] 탄마다 무작위로 더 흔들리는 각도(±도, 샷건 느낌).</summary>
        public float spreadJitterDeg;
        /// <summary>사거리(기준 픽셀). 이만큼 날아가면 사라진다. 0이면 화면 끝까지. 사거리가 있으면 UFO 위에 점선 호로 보여 준다.</summary>
        public float rangePx;
        /// <summary>운석 골드 +비율.</summary>
        public float meteorGold;
        /// <summary>동전이 날아오는 속도 배율(자석).</summary>
        public float coinMagnet = 1f;
    }

    /// <summary>UFO 종류 목록과 지금 고른 UFO. 번호는 저장에 쓰이므로 순서를 바꾸지 말고 뒤에만 붙인다.</summary>
    public static class UfoTypes
    {
        public static readonly UfoType[] All =
        {
            // 수치는 07 문서 4절 표를 09 문서(발사 간격 0.35초) 비율로 느리게 한 제안값. 테스트로 조정.
            // 11/29 사용자 결정: 피해(공격력) 요소 삭제 — 모든 UFO 총알 피해 1, 일반 몬스터는 한 방. UFO 차이는 탄 모양·탄창·장전·탄속·사거리·관통.
            // 11/29 기획 수정(사용자): 기본형 6발·0.6초 / 넓은접시형 3발·±15°·이동 0.85·사거리 100 / 자석형 → 레이저형 / 드릴형 = 몸통 박치기
            // 0 기본형: 직선 1줄, 균형
            new UfoType { nameKey = "ufo.basic.name", descKey = "ufo.basic.desc", sprite = 0,
                shot = ShotPattern.Single, bulletDamage = 1f, fireInterval = 0.35f, magazine = 6, reloadTime = 0.6f },
            // 1 넓은접시형(샷건): 부채꼴 3갈래(±15°), 사거리 100 → 가까운 떼에 강함
            new UfoType { nameKey = "ufo.wide.name", descKey = "ufo.wide.desc", unlock = new UnlockRule { level = 2, gold = 400 }, sprite = 1,
                shot = ShotPattern.Spread3, bulletDamage = 1f, fireInterval = 0.5f, magazine = 3, reloadTime = 1.5f, moveSpeed = 0.85f,
                spreadDeg = 15f, spreadJitterDeg = 3f, rangePx = 100f }, // 샷건: 넓게·짧게(사거리 점선 표시)
            // 2 레이저형(옛 자석형 자리·해금 그대로, 산 사람은 레이저형): 화면 끝까지 일자 레이저, 다 뚫음, 방패에 막힘
            new UfoType { nameKey = "ufo.magnet.name", descKey = "ufo.magnet.desc", unlock = new UnlockRule { level = 3, gold = 600 }, sprite = 2,
                shot = ShotPattern.Laser, bulletDamage = 1f, fireInterval = 0.4f, magazine = 3, reloadTime = 1.8f },
            // 3 드릴형: 몸통 박치기(발사 = 똑바로 위로 돌진, 닿은 몬스터 모두 부숨). 착지해야 다음 돌진
            new UfoType { nameKey = "ufo.drill.name", descKey = "ufo.drill.desc", unlock = new UnlockRule { level = 5, gold = 900 }, sprite = 3,
                shot = ShotPattern.Ram, bulletDamage = 1f, fireInterval = 0f, magazine = 3, reloadTime = 1.5f },
            // 4 폭탄형(11/29): 위로 포물선 폭탄, 버튼으로 터뜨리기, 폭발 반지름 28, 지구에 떨어지면 지구 피해 5
            new UfoType { nameKey = "ufo.bomb.name", descKey = "ufo.bomb.desc", unlock = new UnlockRule { level = 4, gold = 750 }, sprite = 4,
                shot = ShotPattern.Bomb, bulletDamage = 1f, fireInterval = 0.2f, magazine = 2, reloadTime = 1.6f },
        };

        public static bool IsOwned(int index) => index == 0 || SaveSystem.Data.ownedUfos.Contains(index);

        /// <summary>사거리가 있는 UFO 중 가장 짧은 사거리(기준 픽셀). 없으면 0(화면 끝까지).</summary>
        public static float ShortestRangePx
        {
            get
            {
                float best = 0f;
                foreach (var t in All)
                    if (t.rangePx > 0f && (best <= 0f || t.rangePx < best)) best = t.rangePx;
                return best;
            }
        }

        /// <summary>
        /// 11/29 사용자 규칙: 머무는 몬스터(수수처럼 멈춰서 오가는 것, 레레, 보스)는 **어느 UFO로든 맞힐 수 있는 높이**까지 내려온다.
        /// 가장 짧은 사거리 UFO가 닿는 선보다 marginPx 더 안쪽에 몸이 걸치도록, 머무는 높이(위에서 비율)의 최소값을 돌려준다.
        /// radiusPx = 몬스터 판정 반지름. 사거리 없는 UFO만 있으면 0(제한 없음).
        /// </summary>
        public static float MinHoverFromTop(float radiusPx, float marginPx = 10f)
        {
            float range = ShortestRangePx;
            var c = PlayArea.Config;
            if (range <= 0f || c == null) return 0f;
            float h = c.playAreaPixels.y;
            float reachFromBottom = c.ufoHeightFromBottomPx + c.muzzleHeightPx + range;
            float centerFromTop = (h - reachFromBottom) + marginPx - radiusPx; // 몸 아래쪽이 사거리 안으로 margin만큼
            return Mathf.Clamp01(centerFromTop / h);
        }

        /// <summary>지금 타는 UFO 번호(가지고 있지 않으면 기본형).</summary>
        public static int SelectedIndex
        {
            get
            {
                int i = SaveSystem.Data.selectedUfo;
                return i >= 0 && i < All.Length && IsOwned(i) ? i : 0;
            }
        }

        public static UfoType Selected => All[SelectedIndex];

        /// <summary>이번 판에 타는 UFO 번호. 튜토리얼은 늘 기본형(11/29 사용자 결정, 직업도 늘 신입).</summary>
        public static int CurrentIndex => SceneFlow.IsTutorial ? 0 : SelectedIndex;
        public static UfoType Current => All[CurrentIndex];

        // ---------------- 스킨(색, 11/29 사용자 결정: 같은 UFO의 다른 색, 골드로 해금) ----------------

        /// <summary>스킨 하나 가격(골드). 칸 0(기본 회색)은 공짜.</summary>
        public const int SkinPrice = 200;

        /// <summary>이 UFO의 스킨 수(시트 줄에 그려진 칸 수).</summary>
        public static int SkinCount(int index)
        {
            var a = GameAssets.Instance;
            if (a == null || a.ufoSkins == null) return 1;
            int row = All[index].sprite, n = 0;
            for (int c = 0; c < GameAssets.UfoSkinStride; c++)
            {
                int k = row * GameAssets.UfoSkinStride + c;
                if (k < a.ufoSkins.Length && a.ufoSkins[k] != null) n = c + 1;
            }
            return Mathf.Max(1, n);
        }

        private static string SkinKey(int index, int skin) => index + ":" + skin;

        public static bool IsSkinOwned(int index, int skin) => skin <= 0 || SaveSystem.Data.ownedSkins.Contains(SkinKey(index, skin));

        /// <summary>스킨을 산다(골드가 모자라면 false).</summary>
        public static bool BuySkin(int index, int skin)
        {
            var d = SaveSystem.Data;
            if (IsSkinOwned(index, skin) || d.gold < SkinPrice) return false;
            d.gold -= SkinPrice;
            d.ownedSkins.Add(SkinKey(index, skin));
            SelectSkin(index, skin);
            return true;
        }

        /// <summary>이 UFO에 고른 스킨(가진 것만, 아니면 0).</summary>
        public static int SelectedSkin(int index)
        {
            var list = SaveSystem.Data.selectedSkins;
            int s = index < list.Count ? list[index] : 0;
            return s >= 0 && s < SkinCount(index) && IsSkinOwned(index, s) ? s : 0;
        }

        public static void SelectSkin(int index, int skin)
        {
            var list = SaveSystem.Data.selectedSkins;
            while (list.Count <= index) list.Add(0);
            list[index] = skin;
        }

        public static Sprite SpriteOf(int index) => SpriteOf(index, SelectedSkin(index));

        public static Sprite SpriteOf(int index, int skin)
        {
            var a = GameAssets.Instance;
            if (a == null) return null;
            int row = All[index].sprite;
            if (a.ufoSkins != null)
            {
                int k = row * GameAssets.UfoSkinStride + Mathf.Clamp(skin, 0, GameAssets.UfoSkinStride - 1);
                if (k < a.ufoSkins.Length && a.ufoSkins[k] != null) return a.ufoSkins[k];
                k = row * GameAssets.UfoSkinStride;
                if (k < a.ufoSkins.Length && a.ufoSkins[k] != null) return a.ufoSkins[k];
            }
            return a.ufoSprite;
        }

        /// <summary>그림 렌더러에 이 UFO(고른 스킨) 그림을 입힌다(타이틀·로비·로딩·게임 공용).</summary>
        public static void Apply(SpriteRenderer sr, int index) => Apply(sr, index, SelectedSkin(index));

        public static void Apply(SpriteRenderer sr, int index, int skin)
        {
            if (sr == null) return;
            sr.sprite = SpriteOf(index, skin);
            sr.color = All[index].tint;
        }
    }
}
