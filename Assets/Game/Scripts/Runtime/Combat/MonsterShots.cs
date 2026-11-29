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
                var ps = Instantiate(a.monsterShotPrefab, transform).GetComponent<MonsterShot>();
                if (ps != null)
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

    /// <summary>투사체 하나. 판정 반지름 5픽셀(그림 9×9보다 살짝 크게 — 총알로 맞히기 쉽게).</summary>
    public sealed class MonsterShot : MonoBehaviour
    {
        private static readonly Color ShotColor = new Color(1f, 0.35f, 0.3f);
        [SerializeField] private SpriteRenderer sr;
        [SerializeField] private SpriteRenderer glow;
        internal SpriteRenderer BodyRenderer => sr;
        internal SpriteRenderer GlowRenderer => glow;
        private MonsterShots owner;
        private Vector2 velocity;
        private int damage;
        private float age;

        public float Radius => PlayArea.Config.PixelsToUnits(5f);
        public bool IsAlive => gameObject.activeSelf;

        internal void Setup(SpriteRenderer renderer, SpriteRenderer glowRenderer, MonsterShots shots)
        {
            sr = renderer;
            glow = glowRenderer;
            owner = shots;
        }

        internal void Launch(Vector2 position, Vector2 v, int earthDamage)
        {
            transform.position = position;
            velocity = v;
            damage = earthDamage;
            age = 0f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            Vector2 p = (Vector2)transform.position + velocity * dt;
            if (p.x < PlayArea.Left || p.x > PlayArea.Right || p.y > PlayArea.Top + Radius) { Gone(); return; }
            float one = PlayArea.Config.PixelsToUnits(1f);
            transform.position = new Vector3(Mathf.Round(p.x / one) * one, Mathf.Round(p.y / one) * one, 0f);
            // 빛 무리만 천천히 밝아졌다 어두워짐(빠른 깜빡임 없음). 그림은 그대로
            float k = 0.75f + 0.25f * Mathf.Sin(age * 6f);
            sr.color = Color.white;
            glow.color = new Color(1f, 0.2f, 0.2f, (SaveSystem.Data.reduceGlow ? 0.35f : 0.6f) * k);
            if (p.y <= PlayArea.EarthSurfaceY(p.x))
            {
                var session = GameSession.Instance;
                if (session != null && session.Earth != null) session.Earth.TakeDamage(damage);
                Effects.Hit(p, 1.1f, new Color(1f, 0.45f, 0.35f));
                Gone();
            }
        }

        /// <summary>UFO 총알에 맞아 부서짐.</summary>
        public void Break()
        {
            if (!IsAlive) return;
            // 몬스터가 터질 때와 같은 네온 폭발(11/29 사용자 결정)
            Effects.NeonKill(sr.sprite, transform.position, 1f, 5f, false);
            Sound.Play(Sfx.Hit, 1.8f, 0.5f);
            Gone();
        }

        private void Gone()
        {
            if (!IsAlive) return;
            owner.Release(this);
        }
    }
}
