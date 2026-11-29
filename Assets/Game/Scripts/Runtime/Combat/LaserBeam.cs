using System.Collections.Generic;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 레이저형 UFO의 레이저 (11/29 사용자 기획): 누르자마자 총구에서 화면 위 끝까지 일자로 번쩍.
    /// - 11/29 사용자 수정: **관통 없음** — 길 위에서 처음 닿은 하나(몬스터·운석·투사체)만 맞히고 거기서 멈춘다(피해 1).
    /// - 방패(푸푸 조각·레레 다 뻗은 목)에 닿으면 거기서 멈추고 그 뒤는 안 맞는다. 보스 방패(무적)는 맞기는 해도 피해 0.
    /// - 고고(유령)는 통과(라이트로만).
    /// - 아무것도 못 맞히면 콤보가 끊긴다(총알과 같은 규칙).
    /// 그림: 콤보 색 빛 기둥(굵은 빛 + 가운데 흰 심지)이 0.2초 동안 가늘어지며 사라진다.
    /// </summary>
    public static class LaserBeam
    {
        private const float HalfWidthPx = 3f;   // 판정 반 너비
        private const float StepPx = 3f;        // 길을 따라 3픽셀씩 검사
        private static readonly List<Monster> Hit = new List<Monster>(16);
        private static readonly List<Monster> Scratch = new List<Monster>(64);
        private static readonly List<MonsterShot> Shots = new List<MonsterShot>(16);

        /// <summary>쏜다. 무언가 맞혔으면(방패 포함) true.</summary>
        public static bool Fire(Vector2 from)
        {
            var c = PlayArea.Config;
            float half = c.PixelsToUnits(HalfWidthPx);
            float step = c.PixelsToUnits(StepPx);
            float top = PlayArea.Top + c.PixelsToUnits(4f);
            bool any = false;
            float endY = top;
            Hit.Clear();
            Scratch.Clear();
            Scratch.AddRange(MonsterRegistry.Active);
            Shots.Clear();
            Shots.AddRange(MonsterShots.Active);

            for (float y = from.y; y <= top; y += step)
            {
                var p = new Vector2(from.x, y);
                // 몬스터 투사체: 닿으면 부수고 거기서 멈춤
                bool blocked = false;
                foreach (var s in Shots)
                {
                    if (!s.IsAlive) continue;
                    float rs = half + s.Radius;
                    if (((Vector2)s.transform.position - p).sqrMagnitude <= rs * rs) { s.Break(); any = true; blocked = true; break; }
                }
                if (blocked) { endY = y; break; }
                foreach (var m in Scratch)
                {
                    if (!m.IsAlive || m.IsGhost || Hit.Contains(m)) continue;
                    if (m.BlocksBullet(p, half))
                    {
                        // 방패: 여기서 멈춤(뒤는 안 맞음)
                        blocked = true;
                        any = true;
                        Effects.Hit(p, 1f, new Color(0.6f, 0.85f, 1f), true);
                        Sound.Play(Sfx.Hit, 2.4f, 0.5f);
                        break;
                    }
                    float r = half + m.HitRadius;
                    if (((Vector2)m.transform.position - p).sqrMagnitude > r * r) continue;
                    Hit.Add(m);
                    any = true;
                    m.TakeHit(1f, p);
                    if (m.IsAlive) m.Push(c.bulletPushPx);
                    blocked = true; // 관통 없음: 처음 맞힌 하나에서 멈춤
                    break;
                }
                if (blocked) { endY = y; break; }
            }
            Draw(from, endY);
            return any;
        }

        private static void Draw(Vector2 from, float endY)
        {
            var a = GameAssets.Instance;
            if (a == null) return;
            var go = new GameObject("LaserBeam");
            var glow = a.CreateSprite("Glow", a.pixelSprite, SortOrder.Ufo - 4, go.transform, a.glowMaterial);
            var core = a.CreateSprite("Core", a.pixelSprite, SortOrder.Ufo - 3, go.transform, a.glowMaterial);
            go.AddComponent<Fade>().Setup(glow, core, from, endY);
            Effects.Hit(from, 1.2f, NeonGlow.CurrentColor, true);
            Effects.Hit(new Vector2(from.x, endY), 0.9f, NeonGlow.CurrentColor, true);
        }

        /// <summary>빛 기둥이 0.2초 동안 가늘어지며 사라진다(실제 시간).</summary>
        private sealed class Fade : MonoBehaviour
        {
            private const float Life = 0.2f;
            private SpriteRenderer glow, core;
            private float started, length, px;

            public void Setup(SpriteRenderer g, SpriteRenderer c, Vector2 start, float endY)
            {
                glow = g; core = c;
                length = Mathf.Max(0.01f, endY - start.y);
                px = GameAssets.Instance.pixelSprite.bounds.size.x;
                started = Time.unscaledTime;
                transform.position = new Vector3(start.x, start.y + length * 0.5f, 0f);
                Apply();
            }

            private void Update()
            {
                if (Time.unscaledTime - started >= Life) { Destroy(gameObject); return; }
                Apply();
            }

            private void Apply()
            {
                var c = PlayArea.Config;
                float k = Mathf.Clamp01((Time.unscaledTime - started) / Life);
                Color col = NeonGlow.CurrentColor;
                float glowW = Mathf.Max(1f, Mathf.Round(Mathf.Lerp(9f, 3f, k)));
                float coreW = k < 0.6f ? 3f : 1f;
                glow.transform.localScale = new Vector3(c.PixelsToUnits(glowW) / px, length / px, 1f);
                core.transform.localScale = new Vector3(c.PixelsToUnits(coreW) / px, length / px, 1f);
                glow.color = new Color(col.r, col.g, col.b, 0.7f * (1f - k));
                core.color = new Color(Mathf.Lerp(col.r, 1f, 0.6f), Mathf.Lerp(col.g, 1f, 0.6f), Mathf.Lerp(col.b, 1f, 0.6f), 1f - k * k);
            }
        }
    }
}
