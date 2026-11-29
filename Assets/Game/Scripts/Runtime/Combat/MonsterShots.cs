using System.Collections.Generic;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 몬스터 투사체 (11/29, 09 문서 0절 공통): 수수·투투·레레가 지구를 향해 던진다.
    /// - UFO 총알로 부술 수 있다(체력 1). 부수면 총알은 "맞힘"(콤보 빗나감 아님), 콤보 +1은 없음(처치가 아님).
    /// - 지구에 닿으면 지구 피해. 콤보는 안 끊긴다(11/29 사용자 결정: 콤보는 총알이 빗나갈 때만 끊김).
    /// - UFO에는 영향 없음. 내 총알과 확실히 다르게 빨간 공(9×9, Monsters 시트 r8 c0) + 빨간 네온 빛 무리(블룸).
    ///   11/29 수정: 너무 작고 안 보인다는 의견으로 5×5 → 9×9, 빛 무리 추가, 판정 3 → 5픽셀.
    /// </summary>
    public sealed class MonsterShots : MonoBehaviour
    {
        public static MonsterShots Current { get; private set; }
        /// <summary>지금 날아가는 투사체(총알 부딪힘용).</summary>
        public static readonly List<MonsterShot> Active = new List<MonsterShot>(32);

        private ComponentPool<MonsterShot> pool;

        private void Awake()
        {
            Current = this;
            Active.Clear();
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            Active.Clear();
        }

        private void Start() => pool = new ComponentPool<MonsterShot>(Create, 12);

        private MonsterShot Create()
        {
            var a = GameAssets.Instance;
            if (a.monsterShotPrefab != null)
            {
                var inst = Instantiate(a.monsterShotPrefab, transform);
                var ps = inst.GetComponent<MonsterShot>();
                if (ps == null)
                {
                    Debug.LogError("[Bouncy UFO] MonsterShot 프리팹에 MonsterShot 스크립트가 없어요. 코드로 대신 만들어요.");
                    Destroy(inst); // 스크립트 없는 빈 껍데기가 화면에 남지 않게
                }
                else
                {
                    if (ps.GlowRenderer != null && ps.GlowRenderer.sprite == null) ps.GlowRenderer.sprite = GlowSprite(); // 빛은 코드가 그린 그림
                    if (ps.BodyRenderer != null && ps.BodyRenderer.sprite == null) ps.BodyRenderer.sprite = a.monsterShotSprite;
                    ps.Setup(ps.BodyRenderer, ps.GlowRenderer, this);
                    return ps;
                }
            }
            var sr = a.CreateSprite("MonsterShot", a.monsterShotSprite, SortOrder.MonsterHpBar - 2, transform);
            var glow = a.CreateSprite("Glow", GlowSprite(), SortOrder.MonsterHpBar - 3, sr.transform, a.glowMaterial);
            var s = sr.gameObject.AddComponent<MonsterShot>();
            s.Setup(sr, glow, this);
            return s;
        }

        /// <summary>던진다. speed = 플레이 영역 높이/초, dir = 날아가는 방향(아래쪽).</summary>
        public static void Throw(Vector2 position, Vector2 dir, float speed, int earthDamage)
        {
            var c = Current;
            if (c == null || c.pool == null) return;
            var s = c.pool.Get();
            s.Launch(position, dir.normalized * speed * PlayArea.Size.y, earthDamage);
            Active.Add(s);
            Sound.Play(Sfx.Shoot, 0.55f, 0.35f);
        }

        private static Sprite glowSprite;

        /// <summary>둥근 빛 무리(지름 19픽셀, 가운데 밝고 바깥으로 계단처럼 옅게).</summary>
        private static Sprite GlowSprite()
        {
            if (glowSprite != null) return glowSprite;
            const int n = 19;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float c = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c)) / c;
                    float a = Mathf.Floor(Mathf.Clamp01(1f - d) * 4f) / 4f;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            glowSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), PlayArea.Config.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            return glowSprite;
        }

        internal void Release(MonsterShot s)
        {
            Active.Remove(s);
            pool.Release(s);
        }
    }
}
