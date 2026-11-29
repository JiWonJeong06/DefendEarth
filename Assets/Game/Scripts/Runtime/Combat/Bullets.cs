using System.Collections.Generic;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 한 번 쏜 총알 묶음(11/29 콤보 규칙 2차: "총알이 빗나가면 콤보 끊김").
    /// 묶음 안 총알이 하나라도 무언가(몬스터·보스·운석·방패)에 맞으면 OK, 전부 아무것도 못 맞히고 사라지면 Combo.Break().
    /// </summary>
    public sealed class Volley
    {
        public int Pending;
        public bool Hit;

        public void BulletGone()
        {
            if (--Pending > 0 || Hit) return;
            var session = GameSession.Instance;
            if (session != null && !session.IsPlaying) return; // 판이 끝난 뒤 사라진 탄은 세지 않는다
            Combo.Break();
        }
    }

    /// <summary>총알 한 발의 성질(쏠 때 UfoController가 정한다).</summary>
    public struct BulletSpec
    {
        /// <summary>한 발 피해.</summary>
        public float damage;
        /// <summary>단단한 몬스터(보스·체력 3 이상)에게 피해 +(드릴형).</summary>
        public float heavyBonus;
        /// <summary>몬스터를 뚫고 지나가는 수(0 = 첫 몬스터에서 멈춤).</summary>
        public int pierce;
        /// <summary>벽·천장에 튕기는 횟수(증강 '벽 반사 탄').</summary>
        public int wallBounces;
        /// <summary>그림 크기(기준 픽셀, 너비·높이). 판정도 같이 커진다.</summary>
        public Vector2 sizePx;
        /// <summary>속도 배율(UFO·직업·증강 '탄속').</summary>
        public float speedMul;
        /// <summary>사거리(기준 픽셀). 0이면 화면 끝까지(샷건은 짧게).</summary>
        public float rangePx;
        /// <summary>굵은 총알 그림을 쓸지.</summary>
        public bool thick;
    }

    /// <summary>
    /// 플레이어 총알(11/29 자동 발사). 풀에 모아 두고 다시 쓴다(탄이 많아도 저사양 폰 60fps).
    /// 몬스터에 닿으면 피해, 방패 조각(푸푸)에 닿으면 막혀서 사라진다. 그림은 코드로 그린다
    /// (흰 몸통 + 콤보 단계 색 빛 꼬리, 크기 증강에도 도트가 깨지지 않게 크기마다 새로 그림).
    /// </summary>
    public sealed class Bullets : MonoBehaviour
    {
        public static Bullets Current { get; private set; }

        private ComponentPool<Bullet> pool;
        private readonly List<Bullet> active = new List<Bullet>(64);
        private static readonly Dictionary<long, Sprite> CoreCache = new Dictionary<long, Sprite>();
        private static readonly Dictionary<long, Sprite> GlowCache = new Dictionary<long, Sprite>();

        /// <summary>지금 화면에 있는 총알 수(테스트용).</summary>
        public int ActiveCount { get; private set; }

        private void Awake() => Current = this;

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void Start() => pool = new ComponentPool<Bullet>(Create, 24);

        private Bullet Create()
        {
            var a = GameAssets.Instance;
            if (a.bulletPrefab != null)
            {
                // 11/29 5단계: 프리팹(그림 칸만 들고 있고, 모양·색은 쏠 때 정한다)
                var pb = Instantiate(a.bulletPrefab, transform).GetComponent<Bullet>();
                if (pb != null) { pb.Setup(pb.CoreRenderer, pb.GlowRenderer, this); return pb; }
            }
            var go = new GameObject("Bullet");
            go.transform.SetParent(transform, false);
            var glow = a.CreateSprite("Glow", null, SortOrder.Ufo - 3, go.transform, a.glowMaterial);
            var core = a.CreateSprite("Core", null, SortOrder.Ufo - 2, go.transform, a.glowMaterial);
            var b = go.AddComponent<Bullet>();
            b.Setup(core, glow, this);
            return b;
        }

        /// <summary>쏜다. dir은 날아가는 방향(정규화). volley = 같이 쏜 묶음(콤보 빗나감 판정).</summary>
        public void Fire(Vector2 position, Vector2 dir, BulletSpec spec, Volley volley = null)
        {
            if (pool == null) return;
            ActiveCount++;
            if (volley != null) volley.Pending++;
            var b = pool.Get();
            active.Add(b);
            b.Launch(position, dir, spec, volley);
        }

        internal void Release(Bullet b)
        {
            ActiveCount--;
            active.Remove(b);
            pool.Release(b);
        }

        /// <summary>날아가는 총알을 전부 지운다(튜토리얼: 다음 몬스터가 나오기 전에). 콤보는 안 끊긴다.</summary>
        public void ClearAll()
        {
            for (int i = active.Count - 1; i >= 0; i--)
                if (i < active.Count) active[i].Vanish();
        }

        /// <summary>총알 몸통: 둥근 모서리 흰 막대(w×h 픽셀).</summary>
        internal static Sprite CoreSprite(int w, int h)
        {
            long key = ((long)w << 32) | (uint)h;
            if (CoreCache.TryGetValue(key, out var s) && s != null) return s;
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool corner = w >= 3 && h >= 3 && (x == 0 || x == w - 1) && (y == 0 || y == h - 1);
                    px[y * w + x] = corner ? new Color32(0, 0, 0, 0) : new Color32(255, 255, 255, 255);
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PlayArea.Config.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            CoreCache[key] = s;
            return s;
        }

        /// <summary>
        /// 총알 빛: 몸통보다 사방 2픽셀 크고, 아래로 꼬리가 길게(빛 꼬리). 가장자리로 갈수록 옅다.
        /// 색은 SpriteRenderer.color로 입힌다(콤보 단계 색).
        /// </summary>
        internal static Sprite GlowSprite(int w, int h)
        {
            long key = ((long)w << 32) | (uint)h;
            if (GlowCache.TryGetValue(key, out var s) && s != null) return s;
            const int pad = 3;
            int tail = Mathf.Max(4, h);
            int gw = w + pad * 2, gh = h + pad * 2 + tail;
            var tex = NewTexture(gw, gh);
            var px = new Color32[gw * gh];
            // 몸통 자리: x pad..pad+w-1, y tail+pad..tail+pad+h-1 (아래가 꼬리)
            for (int y = 0; y < gh; y++)
                for (int x = 0; x < gw; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(pad - x, x - (pad + w - 1)));
                    float a;
                    if (y >= tail)
                    {
                        float dy = Mathf.Max(0f, Mathf.Max(tail + pad - y, y - (tail + pad + h - 1)));
                        float d = Mathf.Max(dx, dy);
                        a = d <= 0f ? 1f : d <= 1f ? 0.7f : d <= 2f ? 0.4f : d <= 3f ? 0.18f : 0f;
                    }
                    else
                    {
                        // 꼬리: 위(몸통 쪽)에서 아래로 옅어지고 가운데만
                        float k = (float)y / tail;
                        a = dx <= 0f ? 0.7f * k : dx <= 1f ? 0.35f * k : dx <= 2f ? 0.12f * k : 0f;
                    }
                    px[y * gw + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            // 기준점 = 몸통 가운데
            float pivotY = (tail + pad + h * 0.5f) / gh;
            s = Sprite.Create(tex, new Rect(0, 0, gw, gh), new Vector2(0.5f, pivotY), PlayArea.Config.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            GlowCache[key] = s;
            return s;
        }

        private static Texture2D NewTexture(int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
    }

    /// <summary>총알 하나. 짧게 나눠 움직이며(빠르면 건너뛰지 않게) 몬스터·방패 조각과 부딪힘을 본다.</summary>
    public sealed class Bullet : MonoBehaviour
    {
        [Tooltip("총알 몸통 그림(쏠 때 모양·색이 정해짐)")]
        [SerializeField] private SpriteRenderer core;
        [Tooltip("총알 빛 꼬리(쏠 때 모양·색이 정해짐)")]
        [SerializeField] private SpriteRenderer glow;
        internal SpriteRenderer CoreRenderer => core;
        internal SpriteRenderer GlowRenderer => glow;
        private Bullets owner;
        private Vector2 velocity;
        private BulletSpec spec;
        private int pierceLeft;
        private int bouncesLeft;
        private float radius;
        private float halfH;
        private Volley volley;
        private float rangeLeft;   // 남은 사거리(유닛). 무한이면 음수
        private readonly List<Monster> hit = new List<Monster>(4);
        private static readonly List<Monster> Scratch = new List<Monster>(64);

        internal void Setup(SpriteRenderer coreRenderer, SpriteRenderer glowRenderer, Bullets bullets)
        {
            core = coreRenderer;
            glow = glowRenderer;
            owner = bullets;
        }

        internal void Launch(Vector2 position, Vector2 dir, BulletSpec s, Volley v)
        {
            volley = v;
            var config = PlayArea.Config;
            spec = s;
            pierceLeft = s.pierce;
            bouncesLeft = s.wallBounces;
            hit.Clear();
            int w = Mathf.Max(1, Mathf.RoundToInt(s.sizePx.x));
            int h = Mathf.Max(2, Mathf.RoundToInt(s.sizePx.y));
            // 11/29: 시트 그림(Projectiles_16x16)이 있으면 그것을 쓴다. 도트가 깨지지 않게 정수 배율만:
            // '큰 탄' 증강으로 1.5배 이상이 되면 그림 2배(판정은 증강만큼 그대로 커짐)
            var a = GameAssets.Instance;
            var sheet = a != null ? (s.thick ? a.bulletThickSprite : a.bulletSprite) : null;
            if (sheet != null)
            {
                int baseW = s.thick ? 8 : 4, baseH = s.thick ? 10 : 8;
                float sizeK = s.sizePx.y / Mathf.Max(1f, config.bulletSizePx.y);
                int scale = sizeK >= 1.5f ? 2 : 1;
                core.sprite = sheet;
                core.transform.localScale = Vector3.one * scale;
                glow.sprite = Bullets.GlowSprite(baseW * scale, baseH * scale);
            }
            else
            {
                core.sprite = Bullets.CoreSprite(w, h);
                core.transform.localScale = Vector3.one;
                glow.sprite = Bullets.GlowSprite(w, h);
            }
            // 판정: 기본 반지름에 크기 비율을 곱한다(그림보다 살짝 크게)
            float sizeRatio = s.sizePx.x / Mathf.Max(1f, config.bulletSizePx.x);
            radius = config.PixelsToUnits(config.bulletHitRadiusPx) * Mathf.Max(1f, sizeRatio);
            halfH = config.PixelsToUnits(h * 0.5f);
            velocity = dir * config.PixelsToUnits(config.bulletSpeedPx) * (s.speedMul > 0f ? s.speedMul : 1f);
            rangeLeft = s.rangePx > 0f ? config.PixelsToUnits(s.rangePx) : -1f;
            transform.position = position;
            Orient();
            ApplyColor();
        }

        /// <summary>방향에 맞춰 그림을 돌린다. 도트가 깨지지 않게 위·아래(0·180도)만, 비스듬한 탄은 똑바로 둔다.</summary>
        private void Orient() => transform.rotation = velocity.y < 0f ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;

        /// <summary>
        /// 색: 몸통·빛 꼬리 모두 콤보 단계 색(하늘색·노란색·분홍색) 그대로. 둘 다 빛 셰이더(SpriteGlow, 밝기 2배 이상)로
        /// 그려서 화면 빛 번짐(블룸)이 걸린다 → 랜턴처럼 빛남(11/29 2차).
        /// </summary>
        private void ApplyColor()
        {
            Color c = NeonGlow.CurrentColor;
            // 사거리 끝 무렵(남은 4픽셀)엔 옅어지며 사라진다
            float fade = rangeLeft < 0f ? 1f : Mathf.Clamp01(rangeLeft / PlayArea.Config.PixelsToUnits(4f));
            core.color = new Color(c.r, c.g, c.b, fade);
            glow.color = new Color(c.r, c.g, c.b, NeonGlow.BulletGlowAlpha * fade);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            ApplyColor();
            // 3픽셀씩 나눠 움직인다
            float step = PlayArea.Config.PixelsToUnits(3f);
            float dist = velocity.magnitude * dt;
            int n = Mathf.Clamp(Mathf.CeilToInt(dist / step), 1, 12);
            for (int i = 0; i < n; i++)
                if (!Move(dt / n)) return;
        }

        /// <summary>한 조각 움직이고 부딪힘을 본다. 사라졌으면 false.</summary>
        private bool Move(float dt)
        {
            if (rangeLeft >= 0f)
            {
                rangeLeft -= velocity.magnitude * dt;
                if (rangeLeft <= 0f) { Despawn(); return false; } // 사거리 끝(아무것도 못 맞혔으면 빗나감)
            }
            Vector2 p = (Vector2)transform.position + velocity * dt;
            // 벽·천장
            if (p.x < PlayArea.Left || p.x > PlayArea.Right)
            {
                if (bouncesLeft <= 0) { Despawn(); return false; }
                bouncesLeft--;
                p.x = Mathf.Clamp(p.x, PlayArea.Left, PlayArea.Right);
                velocity.x = -velocity.x;
                Effects.Hit(p, 0.5f, NeonGlow.CurrentColor);
            }
            if (p.y > PlayArea.Top + halfH)
            {
                if (bouncesLeft <= 0) { Despawn(); return false; }
                bouncesLeft--;
                p.y = PlayArea.Top;
                velocity.y = -Mathf.Abs(velocity.y);
                Effects.Hit(p, 0.5f, NeonGlow.CurrentColor);
                Orient();
            }
            if (p.y < PlayArea.EarthSurfaceY(p.x)) { Despawn(); return false; } // 튕겨 내려온 탄은 지구에서 사라짐
            transform.position = p;
            return Collide(p);
        }

        private static readonly List<MonsterShot> ShotScratch = new List<MonsterShot>(16);

        private bool Collide(Vector2 p)
        {
            // 몬스터 투사체(체력 1): 부수면 이 총알도 사라진다. "맞힘"(콤보 빗나감 아님), 콤보 +1은 없음.
            // 11/29: 겹쳐 있는 투사체(투투가 한 자리에서 던진 3발 등)는 한 방에 전부 부서진다
            if (MonsterShots.Active.Count > 0)
            {
                ShotScratch.Clear();
                ShotScratch.AddRange(MonsterShots.Active);
                bool broke = false;
                foreach (var s in ShotScratch)
                {
                    if (!s.IsAlive) continue;
                    float rs = radius + s.Radius;
                    if (((Vector2)s.transform.position - p).sqrMagnitude > rs * rs) continue;
                    s.Break();
                    broke = true;
                }
                if (broke)
                {
                    if (volley != null) volley.Hit = true;
                    Despawn();
                    return false;
                }
            }
            Scratch.Clear();
            Scratch.AddRange(MonsterRegistry.Active);
            for (int i = 0; i < Scratch.Count; i++)
            {
                var m = Scratch[i];
                if (!m.IsAlive || hit.Contains(m) || m.IsGhost) continue; // 고고는 총알이 통과(라이트로만)
                // 푸푸 같은 방패 조각: 몸보다 먼저 막는다(관통 증강도 못 뚫음)
                if (m.BlocksBullet(p, radius))
                {
                    if (volley != null) volley.Hit = true; // 방패에 막힌 것도 "맞힘"(빗나감 아님)
                    Effects.Hit(p, 0.6f, new Color(0.6f, 0.85f, 1f));
                    Sound.Play(Sfx.Hit, 2.4f, 0.35f);
                    Despawn();
                    return false;
                }
                Vector2 mp = m.transform.position;
                float r = radius + m.HitRadius;
                if ((mp - p).sqrMagnitude > r * r) continue;

                hit.Add(m);
                if (volley != null) volley.Hit = true; // 몬스터·보스·운석 모두 "맞힘"
                float damage = spec.damage;
                if (m.IsHeavy) damage += spec.heavyBonus;
                if (m.IsBoss) damage += RunAugments.BossDamage; // 증강 '보스 사냥꾼'
                bool crit = RunAugments.RollCrit();            // 증강 '치명타': 피해 2배
                if (crit) damage *= 2f;
                m.TakeHit(damage, Vector2.Lerp(p, mp, 0.5f), crit);
                if (m.IsAlive)
                {
                    m.Push(PlayArea.Config.bulletPushPx);
                    m.Freeze(RunAugments.FrostSeconds);                              // 증강 '얼음'
                    m.Poison(RunAugments.PoisonDamage, RunAugments.PoisonSeconds);   // 증강 '독구름'
                }
                if (pierceLeft <= 0) { Despawn(); return false; }
                pierceLeft--;
            }
            return true;
        }

        /// <summary>조용히 사라짐(빗나감으로 안 셈).</summary>
        internal void Vanish()
        {
            volley = null;
            Despawn();
        }

        private void Despawn()
        {
            if (!gameObject.activeSelf) return;
            var v = volley;
            volley = null;
            owner.Release(this);
            v?.BulletGone();
        }
    }
}
