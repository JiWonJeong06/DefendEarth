using System.Collections.Generic;
using UnityEngine;

namespace BouncyUFO
{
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
