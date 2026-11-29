using System.Collections.Generic;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 폭탄형 UFO의 폭탄 (11/29 사용자 기획).
    /// - 발사: 총구에서 똑바로 위로 포물선(솟았다가 떨어짐). 날아가는 동안 발사 버튼은 '터뜨리기'.
    /// - **터뜨리기 버튼으로만** 폭발(11/29 사용자 수정: 닿아도 안 터지고 그냥 지나감). 반지름 BlastRadiusPx 안 몬스터 모두 피해 1, 투사체도 부숨.
    /// - 안 터뜨리고 지구까지 떨어지면 지구에서 터지며 지구 피해(EarthDamage).
    /// - 폭발이 아무것도 못 맞히면 콤보가 끊긴다(총알과 같은 규칙). 고고(유령)는 폭발도 통과.
    /// 한 번에 폭탄 하나만 날아간다(터져야 다음 발사).
    /// </summary>
    public sealed class BombShot : MonoBehaviour
    {
        public const float BlastRadiusPx = 28f;
        public const int EarthDamage = 5;
        public const float ThrowSpeedPx = 400f;   // 위로 던지는 속도
        public const float GravityPx = 500f;      // 꼭대기 = 400²/(2·500) = 160픽셀 위
        private const float RadiusPx = 4f;

        /// <summary>지금 날아가는 폭탄(없으면 null).</summary>
        public static BombShot Current { get; private set; }

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer glow;
        private Vector2 velocity;
        private float age;
        private static Sprite bodySprite, glowSprite;
        private static readonly List<Monster> Scratch = new List<Monster>(64);
        private static readonly List<MonsterShot> Shots = new List<MonsterShot>(16);

        /// <summary>던진다(이미 날아가는 게 있으면 무시).</summary>
        public static void Throw(Vector2 from)
        {
            if (Current != null) return;
            var a = GameAssets.Instance;
            BombShot b;
            GameObject go;
            b = null;
            if (a.bombPrefab != null)
            {
                var inst = Instantiate(a.bombPrefab);
                b = inst.GetComponent<BombShot>();
                if (b == null) Destroy(inst); // 스크립트 없는 빈 껍데기가 남지 않게
            }
            if (b != null)
            {
                // 11/29 5단계: 프리팹. 그림이 비어 있으면 시트·코드 그림으로 채운다
                go = b.gameObject;
                if (b.glow != null && b.glow.sprite == null) b.glow.sprite = GlowSprite();
                if (b.body != null && b.body.sprite == null) b.body.sprite = a.bombSprite != null ? a.bombSprite : BodySprite();
            }
            else
            {
                go = new GameObject("Bomb");
                b = go.AddComponent<BombShot>();
                b.glow = a.CreateSprite("Glow", GlowSprite(), SortOrder.Ufo - 5, go.transform, a.glowMaterial);
                b.body = a.CreateSprite("Body", a.bombSprite != null ? a.bombSprite : BodySprite(), SortOrder.Ufo - 4, go.transform); // 시트 그림(없으면 코드 그림)
            }
            go.transform.position = from;
            b.velocity = new Vector2(0f, PlayArea.Config.PixelsToUnits(ThrowSpeedPx));
            Current = b;
            Sound.Play(Sfx.Dash, 0.7f, 0.8f);
        }

        /// <summary>터뜨리기 버튼.</summary>
        public static void DetonateNow()
        {
            if (Current != null) Current.Explode(false);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            var c = PlayArea.Config;
            // 은은하게 빛남(콤보 색, 0.5초 주기 밝기만 — 깜빡임 아님)
            Color col = NeonGlow.CurrentColor;
            float k = 0.6f + 0.4f * Mathf.Sin(age * Mathf.PI * 4f);
            glow.color = new Color(col.r, col.g, col.b, 0.5f + 0.3f * k);

            int n = Mathf.Clamp(Mathf.CeilToInt(velocity.magnitude * dt / c.PixelsToUnits(3f)), 1, 8);
            for (int i = 0; i < n; i++)
            {
                velocity.y -= c.PixelsToUnits(GravityPx) * dt / n;
                Vector2 p = (Vector2)transform.position + velocity * dt / n;
                float one = c.PixelsToUnits(1f);
                transform.position = new Vector3(Mathf.Round(p.x / one) * one, Mathf.Round(p.y / one) * one, 0f);
                if (p.y <= PlayArea.EarthSurfaceY(p.x)) { Explode(true); return; }
            }
        }

        /// <summary>몬스터·운석·투사체·방패에 닿았는지(고고는 통과).</summary>
        private static bool Touching(Vector2 p)
        {
            float r = PlayArea.Config.PixelsToUnits(RadiusPx);
            foreach (var s in MonsterShots.Active)
            {
                float rs = r + s.Radius;
                if (s.IsAlive && ((Vector2)s.transform.position - p).sqrMagnitude <= rs * rs) return true;
            }
            foreach (var m in MonsterRegistry.Active)
            {
                if (!m.IsAlive || m.IsGhost) continue;
                if (m.BlocksBullet(p, r)) return true;
                float rm = r + m.HitRadius;
                if (((Vector2)m.transform.position - p).sqrMagnitude <= rm * rm) return true;
            }
            return false;
        }

        private void Explode(bool onEarth)
        {
            var c = PlayArea.Config;
            Vector2 center = transform.position;
            float radius = c.PixelsToUnits(BlastRadiusPx);
            bool any = false;

            Shots.Clear();
            Shots.AddRange(MonsterShots.Active);
            foreach (var s in Shots)
            {
                if (!s.IsAlive) continue;
                if (((Vector2)s.transform.position - center).sqrMagnitude <= (radius + s.Radius) * (radius + s.Radius)) { s.Break(); any = true; }
            }
            Scratch.Clear();
            Scratch.AddRange(MonsterRegistry.Active);
            foreach (var m in Scratch)
            {
                if (!m.IsAlive || m.IsGhost) continue;
                float rr = radius + m.HitRadius;
                if (((Vector2)m.transform.position - center).sqrMagnitude > rr * rr) continue;
                any = true;
                m.TakeHit(1f, m.transform.position, false, false, true);
            }

            // 네온 폭발(콤보 색) + 화면 흔들림
            Color col = NeonGlow.CurrentColor;
            Effects.Ring(center, Mathf.RoundToInt(BlastRadiusPx), 0.3f, col, true);
            Effects.Hit(center, 3f, Color.Lerp(col, Color.white, 0.3f), true);
            Effects.Burst(center, 30, 1.6f, 8, col, true);
            Effects.Pops(center, col, 4, BlastRadiusPx * 0.6f, 1.2f, 0.06f);
            Sound.Play(Sfx.MeteorBreak, 0.7f);
            PlayAreaCamera.Shake(2f, 0.15f);

            if (onEarth)
            {
                // 지구에 떨어져 터짐: 지구 피해
                var session = GameSession.Instance;
                if (session != null && session.Earth != null) session.Earth.TakeDamage(EarthDamage);
                Effects.Hit(center, 1.6f, new Color(1f, 0.45f, 0.35f));
            }
            var sess = GameSession.Instance;
            if (!any && (sess == null || sess.IsPlaying)) Combo.Break(); // 아무것도 못 맞힘 = 빗나감
            Destroy(gameObject);
        }

        private static Sprite BodySprite()
        {
            if (bodySprite != null) return bodySprite;
            const int n = 9;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float cc = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - cc, dy = y + 0.5f - cc;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color32 col = new Color32(0, 0, 0, 0);
                    if (d <= 4.2f) col = d > 3.3f ? new Color32(0x22, 0x1E, 0x2E, 255) : new Color32(0x4A, 0x46, 0x5E, 255);
                    if (x == 3 && y == 6) col = new Color32(0xC8, 0xC8, 0xE0, 255); // 반사
                    px[y * n + x] = col;
                }
            // 심지(위쪽 가운데 1픽셀 + 불꽃)
            tex.SetPixels32(px);
            tex.Apply(false);
            bodySprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), PlayArea.Config.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            return bodySprite;
        }

        private static Sprite GlowSprite()
        {
            if (glowSprite != null) return glowSprite;
            const int n = 17;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float cc = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - cc) * (x + 0.5f - cc) + (y + 0.5f - cc) * (y + 0.5f - cc)) / cc;
                    float a = Mathf.Floor(Mathf.Clamp01(1f - d) * 4f) / 4f;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            glowSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), PlayArea.Config.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            return glowSprite;
        }
    }
}
