using System;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 지구. 이 게임에서 체력이 있는 건 지구뿐이다. 0이 되면 판이 끝난다.
    /// 그림은 판이 시작할 때 스스로 도는 큰 지구(EarthGlobe)를 만들어 쓴다.
    /// </summary>
    public sealed class Earth : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private SquashStretch visual;

        public int MaxHp { get; private set; }
        public int Hp { get; private set; }

        /// <summary>(현재 체력, 최대 체력)</summary>
        public event Action<int, int> HpChanged;
        public event Action Died;

        private float hurtTimer;
        private float turretTimer;

        private void Awake()
        {
            if (spriteRenderer == null)
            {
                var globe = EarthGlobe.CreateHorizon("Globe", transform, SortOrder.Earth, PlayArea.Bottom);
                spriteRenderer = globe.GetComponent<SpriteRenderer>();
            }
            MaxHp = Mathf.Max(1, PlayArea.Config.earthMaxHp + JobTypes.Current.earthHp); // 정비사는 더 튼튼
            Hp = MaxHp;
        }

        private void Start() => HpChanged?.Invoke(Hp, MaxHp);

        public void TakeDamage(int amount)
        {
            if (Hp <= 0 || amount <= 0) return;
            Hp = Mathf.Max(SceneFlow.IsTutorial ? 1 : 0, Hp - amount); // 튜토리얼에서는 지구가 함락되지 않는다
            hurtTimer = 0.15f;
            Sound.Play(Sfx.EarthHurt);
            HitFeedback.EarthHurt();
            if (visual != null) visual.Punch(0.12f);
            HpChanged?.Invoke(Hp, MaxHp);
            if (Hp == 0) Died?.Invoke();
        }

        public void Heal(int amount)
        {
            if (Hp <= 0 || amount <= 0) return;
            Hp = Mathf.Min(MaxHp, Hp + amount);
            HpChanged?.Invoke(Hp, MaxHp);
        }

        private void Update()
        {
            UpdateTurret(Time.deltaTime);
            if (spriteRenderer == null) return;
            if (hurtTimer > 0f) hurtTimer -= Time.unscaledDeltaTime;
            spriteRenderer.color = hurtTimer > 0f ? new Color(1f, 0.55f, 0.55f) : Color.white;
        }

        /// <summary>증강 '지구 포탑'(11/28): 5초마다 지구에 가장 가까운 몬스터(운석 빼고)를 쏜다.</summary>
        private void UpdateTurret(float dt)
        {
            if (RunAugments.TurretDamage <= 0 || Hp <= 0) { turretTimer = 0f; return; }
            var session = GameSession.Instance;
            if (session != null && !session.IsPlaying) return;
            turretTimer += dt;
            if (turretTimer < RunAugments.TurretInterval) return;

            Monster target = null;
            float best = float.MaxValue;
            var active = MonsterRegistry.Active;
            for (int i = 0; i < active.Count; i++)
            {
                var m = active[i];
                if (!m.IsAlive || m.Kind == MonsterDefinition.Kind.Meteor) continue;
                Vector2 mp = m.transform.position;
                float h = mp.y - PlayArea.EarthSurfaceY(mp.x);
                if (h < best) { best = h; target = m; }
            }
            if (target == null) return; // 몬스터가 나오면 바로 쏜다
            turretTimer = 0f;

            // 지구 표면에서 몬스터까지 하늘색 점이 이어지는 짧은 광선
            Vector2 to = target.transform.position;
            Vector2 from = new Vector2(to.x, PlayArea.EarthSurfaceY(to.x));
            var beam = new Color(0.5f, 0.95f, 1f);
            for (int k = 0; k <= 5; k++) Effects.Hit(Vector2.Lerp(from, to, k / 6f), 0.35f, beam);
            Effects.Ring(to, 10, 0.15f);
            target.TakeHit(RunAugments.TurretDamage, to);
        }
    }
}
