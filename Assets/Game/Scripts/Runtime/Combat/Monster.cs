using System;
using System.Collections.Generic;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>지금 화면에 살아 있는 몬스터·운석·보스 목록(박치기·연쇄 판정, 간격 유지용).</summary>
    public static class MonsterRegistry
    {
        public static readonly List<Monster> Active = new List<Monster>(128);
    }

    /// <summary>
    /// 몬스터 하나(재화 운석·보스도 같은 부품을 쓴다).
    /// 아래로 내려오다 지구선에 닿으면 지구 체력을 깎고 사라진다(운석은 피해 없이 사라짐).
    /// 맞으면 하얗게 번쩍이고, 체력이 0이 되면 터진다.
    /// </summary>
    public sealed class Monster : MonoBehaviour
    {
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private const float FlashTime = 0.08f;

        public MonsterDefinition Definition { get; private set; }
        public MonsterDefinition.Kind Kind => Definition.kind;
        public bool IsBoss => Definition != null && Definition.kind == MonsterDefinition.Kind.Boss;
        /// <summary>단단한 몬스터(보스, 체력 3 이상). 드릴형 UFO의 추가 피해 대상.</summary>
        public bool IsHeavy => IsBoss || (Definition != null && Definition.maxHp >= 3);
        public bool IsAlive { get; private set; }
        public float HitRadius { get; private set; }
        /// <summary>체력(11/29: 소수 피해(0.5·0.7)가 있어서 float).</summary>
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        /// <summary>마지막 피해가 충격파였는지(충격파로 잡힌 몬스터는 다시 충격파를 내지 않는다).</summary>
        public bool KilledByShockwave { get; private set; }

        /// <summary>처치됨. 골드·경험치·점수가 여기에 붙는다.</summary>
        public static event Action<Monster> Killed;
        /// <summary>지구선에 닿아 사라짐(처치 아님).</summary>
        public static event Action<Monster> Escaped;

        [Header("프리팹(11/29 5단계)")]
        [Tooltip("몸 그림(번쩍임·색 바뀜·네온 폭발에 쓰임). 비우면 이 오브젝트의 그림")]
        [SerializeField] private SpriteRenderer body;
        [Tooltip("켜면 나올 때 그림을 바꾸지 않는다(Animator로 직접 애니메이션할 때). 끄면 데이터의 색 그림 중 하나로")]
        [SerializeField] private bool keepPrefabSprite;
        [Tooltip("이 프리팹의 데이터(편집할 때 맞는 범위 원을 보여 주는 용도. 실제 수치는 데이터에서)")]
        [SerializeField] private MonsterDefinition data;

        /// <summary>프리팹의 몸 그림(없으면 null).</summary>
        public SpriteRenderer Body => body;

        /// <summary>편집할 때: 맞는 범위(노랑)를 원으로 보여 준다. 그림 크기를 바꿔도 판정은 데이터(hitRadiusPx)대로.</summary>
        private void OnDrawGizmosSelected()
        {
            var d = Application.isPlaying && Definition != null ? Definition : data;
            if (d == null) return;
            float ppu = PlayArea.Config != null ? PlayArea.Config.pixelsPerUnit : 16f;
            // 실행 중엔 이 오브젝트 크기 = 데이터 scale이라, 원도 같이 커진다(편집 중엔 1배 그대로)
            Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, d.hitRadiusPx / ppu * transform.lossyScale.x);
        }

        private SpriteRenderer sr;
        private MaterialPropertyBlock block;
        private Action<Monster> release;
        private float flashTimer;
        private float age;
        private float baseX;
        private float wobblePhase;
        private float speedMul = 1f;
        private int chargeState; // 0 접근, 1 멈칫, 2 돌진, 3 돌진 끝(다시 원래 속도)
        private float chargeTrigger; // 이번에 멈칫할 높이(위에서 비율)
        private float shakeX;
        private float appliedShake;
        private float hitShakeUntil; // 맞은 뒤 떨림이 끝나는 실제 시간(역경직 중에도 떤다)
        private float chargeTimer;
        private int patrolDir = 1;
        private bool patrolling;
        private Vector3 baseScale;
        private float patrolY;

        // 튕겨 나가는 중 (UFO에 받히거나 연쇄로 맞음)
        private bool knocked;
        private Vector2 knockVelocity;
        private int chainDamage;
        private int chainDepth;
        private readonly List<Monster> chainHit = new List<Monster>(4);
        private static readonly List<Monster> Scratch = new List<Monster>(64);
        private static int nextOrder;

        /// <summary>내려오는 속도 배율(튜토리얼에서 강조되기 전에 빨리 내려오게). 나올 때 1로.</summary>
        public float ApproachBoost { get; set; } = 1f;

        /// <summary>튕겨 나가는 중이면 true(그동안은 내려오지 않는다).</summary>
        public bool IsKnocked => knocked;

        // ---- 증강 상태(11/28): 얼음(느려짐)·독구름(1초마다 피해) ----
        private static readonly Color FrostTint = new Color(0.6f, 0.85f, 1f);
        private static readonly Color PoisonTint = new Color(0.65f, 1f, 0.5f);
        private float frostLeft;
        private float poisonLeft;
        private float poisonTick;
        private float poisonDamage;
        private bool tinted;

        /// <summary>증강 '느림 광선'·'얼음'이 곱해진 이동 배율.</summary>
        private float AugmentSlow => Mathf.Max(0.1f, 1f - RunAugments.MonsterSlow) * (frostLeft > 0f ? RunAugments.FrostSpeed : 1f);

        /// <summary>증강 '얼음': seconds초 동안 느려진다.</summary>
        public void Freeze(float seconds)
        {
            if (IsAlive && seconds > 0f) frostLeft = Mathf.Max(frostLeft, seconds);
        }

        /// <summary>증강 '독구름': seconds초 동안 1초마다 damage 피해.</summary>
        public void Poison(float damage, float seconds)
        {
            if (!IsAlive || damage <= 0 || seconds <= 0f) return;
            if (poisonLeft <= 0f) poisonTick = 1f;
            poisonLeft = Mathf.Max(poisonLeft, seconds);
            poisonDamage = Mathf.Max(poisonDamage, damage);
        }

        // ---- 보스 능력(11/28): 부하 부르기·좌우 돌진·방패·분열 ----
        /// <summary>분열 보스가 작은 보스를 만들었다(WaveDirector가 보스로 같이 센다).</summary>
        public static event Action<Monster> BossChildSpawned;
        private static readonly Color ShieldTint = new Color(0.45f, 0.8f, 1f);
        private float hpMul = 1f;
        private float summonTimer;
        private int dashState; // 0 오가기, 1 멈칫, 2 옆으로 돌진
        private float dashTimer;
        private int dashDir = 1;
        private float trailTimer;
        private float shieldTimer;
        private float shieldLeft;
        private float shieldRingTimer;

        /// <summary>방패 중(피해 0, 안 밀림).</summary>
        public bool IsShielded => shieldLeft > 0f;

        private int BodyPx => Mathf.RoundToInt(Definition.hitRadiusPx * Definition.scale);

        private void UpdateStatus(float dt)
        {
            if (frostLeft > 0f) frostLeft -= dt;
            if (poisonLeft > 0f)
            {
                poisonLeft -= dt;
                poisonTick -= dt;
                if (poisonTick <= 0f)
                {
                    poisonTick += 1f;
                    TakeHit(poisonDamage, transform.position, false, true);
                    if (!IsAlive) return;
                }
            }
            bool shield = shieldLeft > 0f;
            bool tint = frostLeft > 0f || poisonLeft > 0f || shield;
            if (!tint && !tinted) return;
            tinted = tint;
            sr.color = shield ? ShieldColor() : frostLeft > 0f ? FrostTint : poisonLeft > 0f ? PoisonTint : Color.white;
        }

        public void Setup(SpriteRenderer renderer, Action<Monster> onRelease)
        {
            sr = renderer;
            release = onRelease;
            block = new MaterialPropertyBlock();
            BuildHpBar();
        }

        // ---- 몸 아래 작은 체력 바 (일반 몬스터·운석, 처음 맞았을 때부터 보임. 보스는 위쪽 큰 바가 따로 있다) ----
        private Transform hpBarRoot;
        private SpriteRenderer hpBack;
        private SpriteRenderer hpFill;
        private int hpBarWidthPx;

        private void BuildHpBar()
        {
            var a = GameAssets.Instance;
            hpBarRoot = new GameObject("HpBar").transform;
            hpBarRoot.SetParent(transform, false);
            hpBack = a.CreateSprite("Back", a.pixelSprite, SortOrder.MonsterHpBar, hpBarRoot);
            hpBack.color = new Color(0.04f, 0.03f, 0.1f, 0.9f);
            hpFill = a.CreateSprite("Fill", a.pixelSprite, SortOrder.MonsterHpBar + 1, hpBarRoot);
            hpFill.color = new Color(0.9f, 0.12f, 0.2f);
        }

        /// <summary>바 크기·위치를 이 몬스터에 맞춘다(나올 때). 너비는 몸 크기에 맞춘 정수 픽셀. 처음엔 숨겨 둔다.</summary>
        private void LayoutHpBar()
        {
            hpBarRoot.gameObject.SetActive(false); // 처음 맞을 때 보인다
            if (Definition.kind == MonsterDefinition.Kind.Boss) return;
            var config = PlayArea.Config;
            float scale = Mathf.Max(0.01f, Definition.scale);
            hpBarWidthPx = Mathf.Max(8, Mathf.RoundToInt(Definition.hitRadiusPx * scale * 2f + 2f));
            // 부모(몬스터)의 크기 배율을 되돌려서 화면에서 정확히 이 픽셀 크기로
            hpBarRoot.localScale = Vector3.one / scale;
            hpBarRoot.localPosition = new Vector3(0f, -config.PixelsToUnits(Mathf.Round(Definition.hitRadiusPx * scale + 4f)) / scale, 0f);
            float px = hpBack.sprite.bounds.size.x;
            hpBack.transform.localScale = new Vector3(config.PixelsToUnits(hpBarWidthPx + 2f) / px, config.PixelsToUnits(4f) / px, 1f);
            RefreshHpBar();
        }

        private void RefreshHpBar()
        {
            if (hpFill == null || hpBarWidthPx <= 0 || Definition.kind == MonsterDefinition.Kind.Boss) return;
            var config = PlayArea.Config;
            float px = hpFill.sprite.bounds.size.x;
            int w = MaxHp > 0 ? Mathf.CeilToInt(hpBarWidthPx * Mathf.Clamp01(Hp / MaxHp)) : 0;
            hpFill.gameObject.SetActive(w > 0);
            float left = -hpBarWidthPx * 0.5f;
            hpFill.transform.localScale = new Vector3(config.PixelsToUnits(w) / px, config.PixelsToUnits(2f) / px, 1f);
            hpFill.transform.localPosition = new Vector3(config.PixelsToUnits(left + w * 0.5f), 0f, 0f);
        }

        /// <summary>
        /// 내보낸다. 무리는 같은 흔들림 박자(wobblePhase)를 써서 서로 가까워지지 않게 한다.
        /// hpMultiplier·speedMultiplier는 웨이브가 오를수록 커진다.
        /// </summary>
        public void Spawn(MonsterDefinition def, Vector2 position, float wobblePhase, float hpMultiplier = 1f, float speedMultiplier = 1f)
        {
            Definition = def;
            // 체력 배율이 곱해지면 소수는 올림(09 문서: "기본 탄 몇 발에 죽는지")
            MaxHp = Mathf.Max(1, Mathf.CeilToInt(def.maxHp * hpMultiplier - 0.001f));
            Hp = MaxHp;
            KilledByShockwave = false;
            speedMul = speedMultiplier;
            hpMul = hpMultiplier;
            ApproachBoost = 1f;
            summonTimer = def.summonInterval * 0.6f;
            dashState = 0;
            dashTimer = trailTimer = 0f;
            shieldTimer = shieldLeft = shieldRingTimer = 0f;
            frostLeft = poisonLeft = poisonTick = 0f;
            poisonDamage = 0;
            tinted = false;
            sr.color = Color.white;
            if (!keepPrefabSprite || sr.sprite == null) sr.sprite = def.PickSprite(); // 같은 몬스터도 색이 여러 가지
            // 한 마리마다 다른 그리는 순서: 겹쳐도 서로 깜빡이며 덮지 않는다(나중에 나온 쪽이 앞)
            sr.sortingOrder = def.kind == MonsterDefinition.Kind.Boss ? SortOrder.Boss : SortOrder.Monster + (nextOrder++ % SortOrder.MonsterSlots);
            baseScale = Vector3.one * def.scale;
            transform.localScale = baseScale;
            transform.position = position;
            HitRadius = PlayArea.Config.PixelsToUnits(def.hitRadiusPx) * def.scale;
            baseX = position.x;
            this.wobblePhase = wobblePhase;
            age = 0f;
            chargeState = 0;
            chargeTimer = 0f;
            chargeTrigger = def.chargeTriggerMax > def.chargeTriggerFraction
                ? UnityEngine.Random.Range(def.chargeTriggerFraction, def.chargeTriggerMax) : def.chargeTriggerFraction;
            spawnSpeedMul = speedMultiplier;
            LayoutOrbs();
            SpawnSpecial();
            // 도감: 처음 만난 몬스터·보스 기록(판이 끝날 때 저장된다)
            if (def.kind != MonsterDefinition.Kind.Meteor && !SaveSystem.Data.seenMonsters.Contains(def.name)) SaveSystem.Data.seenMonsters.Add(def.name);
            shakeX = 0f;
            appliedShake = 0f;
            hitShakeUntil = 0f;
            patrolling = false;
            knocked = false;
            knockVelocity = Vector2.zero;
            patrolDir = UnityEngine.Random.value < 0.5f ? -1 : 1;
            SetFlash(0f);
            flashTimer = 0f;
            IsAlive = true;
            LayoutHpBar();
            MonsterRegistry.Active.Add(this);
        }

        private void Update()
        {
            if (!IsAlive) return;
            float dt = Time.deltaTime;
            age += dt;
            UpdateStatus(dt);
            if (!IsAlive) return; // 독으로 죽음
            if (Definition.bossTraits != MonsterDefinition.BossTrait.None) UpdateBossTraits(dt);
            if (Definition.special != MonsterDefinition.Special.None) UpdateSpecial(dt);
            float height = PlayArea.Size.y;

            Vector3 p = transform.position;
            p.x -= appliedShake;
            if (knocked)
            {
                UpdateKnock(ref p, dt);
            }
            else switch (Definition.pattern)
            {
                case MonsterDefinition.MovePattern.Charge:
                    p.y -= ChargeSpeed(height, dt) * speedMul * ApproachBoost * AugmentSlow * dt;
                    break;
                case MonsterDefinition.MovePattern.Patrol:
                    UpdatePatrol(ref p, dt);
                    break;
                case MonsterDefinition.MovePattern.Static:
                    break; // 레레: 벽에 붙어 안 움직인다
                default:
                    p.y -= Definition.speed * speedMul * ApproachBoost * AugmentSlow * height * dt;
                    break;
            }
            if (!knocked && Definition.wobbleAmplitudePx > 0f && chargeState != 2 && !patrolling)
                p.x = baseX + WobbleOffset();
            p.x = PlayArea.ClampX(p.x, HitRadius);
            // 떨림은 보이는 위치에만 더한다(다음 프레임에 뺀다). 맞은 직후엔 좌우로 2픽셀씩 덜덜
            float hit = Time.unscaledTime < hitShakeUntil
                ? (Mathf.FloorToInt(Time.unscaledTime * 60f) % 2 == 0 ? 2f : -2f) * PlayArea.Config.PixelsToUnits(1f)
                : 0f;
            appliedShake = shakeX + hit;
            transform.position = p + new Vector3(appliedShake, 0f, 0f);

            if (orbCount > 0) UpdateOrbs();
            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                SetFlash(flashTimer > 0f ? 1f : 0f);
            }

            // 몸 아래쪽이 지구 표면에 닿으면
            if (p.y - HitRadius * 0.5f <= PlayArea.EarthSurfaceY(p.x)) ReachEarth(p);
        }

        private float WobbleOffset()
        {
            if (Definition.wobbleAmplitudePx <= 0f) return 0f;
            float amp = PlayArea.Config.PixelsToUnits(Definition.wobbleAmplitudePx);
            return Mathf.Sin(age * Definition.wobbleFrequency * Mathf.PI * 2f + wobblePhase) * amp;
        }

        /// <summary>
        /// 튕겨 낸다(UFO 몸통에 받히거나 연쇄로 맞았을 때). velocity는 유닛/초, 몬스터의 knockbackScale이 곱해진다.
        /// 날아가는 동안 다른 몬스터와 부딪히면 damage만큼 피해를 주고 그 몬스터도 튕긴다(depth 단계까지).
        /// </summary>
        public void Knock(Vector2 velocity, int damage, int depth)
        {
            if (!IsAlive || IsShielded) return; // 방패 중엔 안 밀린다
            knockVelocity = velocity * Definition.knockbackScale;
            chainDamage = damage;
            chainDepth = depth;
            chainHit.Clear();
            knocked = knockVelocity.magnitude > PlayArea.Config.PixelsToUnits(PlayArea.Config.knockStopSpeedPx);
            if (Definition.pattern == MonsterDefinition.MovePattern.Charge && chargeState != 0 && chargeState != 3)
            {
                chargeState = 0; // 처음부터 다시 다가와서 멈칫·돌진
                shakeX = 0f;
            }
            if (knocked && dashState != 0)
            {
                dashState = 0; // 좌우 돌진 취소, 다음 돌진까지 처음부터
                dashTimer = 0f;
                shakeX = 0f;
            }
        }

        private void UpdateKnock(ref Vector3 p, float dt)
        {
            var config = PlayArea.Config;
            p += (Vector3)(knockVelocity * dt);
            knockVelocity *= Mathf.Exp(-config.knockDrag * dt);

            // 벽·천장에서 튕김
            if (p.x < PlayArea.Left + HitRadius) { p.x = PlayArea.Left + HitRadius; knockVelocity.x = Mathf.Abs(knockVelocity.x) * 0.6f; }
            if (p.x > PlayArea.Right - HitRadius) { p.x = PlayArea.Right - HitRadius; knockVelocity.x = -Mathf.Abs(knockVelocity.x) * 0.6f; }
            if (p.y > PlayArea.Top - HitRadius) { p.y = PlayArea.Top - HitRadius; knockVelocity.y = -Mathf.Abs(knockVelocity.y) * 0.5f; }

            if (chainDepth > 0 && chainDamage > 0) HitOthers(p);

            if (knockVelocity.magnitude <= config.PixelsToUnits(config.knockStopSpeedPx))
            {
                knocked = false;
                baseX = p.x - WobbleOffset(); // 흔들림이 튀지 않게 이어 붙인다
            }
        }

        /// <summary>연쇄: 날아가다 다른 몬스터와 부딪히면 피해를 주고 그 몬스터도 튕긴다.</summary>
        private void HitOthers(Vector3 p)
        {
            Scratch.Clear();
            Scratch.AddRange(MonsterRegistry.Active);
            for (int i = 0; i < Scratch.Count; i++)
            {
                var o = Scratch[i];
                if (o == this || !o.IsAlive || chainHit.Contains(o)) continue;
                Vector2 d = o.transform.position - p;
                float r = HitRadius + o.HitRadius;
                if (d.sqrMagnitude > r * r) continue;

                chainHit.Add(o);
                o.chainHit.Add(this); // 되받아치지 않게
                Vector2 dir = d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.up;
                if (dir.y < 0.2f) { dir.y = 0.2f; dir.Normalize(); }
                float speed = knockVelocity.magnitude * PlayArea.Config.chainKnockRatio;
                o.TakeHit(chainDamage, (Vector2)p + d * 0.5f);
                if (o.IsAlive) o.Knock(dir * speed, chainDamage, chainDepth - 1);
                knockVelocity *= 0.7f; // 부딪힌 쪽은 조금 느려진다
            }
        }

        private void ReachEarth(Vector3 p)
        {
            if (Definition.kind == MonsterDefinition.Kind.Meteor)
            {
                // 운석은 그냥 지나간다: 지구 피해 없음, 골드만 놓침
                Effects.Hit(p, 0.9f, new Color(0.7f, 0.7f, 0.8f, 0.8f));
            }
            else if (!IsBoss && RunAugments.ShieldsLeft > 0)
            {
                // 증강 '지구 방패': 일반 몬스터를 막아 준다(보스는 못 막음)
                RunAugments.ShieldsLeft--;
                Effects.Ring(p, 22, 0.25f);
                Effects.Hit(p, 1.6f, new Color(0.5f, 0.8f, 1f));
                Sound.Play(Sfx.Hit, 1.5f, 0.8f);
            }
            else
            {
                var session = GameSession.Instance;
                if (session != null && session.Earth != null) session.Earth.TakeDamage(Definition.earthDamage);
                Effects.Hit(p, IsBoss ? 3f : 1.4f, new Color(1f, 0.45f, 0.35f));
            }
            Escaped?.Invoke(this);
            Despawn();
        }

        private float ChargeSpeed(float height, float dt)
        {
            switch (chargeState)
            {
                case 0:
                    float stopY = PlayArea.Top - chargeTrigger * height;
                    if (transform.position.y <= stopY) { chargeState = 1; chargeTimer = 0f; }
                    return Definition.speed * height;
                case 1:
                    chargeTimer += dt;
                    // 멈칫하는 동안 좌우로 1픽셀씩 떨다가(예고) 돌진. 그림 크기는 바꾸지 않는다(도트가 깨짐)
                    float k = Mathf.Clamp01(chargeTimer / Mathf.Max(0.01f, Definition.chargeWindup));
                    shakeX = (Mathf.FloorToInt(chargeTimer * 30f) % 2 == 0 ? 1f : -1f) * PlayArea.Config.PixelsToUnits(1f);
                    if (k >= 1f) { chargeState = 2; shakeX = 0f; chargeTimer = 0f; }
                    return 0f;
                case 2:
                    // 로로: 딱 한 번 chargeDuration초만 빠르게, 그 뒤 원래 속도(0이면 끝까지)
                    chargeTimer += dt;
                    if (Definition.chargeDuration > 0f && chargeTimer >= Definition.chargeDuration) chargeState = 3;
                    return Definition.chargeSpeed * height;
                default:
                    return Definition.speed * height;
            }
        }

        private void UpdatePatrol(ref Vector3 p, float dt)
        {
            float startY = PlayArea.Top - patrolStart * PlayArea.Size.y;
            if (!patrolling)
            {
                p.y -= Definition.speed * speedMul * ApproachBoost * AugmentSlow * PlayArea.Size.y * dt;
                if (p.y <= startY) { patrolling = true; patrolY = p.y; }
                return;
            }
            // 오가는 높이(patrolY)는 아주 천천히 내려온다. 튕겨 올라갔으면 그 높이까지 다시 내려온다
            patrolY -= Definition.patrolDescendSpeed * speedMul * AugmentSlow * PlayArea.Size.y * dt;
            p.y = p.y > patrolY ? Mathf.MoveTowards(p.y, patrolY, Definition.speed * PlayArea.Size.y * dt) : patrolY;
            if (Definition.Has(MonsterDefinition.BossTrait.SideCharge) && UpdateDash(ref p, dt))
            {
                baseX = p.x;
                return;
            }
            p.x += patrolDir * Definition.patrolSpeed * PlayArea.Size.x * dt;
            float limit = PlayArea.Right - HitRadius;
            if (p.x > limit) { p.x = limit; patrolDir = -1; }
            if (p.x < -limit) { p.x = -limit; patrolDir = 1; }
            baseX = p.x;
        }

        // ---------------- 보스 능력 ----------------

        /// <summary>방패·부하 부르기 타이머. 위쪽에서 오가기 시작한 뒤부터 돈다.</summary>
        private void UpdateBossTraits(float dt)
        {
            if (!patrolling) return;
            var d = Definition;
            if (d.Has(MonsterDefinition.BossTrait.Shield))
            {
                if (shieldLeft > 0f)
                {
                    shieldLeft -= dt;
                    shieldRingTimer -= dt;
                    if (shieldLeft > 0f && shieldRingTimer <= 0f)
                    {
                        shieldRingTimer = 0.3f; // 방패 고리가 계속 퍼진다
                        Effects.Ring(transform.position, BodyPx + 8, 0.25f);
                    }
                    if (shieldLeft <= 0f) { shieldLeft = 0f; shieldTimer = 0f; }
                }
                else
                {
                    shieldTimer += dt;
                    if (shieldTimer >= d.shieldInterval)
                    {
                        shieldLeft = d.shieldDuration;
                        shieldRingTimer = 0f;
                        knocked = false; // 날아가던 중이면 그 자리에서 버틴다
                        knockVelocity = Vector2.zero;
                        Effects.Hit(transform.position, 1.4f * d.scale, ShieldTint);
                        Sound.Play(Sfx.Hit, 2.4f, 0.7f);
                    }
                }
            }
            if (d.Has(MonsterDefinition.BossTrait.Summon) && !SceneFlow.IsTutorial)
            {
                summonTimer -= dt;
                if (summonTimer <= 0f)
                {
                    summonTimer = Mathf.Max(1f, d.summonInterval);
                    SummonMinions(d.summonCount);
                }
            }
        }

        /// <summary>방패 색: 하늘색·흰색 깜빡임(끝나기 직전엔 빠르게).</summary>
        private Color ShieldColor()
        {
            float rate = shieldLeft < 0.4f ? 20f : 8f;
            return Mathf.FloorToInt(age * rate) % 2 == 0 ? ShieldTint : Color.white;
        }

        /// <summary>[부하 부르기] 몸 양옆에서 가장 약한 일반 몬스터(목록 첫 번째)를 내보낸다.</summary>
        private void SummonMinions(int count)
        {
            var a = GameAssets.Instance;
            var spawner = MonsterSpawner.Current;
            if (spawner == null || a == null || a.monsters == null || a.monsters.Length == 0 || a.monsters[0] == null) return;
            var minion = a.monsters[0];
            var config = PlayArea.Config;
            int n = Mathf.Max(1, count);
            float minionR = config.PixelsToUnits(minion.hitRadiusPx) * minion.scale;
            float spacing = n > 1 ? (HitRadius * 2f + config.PixelsToUnits(8f)) / (n - 1) : 0f;
            Vector2 c = transform.position;
            Effects.Ring(c, BodyPx + 12, 0.25f);
            Sound.Play(Sfx.Warning, 1.6f, 0.5f);
            int round = SceneFlow.Round;
            float phase = UnityEngine.Random.value * Mathf.PI * 2f;
            for (int i = 0; i < n; i++)
            {
                float x = PlayArea.ClampX(c.x + (i - (n - 1) * 0.5f) * spacing, minionR);
                var m = spawner.SpawnAt(minion, new Vector2(x, c.y - HitRadius * 0.5f), Stages.MonsterHp(round), Stages.MonsterSpeed(round));
                if (m != null) m.wobblePhase = phase;
            }
        }

        /// <summary>[좌우 돌진] 오가다 멈칫(떨림) → 넓은 쪽 벽까지 옆으로 돌진 → 조금 내려온다. 가로 움직임을 맡으면 true.</summary>
        private bool UpdateDash(ref Vector3 p, float dt)
        {
            var d = Definition;
            float limit = PlayArea.Right - HitRadius;
            switch (dashState)
            {
                case 0:
                    dashTimer += dt;
                    if (dashTimer < d.dashInterval) return false;
                    dashState = 1;
                    dashTimer = 0f;
                    dashDir = p.x <= 0f ? 1 : -1; // 넓은 쪽으로
                    return true;
                case 1:
                    dashTimer += dt;
                    shakeX = (Mathf.FloorToInt(dashTimer * 30f) % 2 == 0 ? 1f : -1f) * PlayArea.Config.PixelsToUnits(1f);
                    if (dashTimer >= d.dashWindup)
                    {
                        dashState = 2;
                        shakeX = 0f;
                        trailTimer = 0f;
                        Sound.Play(Sfx.Dash, 0.6f);
                    }
                    return true;
                default:
                    p.x += dashDir * d.dashSpeed * AugmentSlow * PlayArea.Size.x * dt;
                    trailTimer -= dt;
                    if (trailTimer <= 0f)
                    {
                        trailTimer = 0.05f; // 잔상
                        Effects.Ghost(sr.sprite, p, Quaternion.identity, baseScale, new Color(1f, 1f, 1f, 0.35f), 0.15f, false, SortOrder.Boss - 1);
                    }
                    if (dashDir > 0 ? p.x >= limit : p.x <= -limit)
                    {
                        p.x = Mathf.Clamp(p.x, -limit, limit);
                        dashState = 0;
                        dashTimer = 0f;
                        patrolDir = -dashDir;
                        patrolY -= PlayArea.Config.PixelsToUnits(d.dashStepPx); // 벽에 쿵 → 조금 내려온다
                        Effects.Hit(new Vector2(p.x + dashDir * HitRadius, p.y), 1.2f * d.scale, new Color(1f, 0.8f, 0.5f));
                        Sound.Play(Sfx.Land, 0.7f);
                    }
                    return true;
            }
        }

        /// <summary>[분열] 잡힌 자리에서 작은 보스들이 양옆으로 튀어 나온다(이 몬스터는 이미 풀에 돌아간 뒤라 static).</summary>
        private static void SpawnSplit(MonsterDefinition parent, Vector2 center, float hpMultiplier, float speedMultiplier)
        {
            var spawner = MonsterSpawner.Current;
            var child = parent.splitInto;
            if (spawner == null || child == null || child == parent) return;
            var config = PlayArea.Config;
            int n = Mathf.Max(1, parent.splitCount);
            float r = config.PixelsToUnits(child.hitRadiusPx) * child.scale;
            Effects.Ring(center, Mathf.RoundToInt(parent.hitRadiusPx * parent.scale) + 20, 0.3f);
            for (int i = 0; i < n; i++)
            {
                float side = n == 1 ? 0f : i / (float)(n - 1) * 2f - 1f; // -1 ~ 1
                // 분열한 작은 보스는 마리당 3방(11/29), 라라 같은 일반 몬스터는 부모 배율 그대로
                float mul = child.kind == MonsterDefinition.Kind.Boss ? Stages.BossChildHits / (float)Mathf.Max(1, child.maxHp) : hpMultiplier;
                var m = spawner.SpawnAt(child, new Vector2(PlayArea.ClampX(center.x + side * r, r), center.y), mul, speedMultiplier);
                if (m == null) continue;
                m.patrolDir = side < 0f ? -1 : 1;
                if (child.kind == MonsterDefinition.Kind.Boss)
                {
                    m.Knock(new Vector2(side * 1.5f, 1f).normalized * config.PixelsToUnits(config.knockSpeedPx), 0, 0);
                    BossChildSpawned?.Invoke(m);
                }
                else
                {
                    // 일반 몬스터(라라)는 양옆으로 살짝만 튕겨 나간다
                    m.Knock(new Vector2(side * 2f, 1f).normalized * config.PixelsToUnits(config.knockSpeedPx) * 0.35f, 0, 0);
                }
            }
        }

        // ================= 특수 능력 (11/29, 09 문서): 수수·투투·레레·고고 =================
        private float shotTimer;      // 수수·레레: 다음 투사체까지
        private int legStage;         // 레레: 다리 단계 1(짧음)~3(최대) = 체력
        private float legTimer;       // 레레: 다음 단계까지
        private int wallSide;         // 레레: 붙은 벽(-1 왼쪽, 1 오른쪽)
        private float patrolStart;    // 오가기 시작 높이(위에서 비율, 나올 때 정함)
        private float lightAccum;     // 고고: 라이트로 모인 피해(0.5씩 나눠 준다)
        private bool lightHitting;    // 고고: 지금 피해가 라이트에서 온 것인지
        private SpriteRenderer[] legs = new SpriteRenderer[0];

        public MonsterDefinition.Special Special => Definition != null ? Definition.special : MonsterDefinition.Special.None;
        /// <summary>고고: 총알이 통과하고 라이트로만 피해.</summary>
        public bool IsGhost => Special == MonsterDefinition.Special.Ghost;

        private void SpawnSpecial()
        {
            var d = Definition;
            patrolStart = d.patrolStartMax > d.patrolStartFraction
                ? UnityEngine.Random.Range(d.patrolStartFraction, d.patrolStartMax) : d.patrolStartFraction;
            // 머무는 몬스터·보스는 어느 UFO로든 맞힐 수 있는 높이까지 내려온다(11/29 규칙)
            patrolStart = Mathf.Max(patrolStart, UfoTypes.MinHoverFromTop(d.hitRadiusPx * d.scale));
            shotTimer = d.shotInterval * UnityEngine.Random.Range(0.5f, 1f);
            lightAccum = 0f;
            lightHitting = false;
            if (d.special == MonsterDefinition.Special.Ghost) sr.color = new Color(1f, 1f, 1f, d.ghostAlpha);
            legStage = 0;
            sr.flipX = false;
            if (d.special == MonsterDefinition.Special.Tentacle)
            {
                // 체력 = 다리 단계(배율 무시, 09 문서). 짧은 다리로 태어난다
                legStage = 1;
                MaxHp = 3f;
                Hp = 1f;
                legTimer = d.legStepSeconds;
                wallSide = transform.position.x < 0f ? -1 : 1;
                anchorX = wallSide < 0 ? PlayArea.Left : PlayArea.Right;
                sr.flipX = false;
                if (legs.Length == 0)
                {
                    // [0~2] 벽을 붙잡은 짧은 다리 3개, [3] 벽에서 머리까지 늘어나는 목
                    var a = GameAssets.Instance;
                    legs = new SpriteRenderer[4];
                    for (int i = 0; i < legs.Length; i++)
                    {
                        legs[i] = a.CreateSprite(i < 3 ? "Leg" : "Neck", a.pixelSprite, sr.sortingOrder - 1, transform);
                        legs[i].color = i < 3 ? new Color(0.95f, 0.5f, 0.75f) : new Color(0.8f, 0.4f, 0.62f);
                    }
                }
            }
            for (int i = 0; i < legs.Length; i++) legs[i].gameObject.SetActive(legStage > 0);
            LayoutLegs();
        }

        private float anchorX; // 레레가 붙은 벽의 x(월드)

        /// <summary>레레가 가장 길게 뻗었을 때 벽에서 머리 바깥 끝까지(기준 픽셀) = 너비 25%.</summary>
        private float MaxLegPx => Mathf.Round(Definition.legMaxFraction * PlayArea.Config.playAreaPixels.x);

        /// <summary>
        /// 단계별 목 길이(기준 픽셀). 11/29 사용자 결정: 다리는 벽을 붙잡고 **머리가 목을 늘리며 가운데로 뻗어 나온다**.
        /// 짧음 0 · 중간 12 · 최대 = 머리 바깥 끝이 벽에서 25%.
        /// </summary>
        private float NeckPx(int stage) => stage >= 3 ? Mathf.Max(0f, MaxLegPx - 2f * Mathf.Round(Definition.hitRadiusPx)) : stage == 2 ? 12f : 0f;

        /// <summary>머리(=이 몬스터 위치)가 있어야 할 x: 벽 + 머리 반지름 + 목.</summary>
        private float HeadTargetX => anchorX - wallSide * PlayArea.Config.PixelsToUnits(Mathf.Round(Definition.hitRadiusPx) + NeckPx(legStage));

        /// <summary>머리를 목표 자리로 천천히(초당 40픽셀) 뻗거나 줄인다. 1픽셀 단위.</summary>
        private void MoveHead(float dt)
        {
            var config = PlayArea.Config;
            var p = transform.position;
            float x = Mathf.MoveTowards(p.x - appliedShake, HeadTargetX, config.PixelsToUnits(40f) * dt);
            float one = config.PixelsToUnits(1f);
            p.x = Mathf.Round(x / one) * one + appliedShake;
            transform.position = p;
            LayoutLegs();
        }

        /// <summary>벽 쪽(머리 뒤)으로 목을 잇고, 벽에 다리 3개를 붙인다. 1픽셀 단위.</summary>
        private void LayoutLegs()
        {
            if (legs.Length < 4 || legStage <= 0) return;
            var config = PlayArea.Config;
            float px = GameAssets.Instance.pixelSprite.bounds.size.x;
            float s = Definition.scale;
            float r = Mathf.Round(Definition.hitRadiusPx);
            // 머리 가운데에서 벽까지(기준 픽셀)
            float toWall = Mathf.Abs(anchorX - (transform.position.x - appliedShake)) * config.pixelsPerUnit;
            float neck = Mathf.Max(0f, toWall - r);
            int back = wallSide; // 벽 쪽 방향
            // 목: 머리 가장자리 ~ 벽(굵기 5)
            var n = legs[3];
            n.gameObject.SetActive(neck > 1f);
            n.transform.localScale = new Vector3(config.PixelsToUnits(Mathf.Max(1f, neck)) / px / s, config.PixelsToUnits(5f) / px / s, 1f);
            n.transform.localPosition = new Vector3(config.PixelsToUnits(back * (r + neck * 0.5f)) / s, config.PixelsToUnits(1f) / s, 0f);
            // 벽을 붙잡은 다리: 벽에서 4픽셀, 위·가운데·아래
            for (int i = 0; i < 3; i++)
            {
                float y = (i - 1) * 5f;
                legs[i].transform.localScale = new Vector3(config.PixelsToUnits(4f) / px / s, config.PixelsToUnits(2f) / px / s, 1f);
                legs[i].transform.localPosition = new Vector3(config.PixelsToUnits(back * (toWall - 2f)) / s, config.PixelsToUnits(y) / s, 0f);
            }
        }

        /// <summary>레레를 최대로 뻗으면 목이 그 길(벽 ~ 머리)을 막아 총알이 못 지나간다(머리는 맞힐 수 있음).</summary>
        private bool LegsBlock(Vector2 p, float r)
        {
            if (Special != MonsterDefinition.Special.Tentacle || legStage < 3) return false;
            var config = PlayArea.Config;
            Vector2 c = transform.position;
            float head = config.PixelsToUnits(Definition.hitRadiusPx);
            float dxFromWall = (p.x - anchorX) * -wallSide;            // 벽에서 가운데 쪽으로 양수
            float headInner = Mathf.Abs(c.x - anchorX) - head;          // 머리 안쪽 가장자리까지
            return dxFromWall >= 0f && dxFromWall < headInner && Mathf.Abs(p.y - c.y) < config.PixelsToUnits(4f) + r;
        }

        private void UpdateSpecial(float dt)
        {
            var d = Definition;
            switch (d.special)
            {
                case MonsterDefinition.Special.Shooter:
                    if (!patrolling) return;
                    shotTimer -= dt;
                    if (shotTimer > 0f) return;
                    shotTimer = d.shotInterval;
                    MonsterShots.Throw((Vector2)transform.position - new Vector2(0f, HitRadius), Vector2.down, d.shotSpeed, d.shotDamage);
                    if (sr != null) Effects.Hit((Vector2)transform.position - new Vector2(0f, HitRadius), 0.6f, new Color(1f, 0.45f, 0.35f));
                    break;
                case MonsterDefinition.Special.Tentacle:
                    MoveHead(dt); // 단계에 맞춰 머리를 뻗거나 줄인다
                    if (legStage < 3)
                    {
                        legTimer -= dt;
                        if (legTimer <= 0f)
                        {
                            legTimer = d.legStepSeconds;
                            legStage++;
                            Hp = legStage;
                            LayoutLegs();
                            RefreshHpBar();
                            Effects.Ring(transform.position, BodyPx + 6, 0.15f, new Color(0.95f, 0.5f, 0.75f));
                        }
                    }
                    shotTimer -= dt;
                    if (shotTimer <= 0f)
                    {
                        var iv = d.legThrowIntervals;
                        shotTimer = iv != null && iv.Length > 0 ? iv[Mathf.Clamp(legStage - 1, 0, iv.Length - 1)] : 3f;
                        // 지구 쪽으로, 살짝 가운데로
                        MonsterShots.Throw(transform.position, new Vector2(-wallSide * 0.3f, -1f), d.shotSpeed, d.shotDamage);
                    }
                    break;
            }
        }

        /// <summary>
        /// [고고] UFO 라이트에 비춰지는 동안 부른다(11/29 사용자 결정). 모두 lightKillSeconds(2.5초) 비추면 터진다.
        /// 빛 밖에 나가면 그동안 모은 시간은 그대로(멈춤), 방패가 빛을 막으면 ResetLight()로 0.
        /// 모일수록 점점 밝고 진해지고(반투명 → 불투명·하얗게), 살짝 떤다.
        /// </summary>
        public void TakeLight(float dt)
        {
            if (!IsAlive || !IsGhost) return;
            float need = Mathf.Max(0.1f, Definition.lightKillSeconds);
            lightAccum += dt;
            ShowLightProgress(Mathf.Clamp01(lightAccum / need));
            if (lightAccum < need) return;
            lightHitting = true;
            TakeHit(Hp, transform.position, false, false);
            lightHitting = false;
        }

        /// <summary>[고고 방패] 방패가 라이트를 막았다 → 모은 시간 0(하늘색 반짝).</summary>
        public void ResetLight()
        {
            if (!IsAlive || !IsGhost || lightAccum <= 0f) return;
            lightAccum = 0f;
            ShowLightProgress(0f);
            Effects.Hit(transform.position, 0.8f, new Color(0.6f, 0.85f, 1f));
        }

        private void ShowLightProgress(float k)
        {
            float a = Mathf.Lerp(Definition.ghostAlpha, 1f, k);
            sr.color = new Color(1f, 1f, Mathf.Lerp(1f, 0.75f, k), a); // 비출수록 진하고 노르스름하게
            if (k > 0f) hitShakeUntil = Time.unscaledTime + 0.05f * k; // 거의 다 됐을수록 더 떤다
        }

        /// <summary>[고고 방패] 라이트(빛줄기 시작점 apex)를 방패 조각이 가리는지: 조각이 고고보다 가깝고 같은 방향이면.</summary>
        public bool OrbsBlockLight(Vector2 apex)
        {
            if (orbCount == 0) return false;
            Vector2 toMe = (Vector2)transform.position - apex;
            float myDist = toMe.magnitude;
            float orbR = PlayArea.Config.PixelsToUnits(Definition.shieldOrbRadiusPx + 1f);
            for (int i = 0; i < orbCount; i++)
            {
                Vector2 toOrb = OrbPosition(i) - apex;
                float d = toOrb.magnitude;
                if (d >= myDist || d < 0.001f) continue;
                float angle = Vector2.Angle(toMe, toOrb) * Mathf.Deg2Rad;
                if (angle < Mathf.Atan2(orbR, d)) return true;
            }
            return false;
        }

        /// <summary>[투투] 죽을 때 터짐: 반지름 안 몬스터(같은 편 포함)에 피해 + 지구 쪽 부채꼴 투사체. 폭발로 잡혀도 콤보 +1.</summary>
        private static void Explode(MonsterDefinition def, Vector2 center)
        {
            var color = new Color(1f, 0.55f, 0.25f);
            Effects.Ring(center, Mathf.RoundToInt(def.explodeRadiusPx), 0.25f, color, true);
            Effects.Hit(center, 2.2f, color, true);
            Effects.Burst(center, 18, 1.4f, 0, color, true);
            Sound.Play(Sfx.MeteorBreak, 0.8f);
            float r = PlayArea.Config.PixelsToUnits(def.explodeRadiusPx);
            var list = new List<Monster>(MonsterRegistry.Active); // 터짐이 터짐을 부를 수 있어 따로 복사
            foreach (var o in list)
            {
                if (!o.IsAlive || o.Kind == MonsterDefinition.Kind.Meteor) continue;
                float rr = r + o.HitRadius;
                if (((Vector2)o.transform.position - center).sqrMagnitude > rr * rr) continue;
                o.TakeHit(def.explodeDamage, o.transform.position, false, false, true);
            }
            int n = Mathf.Max(0, def.explodeShots);
            for (int i = 0; i < n; i++)
            {
                float a = n == 1 ? 0f : Mathf.Lerp(-35f, 35f, i / (float)(n - 1)); // 11/29: 더 넓게 벌어짐
                Vector2 dir = Quaternion.Euler(0f, 0f, a) * Vector2.down;
                // 처음부터 부채꼴로 벌어진 자리에서(한 점에 겹쳐 '여러 번 맞혀야 하는 하나'처럼 보이지 않게)
                MonsterShots.Throw(center + dir * PlayArea.Config.PixelsToUnits(8f), dir, def.shotSpeed, def.shotDamage);
            }
        }

        // ---- 방패 조각(11/29 푸푸): 몸 주위를 돌며 총알을 막는다. 안 부서지고 관통 증강도 못 뚫음 ----
        private SpriteRenderer[] orbs = new SpriteRenderer[0];
        private int orbCount;
        private float spawnSpeedMul = 1f;

        /// <summary>나올 때 방패 조각을 몬스터에 맞춘다(없는 몬스터는 숨김).</summary>
        private void LayoutOrbs()
        {
            // 11/29: 방패는 많아야 1개(옛 데이터에 3이 남아 있어도)
            orbCount = Definition.shieldOrbs > 0 && Definition.shieldOrbSprite != null ? 1 : 0;
            if (orbs.Length < orbCount)
            {
                var a = GameAssets.Instance;
                var grown = new SpriteRenderer[orbCount];
                for (int i = 0; i < orbs.Length; i++) grown[i] = orbs[i];
                for (int i = orbs.Length; i < orbCount; i++)
                    grown[i] = a.CreateSprite("ShieldOrb", null, SortOrder.MonsterHpBar - 1, transform);
                orbs = grown;
            }
            for (int i = 0; i < orbs.Length; i++)
            {
                bool on = i < orbCount;
                orbs[i].gameObject.SetActive(on);
                if (!on) continue;
                orbs[i].sprite = Definition.shieldOrbSprite;
                orbs[i].transform.localScale = Vector3.one / Mathf.Max(0.01f, Definition.scale);
            }
            UpdateOrbs();
        }

        /// <summary>조각 i의 월드 위치(몸 가운데 기준, 1픽셀 단위로 맞춤).</summary>
        private Vector2 OrbPosition(int i)
        {
            var config = PlayArea.Config;
            float angle = age * Mathf.PI * 2f / Mathf.Max(0.1f, Definition.shieldOrbPeriod) + i * Mathf.PI * 2f / orbCount;
            float r = config.PixelsToUnits(Definition.shieldOrbitPx * Definition.scale);
            float one = config.PixelsToUnits(1f);
            Vector2 off = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
            off = new Vector2(Mathf.Round(off.x / one) * one, Mathf.Round(off.y / one) * one);
            return (Vector2)transform.position + off;
        }

        private void UpdateOrbs()
        {
            for (int i = 0; i < orbCount; i++) orbs[i].transform.position = OrbPosition(i);
        }

        /// <summary>이 자리(반지름 r)의 총알을 방패 조각이 막는지(푸푸 같은 방패형).</summary>
        public bool BlocksBullet(Vector2 p, float r)
        {
            if (!IsAlive) return false;
            if (LegsBlock(p, r)) return true; // 레레 최대 다리
            if (orbCount == 0) return false;
            float rr = r + PlayArea.Config.PixelsToUnits(Definition.shieldOrbRadiusPx);
            for (int i = 0; i < orbCount; i++)
                if ((OrbPosition(i) - p).sqrMagnitude <= rr * rr) return true;
            return false;
        }

        /// <summary>총알에 맞으면 위로 살짝 밀린다(11/29: 박치기처럼 튕겨 나가지 않음). 단단할수록 덜.</summary>
        public void Push(float px)
        {
            if (!IsAlive || IsShielded || px <= 0f || knocked || Definition.pattern == MonsterDefinition.MovePattern.Static) return;
            var p = transform.position;
            p.y = Mathf.Min(PlayArea.Top + HitRadius, p.y + PlayArea.Config.PixelsToUnits(px) * Definition.knockbackScale);
            transform.position = p;
            if (patrolling) patrolY = Mathf.Max(patrolY, p.y - PlayArea.Config.PixelsToUnits(px));
        }

        /// <summary>너무 가까운 몬스터와 벌어지도록 옆으로 민다.</summary>
        public void Shift(float dx)
        {
            if (!IsAlive || dx == 0f || Definition.pattern == MonsterDefinition.MovePattern.Static) return; // 레레는 벽에 고정
            baseX = PlayArea.ClampX(baseX + dx, HitRadius);
            var p = transform.position;
            p.x = PlayArea.ClampX(p.x + dx, HitRadius);
            transform.position = p;
        }

        /// <param name="quiet">독 피해처럼 자잘한 피해: 역경직·화면 흔들림 없이</param>
        /// <param name="shockwave">충격파 피해(이걸로 잡히면 충격파를 다시 내지 않는다)</param>
        public void TakeHit(float damage, Vector2 hitPoint, bool crit = false, bool quiet = false, bool shockwave = false)
        {
            if (!IsAlive) return;
            if (IsGhost && !lightHitting) return; // 고고: 총알·충격파·폭발은 통과, 라이트로만
            if (Special == MonsterDefinition.Special.Tentacle) { damage = 2f; crit = false; } // 레레: 맞을 때마다 다리 두 단계(최대 다리 = 두 방, 11/29)
            if (shieldLeft > 0f)
            {
                // 방패: 피해 0, "깡" 소리와 하늘색 불꽃만(독 같은 자잘한 피해는 조용히 막힘)
                if (quiet) return;
                Effects.Hit(hitPoint, 0.7f, ShieldTint);
                Effects.Ring(transform.position, BodyPx + 6, 0.12f);
                Sound.Play(Sfx.Hit, 2.6f, 0.8f);
                return;
            }
            Hp -= damage;
            if (Hp < 0.001f) Hp = 0f; // 0.7 + 0.3 같은 소수 오차로 살아남지 않게
            if (legStage > 0) { legStage = Mathf.CeilToInt(Hp); legTimer = Definition.legStepSeconds; LayoutLegs(); }
            KilledByShockwave = shockwave;
            flashTimer = FlashTime;
            SetFlash(1f);
            // 타격감: 맞은 몬스터 가운데에서 반짝·흰 파편·충격파, 피해 숫자, 몬스터 떨림,
            // 역경직·화면 흔들림·진동(HitFeedback), 한 번 날아가는 동안 맞힐수록 올라가는 음(콤보)
            Vector2 center = transform.position;
            float pitch = quiet ? 1.3f : HitFeedback.HitPitch();
            hitShakeUntil = Time.unscaledTime + (IsBoss ? 0.16f : 0.12f);
            Effects.Hit(center, quiet ? 0.5f : 0.8f, quiet ? PoisonTint : NeonGlow.CurrentColor, !quiet); // 맞을 때 번쩍임도 콤보 단계 색 네온
            Effects.DamageNumber(center + new Vector2(0f, HitRadius + PlayArea.Config.PixelsToUnits(4f)), damage,
                crit ? new Color(1f, 0.45f, 0.2f) : quiet && Hp > 0 ? PoisonTint : Hp > 0 ? Color.white : new Color(1f, 0.9f, 0.4f)); // 치명타는 주황, 독은 연두
            if (Hp > 0 && !quiet)
            {
                Color tierColor = NeonGlow.CurrentColor; // 11/29: 맞음·처치 효과도 콤보 단계 색
                Effects.Burst(center, IsBoss ? 14 : 12, 1f, 0, tierColor, true);
                Effects.Ring(center, Mathf.RoundToInt(Definition.hitRadiusPx * Definition.scale) + 8, 0.15f, tierColor, true);
                HitFeedback.Hit(false, IsBoss);
            }
            if (Definition.kind != MonsterDefinition.Kind.Boss) hpBarRoot.gameObject.SetActive(true); // 처음 맞으면 나타남
            RefreshHpBar();
            if (Hp > 0)
            {
                Sound.Play(Sfx.Hit, pitch, quiet ? 0.4f : 1f);
                return;
            }
            if (Definition.kind == MonsterDefinition.Kind.Meteor) Sound.Play(Sfx.MeteorBreak, pitch);
            else Sound.Play(Sfx.Kill, IsBoss ? 0.6f : pitch);

            // 처치: 한 프레임 2배로 하얗게 커졌다가 → 큰 파편(몇 개는 지구 쪽으로 떨어지며 남음) + 큰 충격파
            // 처치 효과 색: 운석은 그대로(금빛·흰색), 몬스터·보스는 콤보 단계 색(하늘색 → 연노랑 → 연분홍 → 연보라)
            // 콤보 색 네온 폭발(몬스터·보스·운석 모두 같은 효과, 11/29 사용자 결정) + 펑펑펑
            Effects.NeonKill(sr.sprite, center, Definition.scale, Definition.hitRadiusPx * Definition.scale, IsBoss);
            HitFeedback.Hit(true, IsBoss);
            var def = Definition; // 풀에 돌아간 뒤 다른 몬스터로 다시 쓰일 수 있어 미리 챙긴다
            float mul = hpMul;
            float speed = spawnSpeedMul;
            if (def.kind != MonsterDefinition.Kind.Meteor) Combo.AddKill(); // 처치 1번 = 콤보 +1 (점수보다 먼저)
            Killed?.Invoke(this);
            Despawn();
            if (def.kind != MonsterDefinition.Kind.Meteor && !shockwave)
            {
                // 증강 충격파와 콤보 충격파는 따로 터진다. 충격파로 잡힌 몬스터는 다시 내지 않는다
                Shockwave(center);
                Combo.Shockwave(center);
            }
            if (def.special == MonsterDefinition.Special.Exploder) Explode(def, center); // 투투: 무엇으로 잡혀도 터진다
            if (def.Has(MonsterDefinition.BossTrait.Split)) SpawnSplit(def, center, mul, 1f);
            else if (def.kind == MonsterDefinition.Kind.Monster && def.splitInto != null) SpawnSplit(def, center, mul, speed); // 라라: 큰 → 중간 2 → 작은 4
        }

        private static bool inShockwave;
        private static readonly List<Monster> ShockScratch = new List<Monster>(64); // 연쇄 중에 불려도 Scratch를 망가뜨리지 않게 따로

        /// <summary>증강 '충격파': 잡은 자리 주변 몬스터에게 피해(충격파로 잡은 몬스터는 또 터지지 않음).</summary>
        private static void Shockwave(Vector2 center)
        {
            if (inShockwave || RunAugments.ShockwaveDamage <= 0) return;
            Blast(center, RunAugments.ShockwaveRadiusPx, RunAugments.ShockwaveDamage, new Color(1f, 0.6f, 0.3f));
        }

        /// <summary>
        /// 잡은 자리 반지름 radiusPx 안의 몬스터(운석 빼고, 보스 포함)에게 damage 피해. 증강 충격파·콤보 충격파가 같이 쓴다.
        /// 이걸로 잡힌 몬스터는 충격파를 다시 내지 않는다.
        /// </summary>
        public static void Blast(Vector2 center, float radiusPx, float damage, Color color)
        {
            if (inShockwave || damage <= 0f || radiusPx <= 0f) return;
            var config = PlayArea.Config;
            float r = config.PixelsToUnits(radiusPx);
            Effects.Ring(center, Mathf.RoundToInt(radiusPx), 0.22f, color, true);
            Effects.Hit(center, 1.2f, color, true);
            inShockwave = true;
            try
            {
                ShockScratch.Clear();
                ShockScratch.AddRange(MonsterRegistry.Active);
                for (int i = 0; i < ShockScratch.Count; i++)
                {
                    var o = ShockScratch[i];
                    if (!o.IsAlive || o.Definition.kind == MonsterDefinition.Kind.Meteor) continue;
                    float rr = r + o.HitRadius;
                    Vector2 d = (Vector2)o.transform.position - center;
                    if (d.sqrMagnitude > rr * rr) continue;
                    o.TakeHit(damage, (Vector2)o.transform.position, false, false, true);
                }
            }
            finally { inShockwave = false; }
        }

        private void Despawn()
        {
            if (!IsAlive) return;
            IsAlive = false;
            MonsterRegistry.Active.Remove(this);
            release(this);
        }

        private void SetFlash(float amount)
        {
            // GetPropertyBlock으로 읽어 오면 그때 그림(_MainTex)까지 붙어 와서, 풀에서 다른 몬스터로 다시 쓸 때
            // 예전 그림판 전체가 찌그러져 덮였다(11/27 "깨져 보이는 몬스터"). 번쩍임 값만 새로 넣는다.
            block.Clear();
            block.SetFloat(FlashId, amount);
            sr.SetPropertyBlock(block);
        }

        private void OnDisable()
        {
            if (IsAlive)
            {
                IsAlive = false;
                MonsterRegistry.Active.Remove(this);
            }
        }
    }
}
