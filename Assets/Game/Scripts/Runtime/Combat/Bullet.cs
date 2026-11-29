using System.Collections.Generic;
using UnityEngine;

namespace BouncyUFO
{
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
