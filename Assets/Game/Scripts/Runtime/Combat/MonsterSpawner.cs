using System.Collections.Generic;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 몬스터를 실제로 화면에 내보내는 곳(언제·무엇을 내보낼지는 WaveDirector가 정한다).
    /// 몬스터끼리 가로 간격이 UFO의 최소 점프 거리보다 좁아지지 않게 한다
    /// (밀집하면 너무 섬세한 조작을 요구하기 때문).
    /// </summary>
    public sealed class MonsterSpawner : MonoBehaviour
    {
        private const int PlacementTries = 10;

        // 11/29 5단계: 몬스터마다 프리팹이 달라서 프리팹마다 따로 모아 둔다(프리팹이 없는 데이터는 null 칸 = 코드가 만든 몬스터)
        private readonly Dictionary<GameObject, ComponentPool<Monster>> pools = new Dictionary<GameObject, ComponentPool<Monster>>();
        private ComponentPool<Monster> pool;
        private bool ready;
        private readonly List<MonsterDefinition> candidates = new List<MonsterDefinition>();

        private GameConfig Config => PlayArea.Config;

        /// <summary>지금 게임 장면의 내보내는 곳(보스가 직접 부하·분열 보스를 내보낼 때).</summary>
        public static MonsterSpawner Current { get; private set; }

        private void Awake()
        {
            MonsterRegistry.Active.Clear();
            Current = this;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void Start()
        {
            pool = new ComponentPool<Monster>(CreateMonster, 8);
            ready = true;
        }

        /// <summary>그 데이터의 프리팹으로 만든 몬스터 하나(쉬는 것이 있으면 다시 씀).</summary>
        private Monster Get(MonsterDefinition def)
        {
            var prefab = def != null ? def.prefab : null;
            if (prefab == null || prefab.GetComponent<Monster>() == null) return pool.Get();
            if (!pools.TryGetValue(prefab, out var p))
            {
                ComponentPool<Monster> created = null;
                created = new ComponentPool<Monster>(() => CreateFromPrefab(prefab, created), 0);
                pools[prefab] = created;
                p = created;
            }
            return p.Get();
        }

        private Monster CreateFromPrefab(GameObject prefab, ComponentPool<Monster> owner)
        {
            var assets = GameAssets.Instance;
            var monster = Instantiate(prefab, transform).GetComponent<Monster>();
            var sr = monster.Body != null ? monster.Body : monster.GetComponent<SpriteRenderer>();
            if (sr == null) sr = assets.CreateSprite("Body", null, SortOrder.Monster, monster.transform, assets.flashMaterial);
            if (sr.sharedMaterial == null || sr.sharedMaterial != assets.flashMaterial) sr.sharedMaterial = assets.flashMaterial; // 맞을 때 하얗게 번쩍이는 재질
            monster.Setup(sr, m => owner.Release(m));
            return monster;
        }

        private Monster CreateMonster()
        {
            var assets = GameAssets.Instance;
            var sr = assets.CreateSprite("Monster", null, SortOrder.Monster, transform, assets.flashMaterial);
            var monster = sr.gameObject.AddComponent<Monster>();
            monster.Setup(sr, m => pool.Release(m));
            return monster;
        }

        private void Update()
        {
            var session = GameSession.Instance;
            if (session == null || !session.IsPlaying) return;
            KeepApart(Time.deltaTime);
        }

        /// <summary>
        /// 이번 웨이브에 나올 수 있는 일반 몬스터 중 하나를 비중대로 고른다.
        /// 밤(night)에는 고고(유령형)만, 밤이 아니면 고고는 빼고(11/29 사용자 결정).
        /// </summary>
        public MonsterDefinition PickMonster(int wave, bool night = false)
        {
            var all = GameAssets.Instance.monsters;
            if (all == null) return null;
            candidates.Clear();
            float total = 0f;
            foreach (var d in all)
            {
                if (d == null || d.sprite == null || d.kind != MonsterDefinition.Kind.Monster) continue;
                if (wave < d.unlockWave || d.spawnWeight <= 0f) continue;
                if ((d.special == MonsterDefinition.Special.Ghost) != night) continue;
                candidates.Add(d);
                total += d.spawnWeight;
            }
            if (candidates.Count == 0) return null;

            float r = Random.value * total;
            foreach (var d in candidates)
            {
                r -= d.spawnWeight;
                if (r <= 0f) return d;
            }
            return candidates[candidates.Count - 1];
        }

        private static float RadiusOf(MonsterDefinition def) => PlayArea.Config.PixelsToUnits(def.hitRadiusPx) * def.scale;

        /// <summary>
        /// 무리를 내보낸다. 무리 안 간격과, 위쪽에 이미 있는 몬스터와의 간격을 모두 최소 간격 이상으로.
        /// 맞는 자리가 없으면 false(조금 뒤 다시 시도).
        /// </summary>
        public bool TrySpawnGroup(MonsterDefinition def, float hpMul = 1f, float speedMul = 1f)
        {
            if (def == null || !ready) return false;
            if (def.special == MonsterDefinition.Special.Tentacle) return TrySpawnOnWall(def, hpMul, speedMul);
            float radius = RadiusOf(def);
            float gap = Config.MonsterGap(radius, radius);
            float margin = Mathf.Max(Config.PixelsToUnits(Config.spawnSideMarginPx), radius);
            float usable = PlayArea.Size.x - margin * 2f;

            // 무리 안 간격: 원래 퍼짐 폭과 최소 간격 중 큰 쪽. 화면에 다 안 들어가면 수를 줄인다.
            int count = Mathf.Max(1, def.groupSize);
            float spacing = count > 1 ? Mathf.Max(Config.PixelsToUnits(def.groupSpreadPx) / (count - 1), gap) : 0f;
            while (count > 1 && spacing * (count - 1) > usable) count--;
            float halfGroup = spacing * (count - 1) * 0.5f;

            float minCenter = PlayArea.Left + margin + halfGroup;
            float maxCenter = PlayArea.Right - margin - halfGroup;

            float bestCenter = Random.Range(minCenter, maxCenter);
            float bestScore = float.MinValue;
            for (int i = 0; i < PlacementTries; i++)
            {
                float center = Random.Range(minCenter, maxCenter);
                float score = ClearanceScore(center, spacing, count, radius);
                if (score >= 0f) { bestCenter = center; bestScore = score; break; }
                if (score > bestScore) { bestScore = score; bestCenter = center; }
            }
            if (bestScore < 0f) return false;

            float topY = PlayArea.Top + radius + Config.PixelsToUnits(4f);
            float phase = Random.value * Mathf.PI * 2f; // 무리는 같은 박자로 흔들려 간격 유지
            for (int i = 0; i < count; i++)
            {
                float x = bestCenter - halfGroup + spacing * i;
                float y = topY + (count > 1 ? Random.Range(0f, Config.PixelsToUnits(10f)) : 0f);
                Get(def).Spawn(def, new Vector2(x, y), phase, hpMul, speedMul);
            }
            return true;
        }

        /// <summary>
        /// 레레: 왼쪽·오른쪽 벽 중 레레가 적은 쪽, 위에서 30~60% 높이에 붙여 내보낸다. 같은 벽의 레레와 겹치면 다시 시도.
        /// </summary>
        private bool TrySpawnOnWall(MonsterDefinition def, float hpMul, float speedMul)
        {
            float radius = RadiusOf(def);
            int left = 0, right = 0;
            foreach (var m in MonsterRegistry.Active)
                if (m.IsAlive && m.Special == MonsterDefinition.Special.Tentacle) { if (m.transform.position.x < 0f) left++; else right++; }
            int side = left == right ? (Random.value < 0.5f ? -1 : 1) : left < right ? -1 : 1;
            float x = side < 0 ? PlayArea.Left + radius : PlayArea.Right - radius;
            for (int i = 0; i < PlacementTries; i++)
            {
                // 어느 UFO로든 맞힐 수 있는 높이 아래로(11/29 규칙)
                float k = Mathf.Max(Random.Range(def.tentacleHeight.x, def.tentacleHeight.y), UfoTypes.MinHoverFromTop(def.hitRadiusPx * def.scale));
                float y = PlayArea.Top - k * PlayArea.Size.y;
                bool clear = true;
                foreach (var m in MonsterRegistry.Active)
                    if (m.IsAlive && Mathf.Abs(m.transform.position.x - x) < radius * 2f && Mathf.Abs(m.transform.position.y - y) < Config.PixelsToUnits(24f)) { clear = false; break; }
                if (!clear) continue;
                Get(def).Spawn(def, new Vector2(x, y), 0f, hpMul, speedMul);
                return true;
            }
            return false;
        }

        /// <summary>보스처럼 정해진 자리에 하나를 내보낸다(간격 검사 없음).</summary>
        public Monster SpawnAt(MonsterDefinition def, Vector2 position, float hpMul = 1f, float speedMul = 1f)
        {
            if (def == null || !ready) return null;
            var m = Get(def);
            m.Spawn(def, position, 0f, hpMul, speedMul);
            return m;
        }

        /// <summary>
        /// 위쪽(등장 구역) 몬스터들과의 가로 여유. 0 이상이면 모두 최소 간격을 지킨다.
        /// </summary>
        private float ClearanceScore(float center, float spacing, int count, float radius)
        {
            float bandBottom = PlayArea.Top - Config.spawnCheckBandFraction * PlayArea.Size.y;
            float halfGroup = spacing * (count - 1) * 0.5f;
            float worst = float.MaxValue;
            var active = MonsterRegistry.Active;
            for (int m = 0; m < active.Count; m++)
            {
                var other = active[m];
                if (other.transform.position.y < bandBottom) continue;
                float need = Config.MonsterGap(radius, other.HitRadius);
                for (int i = 0; i < count; i++)
                {
                    float x = center - halfGroup + spacing * i;
                    worst = Mathf.Min(worst, Mathf.Abs(x - other.transform.position.x) - need);
                }
            }
            return worst == float.MaxValue ? 1f : worst;
        }

        /// <summary>
        /// 내려오는 중에 속도 차이로 가까워진 몬스터들을 옆으로 천천히 벌린다.
        /// 세로로 가까운(같은 높이 근처) 몬스터끼리만 본다. 보스는 밀리지 않고 다른 몬스터가 비켜난다.
        /// </summary>
        private void KeepApart(float dt)
        {
            var active = MonsterRegistry.Active;
            int n = active.Count;
            if (n < 2) return;
            float maxStep = Config.monsterSeparationSpeed * PlayArea.Size.x * dt;

            for (int i = 0; i < n; i++)
            {
                var a = active[i];
                for (int j = i + 1; j < n; j++)
                {
                    var b = active[j];
                    Vector2 pa = a.transform.position;
                    Vector2 pb = b.transform.position;
                    float need = Config.MonsterGap(a.HitRadius, b.HitRadius);
                    if (Mathf.Abs(pa.y - pb.y) > need * Config.monsterGapVerticalRange) continue;
                    float dx = pb.x - pa.x;
                    float overlap = need - Mathf.Abs(dx);
                    if (overlap <= 0f) continue;

                    float dir = dx != 0f ? Mathf.Sign(dx) : (Random.value < 0.5f ? -1f : 1f); // a→b 방향
                    float step = Mathf.Min(overlap * 0.5f, maxStep);

                    if (a.IsBoss) { b.Shift(dir * step * 2f); continue; }
                    if (b.IsBoss) { a.Shift(-dir * step * 2f); continue; }

                    // 둘이 반씩 벌어진다. 한쪽이 벽에 막혀 덜 움직였으면 다른 쪽이 그만큼 더 움직인다.
                    float beforeA = a.transform.position.x;
                    a.Shift(-dir * step);
                    float movedA = Mathf.Abs(a.transform.position.x - beforeA);
                    float beforeB = b.transform.position.x;
                    b.Shift(dir * (step + (step - movedA)));
                    float movedB = Mathf.Abs(b.transform.position.x - beforeB);
                    if (movedB < step) a.Shift(-dir * (step - movedB));
                }
            }
        }
    }
}
