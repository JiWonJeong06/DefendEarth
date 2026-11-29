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
                var inst = Instantiate(a.bulletPrefab, transform);
                var pb = inst.GetComponent<Bullet>();
                if (pb != null) { pb.Setup(pb.CoreRenderer, pb.GlowRenderer, this); return pb; }
                Debug.LogError("[Bouncy UFO] Bullet 프리팹에 Bullet 스크립트가 없어요. 코드로 대신 만들어요.");
                Destroy(inst); // 스크립트 없는 빈 껍데기가 화면에 남지 않게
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
}
