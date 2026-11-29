using System;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 플레이어 UFO (11/29 조작 변경, 07 문서: 박치기 대신 좌우 이동 + 자동 발사). 체력은 없다.
    /// - 이동(11/29 2차): 왼쪽 조이스틱(MoveButtons)으로 좌우만, 기울인 만큼 빠르게. 움직일 때 통통 튄다.
    /// - 공격(11/29 2차): 오른쪽 발사 버튼을 누르고 있는 동안 정해진 간격으로 위로 쏜다.
    /// - 콤보(11/29 2차): 한 번 쏜 탄(3갈래면 3발 묶음)이 아무것도 못 맞히고 사라지면 콤보가 끊긴다(Bullets.Volley).
    /// - 장전: 탄창이 비면 자동 장전(UFO 아래 장전 바, 끝나면 "철컥").
    /// 탄 모양·피해·간격·탄창·장전 시간은 UFO 종류(UfoTypes)마다 다르고, 직업·증강이 더한다.
    /// (박치기 버전은 git 브랜치 ram-version에 남겨 둠: 나중 '통통형' UFO 후보)
    /// </summary>
    public sealed class UfoController : MonoBehaviour
    {
#pragma warning disable 0169
        [SerializeField] private TapInput input; // 옛 새총 조작용(장면 연결 유지, 지금은 안 씀)
#pragma warning restore 0169
        [SerializeField] private SquashStretch visual;

        // ---- 판 안 증강으로 바뀌는 값 (판마다 초기화) ----
        /// <summary>총알 피해 +(증강 '탄 피해'·직업 '사수').</summary>
        public float DamageBonus { get; set; }
        /// <summary>연사 +비율(0.15 = 15% 빨리 쏨). 발사 간격 = 기본 / (1 + 이 값).</summary>
        public float FireRateBonus { get; set; }
        /// <summary>탄 크기 +비율(0.3 = 30% 큼, 판정도).</summary>
        public float BulletSizeBonus { get; set; }
        /// <summary>관통 +(증강 '관통').</summary>
        public int PierceBonus { get; set; }
        /// <summary>벽·천장에 튕기는 횟수(증강 '벽 반사 탄').</summary>
        public int WallBounces { get; set; }
        /// <summary>탄창 +(증강 '탄창').</summary>
        public int MagazineBonus { get; set; }
        /// <summary>장전 시간 배율(증강 '빠른 장전'은 0.7씩 곱함).</summary>
        public float ReloadMultiplier { get; set; } = 1f;
        /// <summary>이동 속도 배율(UFO·직업).</summary>
        public float MoveMultiplier { get; set; } = 1f;
        /// <summary>탄속 +비율(직업 '사수'·증강 '탄속'). 11/29: 피해(공격력) 요소 대신.</summary>
        public float BulletSpeedBonus { get; set; }

        /// <summary>지금 게임 장면의 UFO(발사 버튼의 남은 탄 표시 등).</summary>
        public static UfoController Current { get; private set; }

        /// <summary>이번 판에 타는 UFO 종류.</summary>
        public UfoType Type { get; private set; } = UfoTypes.All[0];
        /// <summary>true면 움직이지도 쏘지도 않는다(튜토리얼에서 몬스터가 강조되기 전).</summary>
        public bool InputLocked { get; set; }
        /// <summary>true면 움직일 수는 있지만 쏘지는 못한다(튜토리얼: 쏘기를 배우기 전, 11/29).</summary>
        public bool FireLocked { get; set; }
        /// <summary>지금 쏠 수 있는지(발사 버튼 색 표시용).</summary>
        public bool CanFire => !InputLocked && !FireLocked;

        /// <summary>남은 탄 / 탄창 크기.</summary>
        public int Ammo { get; private set; }
        public int MagazineSize => Mathf.Max(1, Type.magazine + MagazineBonus);
        public bool IsReloading => reloadLeft > 0f;
        /// <summary>장전 진행(0~1).</summary>
        public float ReloadProgress => reloadTotal > 0f ? 1f - reloadLeft / reloadTotal : 1f;

        /// <summary>움직이기 시작함(-1 왼쪽, 1 오른쪽). 튜토리얼이 듣는다.</summary>
        public event Action<int> Moved;
        /// <summary>한 번 쐈다.</summary>
        public event Action Fired;
        /// <summary>장전이 끝났다.</summary>
        public event Action Reloaded;

        private float velocity;      // 좌우 속도(유닛/초)
        private int lastAxis;
        private float hopPhase;
        private float hopOffset;
        private float fireTimer;
        private float reloadLeft;
        private float reloadTotal;

        private Transform reloadBar;
        private SpriteRenderer reloadBack;
        private SpriteRenderer reloadFill;
        private float px;

        private GameConfig Config => PlayArea.Config;
        private float U(float pixels) => Config.PixelsToUnits(pixels);
        private float HalfWidth => U(Config.ufoHalfWidthPx);
        private float GroundY => PlayArea.Bottom + U(Config.ufoHeightFromBottomPx);
        /// <summary>몸통 반지름(유닛). 상점 우주선 위치 계산 등에 쓴다.</summary>
        public float BodyRadiusUnits => U(Config.ufoBodyRadiusPx);

        private void Awake() => Current = this;

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void Start()
        {
            transform.position = new Vector3(0f, GroundY, 0f);
            // 고른 UFO 종류: 그림, 무기
            Type = UfoTypes.Current; // 튜토리얼은 늘 기본형
            if (visual != null) UfoTypes.Apply(visual.GetComponent<SpriteRenderer>(), UfoTypes.CurrentIndex);
            MoveMultiplier = Type.moveSpeed;
            // 직업(파일럿·사수…). 튜토리얼은 신입(능력 없음)
            var job = JobTypes.Current;
            MoveMultiplier *= job.moveSpeed;
            BulletSpeedBonus += job.bulletSpeed;
            MagazineBonus += job.magazine;
            Ammo = MagazineSize;
            BuildReloadBar();
            BuildGuide();
            if (visual != null && visual.GetComponent<NeonGlow>() == null) visual.gameObject.AddComponent<NeonGlow>();
        }

        private bool CanAct
        {
            get
            {
                if (InputLocked) return false;
                var session = GameSession.Instance;
                return session == null || (session.IsPlaying && !session.IsPaused);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool act = CanAct;
            UpdateMove(act ? MoveButtons.Axis : 0f, dt);
            UpdateRam(dt);
            UpdateWeapon(act && !FireLocked, dt);
            UpdateReloadBar();
            UpdateGuide();
        }

        // ---------------- 이동 ----------------

        private void UpdateMove(float axis, float dt)
        {
            float max = Config.moveSpeed * PlayArea.Size.x * MoveMultiplier;
            float accel = max / Mathf.Max(0.01f, Config.moveAccelTime);
            velocity = Mathf.MoveTowards(velocity, axis * max, accel * dt);

            // 시작·멈춤·방향 바꿈에 출렁(젤리)
            int dir = axis > 0f ? 1 : axis < 0f ? -1 : 0;
            if (dir != lastAxis)
            {
                if (visual != null) visual.Punch(dir != 0 ? -Config.squashOnMove : Config.squashOnMove);
                if (dir != 0) Moved?.Invoke(dir);
                lastAxis = dir;
            }

            Vector3 p = transform.position;
            p.x += velocity * dt;
            float half = HalfWidth;
            if (p.x < PlayArea.Left + half) { p.x = PlayArea.Left + half; velocity = 0f; }
            if (p.x > PlayArea.Right - half) { p.x = PlayArea.Right - half; velocity = 0f; }
            p.y = GroundY + ramY; // 드릴형 박치기 중이면 위로 떠 있다
            transform.position = p;

            // 통통 튀기: 움직이는 동안 작은 포물선을 반복, 땅에 닿을 때마다 살짝 눌림
            bool moving = Mathf.Abs(velocity) > max * 0.2f;
            if (moving)
            {
                hopPhase += dt / Mathf.Max(0.05f, Config.hopPeriod);
                if (hopPhase >= 1f)
                {
                    hopPhase -= 1f;
                    if (visual != null) visual.Nudge(Config.squashOnLand * 0.5f);
                }
                hopOffset = Mathf.Sin(hopPhase * Mathf.PI) * U(Config.hopHeightPx);
            }
            else
            {
                hopPhase = 0f;
                hopOffset = Mathf.MoveTowards(hopOffset, 0f, U(30f) * dt);
            }
            // 도트가 깨지지 않게 1픽셀 단위로
            float one = U(1f);
            if (visual != null) visual.SetHop(Mathf.Round(hopOffset / one) * one);
        }

        // ---------------- 자동 발사·장전 ----------------

        private void UpdateWeapon(bool act, float dt)
        {
            if (!act) return;
            // 폭탄형: 폭탄이 날아가는 동안 발사 버튼 = 터뜨리기(장전 중에도)
            if (Type.shot == ShotPattern.Bomb && BombShot.Current != null && MoveButtons.FirePressed) BombShot.DetonateNow();
            if (reloadLeft > 0f)
            {
                reloadLeft -= dt;
                if (reloadLeft <= 0f)
                {
                    reloadLeft = 0f;
                    Ammo = MagazineSize;
                    fireTimer = 0f;
                    Sound.Play(Sfx.Reload);
                    if (visual != null) visual.Nudge(Config.squashOnHit);
                    Reloaded?.Invoke();
                }
                return;
            }
            fireTimer -= dt;
            if (fireTimer > 0f) return;
            fireTimer = 0f;
            if (ramming) return; // 드릴형: 착지해야 다음 돌진
            if (Type.shot == ShotPattern.Bomb && (BombShot.Current != null || !MoveButtons.FirePressed)) return; // 폭탄형: 터져야 다음, 누를 때마다 한 번
            if (!MoveButtons.FireHeld) return; // 발사 버튼을 누르고 있을 때만(떼고 있으면 바로 쏠 수 있게 대기)
            Shoot();
            fireTimer += Type.fireInterval / Mathf.Max(0.1f, 1f + FireRateBonus);
            if (fireTimer < 0f) fireTimer = 0f;
            if (--Ammo <= 0) StartReload();
        }

        private void StartReload()
        {
            Ammo = 0;
            reloadTotal = Mathf.Max(0.1f, Type.reloadTime * ReloadMultiplier);
            reloadLeft = reloadTotal;
        }

        private void Shoot()
        {
            if (Type.shot == ShotPattern.Laser) { ShootLaser(); return; }
            if (Type.shot == ShotPattern.Ram) { StartRam(); return; }
            if (Type.shot == ShotPattern.Bomb) { ThrowBomb(); return; }
            var bullets = Bullets.Current;
            if (bullets == null) return;
            float sizeK = 1f + BulletSizeBonus;
            Vector2 size = Config.bulletSizePx * sizeK;
            if (Type.shot == ShotPattern.Thick) size.x *= 2f;
            // 11/29 사용자 결정: 피해는 늘 1(맞히기만 하면 됨). 강해지는 건 탄창·장전·탄속·탄 크기·관통
            var spec = new BulletSpec
            {
                damage = 1f,
                heavyBonus = 0f,
                pierce = Type.pierce + PierceBonus,
                wallBounces = WallBounces,
                sizePx = size,
                speedMul = Type.bulletSpeed * (1f + BulletSpeedBonus),
                rangePx = Type.rangePx,
                thick = Type.shot == ShotPattern.Thick,
            };
            Vector2 muzzle = (Vector2)transform.position + new Vector2(0f, U(Config.muzzleHeightPx) + hopOffset);
            var volley = new Volley(); // 한 번 쏜 묶음: 하나라도 맞으면 OK, 전부 빗나가면 콤보 끊김
            if (Type.shot == ShotPattern.Spread3)
            {
                // 샷건: 넓은 부채꼴 3발, 한 발씩 살짝 흔들림
                float spread = Type.spreadDeg > 0f ? Type.spreadDeg : Config.spreadAngleDeg;
                for (int i = -1; i <= 1; i++)
                {
                    float deg = i * spread + UnityEngine.Random.Range(-Type.spreadJitterDeg, Type.spreadJitterDeg);
                    float a = deg * Mathf.Deg2Rad;
                    bullets.Fire(muzzle, new Vector2(Mathf.Sin(a), Mathf.Cos(a)), spec, volley);
                }
            }
            else bullets.Fire(muzzle, Vector2.up, spec, volley);
            if (visual != null) visual.Nudge(-Config.squashOnHit * 0.6f); // 쏠 때 살짝 들썩
            Sound.Play(Sfx.Shoot, UnityEngine.Random.Range(0.96f, 1.04f), 0.35f);
            Fired?.Invoke();
        }

        // ---------------- 레이저형 (11/29) ----------------

        private void ShootLaser()
        {
            Vector2 muzzle = (Vector2)transform.position + new Vector2(0f, U(Config.muzzleHeightPx) + hopOffset);
            bool hit = LaserBeam.Fire(muzzle);
            if (!hit) Combo.Break(); // 아무것도 못 맞혔으면 빗나감(총알과 같은 규칙)
            if (visual != null) visual.Nudge(-Config.squashOnHit);
            Sound.Play(Sfx.Dash, 1.6f, 0.7f);
            PlayAreaCamera.Shake(1f, 0.06f);
            Fired?.Invoke();
        }

        // ---------------- 드릴형 몸통 박치기 (11/29, 옛 박치기 버전을 다시 씀) ----------------
        // 발사 = 똑바로 위로 돌진(옛 돌진 속도·중력: GameConfig dashSpeedPx·dashGravityPx). **올라가는 동안만** 몸에 닿은
        // 몬스터·운석·투사체를 모두 부수고(피해 1), 방패에 막히면 거기서 튕겨 내려온다. 내려올 때는 판정 없음. 착지해야 다음 돌진.
        // 한 번 돌진에서 아무것도 못 부수면 콤보가 끊긴다(총알과 같은 규칙). 좌우 이동은 돌진 중에도 된다.

        private bool ramming;
        private float ramY;          // 땅에서 위로 뜬 높이(유닛)
        private float ramVy;
        private bool ramHitAny;
        private float ramGhostTimer;
        private readonly System.Collections.Generic.List<Monster> ramHit = new System.Collections.Generic.List<Monster>(16);
        private static readonly System.Collections.Generic.List<Monster> RamScratch = new System.Collections.Generic.List<Monster>(64);
        private static readonly System.Collections.Generic.List<MonsterShot> RamShots = new System.Collections.Generic.List<MonsterShot>(16);

        private void StartRam()
        {
            ramming = true;
            ramY = 0f;
            ramVy = U(Config.dashSpeedPx);
            ramHitAny = false;
            ramHit.Clear();
            if (visual != null) visual.Punch(-Config.squashOnDash);
            Sound.Play(Sfx.Dash, UnityEngine.Random.Range(0.95f, 1.05f));
            Fired?.Invoke();
        }

        private void UpdateRam(float dt)
        {
            if (!ramming || dt <= 0f) return;
            // 빠르면 건너뛰지 않게 잘게 나눠 움직인다
            int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(ramVy) * dt / U(4f)), 1, 8);
            for (int i = 0; i < n && ramming; i++) RamStep(dt / n);
            // 잔상(콤보 색)
            ramGhostTimer -= dt;
            if (ramming && ramGhostTimer <= 0f && visual != null)
            {
                ramGhostTimer = 0.06f;
                var vr = visual.GetComponent<SpriteRenderer>();
                Color c = NeonGlow.CurrentColor;
                if (vr != null) Effects.Ghost(vr.sprite, visual.transform.position, Quaternion.identity, visual.transform.lossyScale, new Color(c.r, c.g, c.b, 0.35f), 0.12f, false, SortOrder.Ufo - 1);
            }
        }

        private void RamStep(float dt)
        {
            ramVy -= U(Config.dashGravityPx) * dt;
            ramY += ramVy * dt;
            var p = transform.position;
            float y = GroundY + ramY;
            float topLimit = PlayArea.Top - U(Config.ufoHalfWidthPx);
            if (y > topLimit) { ramY = topLimit - GroundY; y = topLimit; ramVy = -Mathf.Abs(ramVy) * 0.5f; }
            transform.position = new Vector3(p.x, y, 0f);
            RamCollide(new Vector2(p.x, y));
            if (ramY <= 0f && ramVy <= 0f) LandRam();
        }

        private void RamCollide(Vector2 pos)
        {
            // 11/29 사용자 수정: 위로 돌진하는 동안만 공격 판정(내려올 때 엉덩방아로 부수는 건 없음)
            if (ramVy <= 0f) return;
            float body = BodyRadiusUnits;
            // 몬스터 투사체
            RamShots.Clear();
            RamShots.AddRange(MonsterShots.Active);
            foreach (var s in RamShots)
            {
                if (!s.IsAlive) continue;
                float rs = body + s.Radius;
                if (((Vector2)s.transform.position - pos).sqrMagnitude <= rs * rs) { s.Break(); ramHitAny = true; }
            }
            RamScratch.Clear();
            RamScratch.AddRange(MonsterRegistry.Active);
            foreach (var m in RamScratch)
            {
                if (!m.IsAlive || m.IsGhost || ramHit.Contains(m)) continue;
                if (m.BlocksBullet(pos, body))
                {
                    // 방패에 막힘: 튕겨 내려온다
                    ramHitAny = true;
                    ramHit.Add(m);
                    if (ramVy > 0f) ramVy = -ramVy * 0.4f;
                    Effects.Hit(pos + Vector2.up * body, 1.2f, new Color(0.6f, 0.85f, 1f), true);
                    Sound.Play(Sfx.Hit, 2.4f, 0.6f);
                    continue;
                }
                float r = body + m.HitRadius;
                if (((Vector2)m.transform.position - pos).sqrMagnitude > r * r) continue;
                ramHit.Add(m);
                ramHitAny = true;
                m.TakeHit(1f, Vector2.Lerp(pos, m.transform.position, 0.5f));
                if (m.IsAlive) m.Push(Config.bulletPushPx * 2f);
                if (visual != null) visual.Nudge(Config.squashOnHit);
            }
        }

        private void LandRam()
        {
            ramming = false;
            ramY = 0f;
            ramVy = 0f;
            var p = transform.position;
            transform.position = new Vector3(p.x, GroundY, 0f);
            if (visual != null) visual.Punch(Config.squashOnLand);
            Sound.Play(Sfx.Land, 0.6f);
            var session = GameSession.Instance;
            if (!ramHitAny && (session == null || session.IsPlaying)) Combo.Break(); // 한 번 돌진에서 아무것도 못 부숨 = 빗나감
        }

        // ---------------- 가이드선 (11/29 사용자 요청: 모든 UFO, 설정으로 끄기) ----------------
        // 어디로·어디까지 닿는지 옅은 점선(콤보 색)으로 늘 보여 주고 UFO를 따라다닌다. 장전 중엔 더 옅게.
        // 기본형·레이저형 = 화면 끝까지 직선 / 샷건 = 3갈래 방향선 + 사거리 호 / 드릴형 = 돌진이 닿는 높이 / 폭탄형 = 꼭대기 + 폭발 크기 원.

        private SpriteRenderer guide;

        private void BuildGuide()
        {
            var a = GameAssets.Instance;
            guide = a.CreateSprite("Guide", GuideSprite(Type), SortOrder.Ufo - 9, transform);
            guide.transform.localPosition = new Vector3(0f, U(Config.muzzleHeightPx), 0f);
        }

        private void UpdateGuide()
        {
            if (guide == null) return;
            // 끄기(설정) / 드릴형 돌진 중 / 폭탄이 날아가는 중엔 숨김
            bool show = !SaveSystem.Data.hideGuide && !ramming && !(Type.shot == ShotPattern.Bomb && BombShot.Current != null);
            if (guide.gameObject.activeSelf != show) guide.gameObject.SetActive(show);
            if (!show) return;
            Color c = NeonGlow.CurrentColor;
            guide.color = new Color(c.r, c.g, c.b, IsReloading ? 0.15f : 0.35f);
        }

        /// <summary>UFO 종류에 맞는 가이드선 그림(기준점 = 총구, 아래 가운데).</summary>
        private Sprite GuideSprite(UfoType t)
        {
            var c = Config;
            var dots = new System.Collections.Generic.List<Vector2Int>(512);
            float toTop = c.playAreaPixels.y - c.ufoHeightFromBottomPx - c.muzzleHeightPx; // 총구에서 화면 위 끝까지
            switch (t.shot)
            {
                case ShotPattern.Spread3:
                {
                    float spread = t.spreadDeg > 0f ? t.spreadDeg : c.spreadAngleDeg;
                    float r = t.rangePx > 0f ? t.rangePx : toTop;
                    for (int i = -1; i <= 1; i++)
                    {
                        float a = i * spread * Mathf.Deg2Rad;
                        DottedLine(dots, Vector2.zero, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r);
                    }
                    DottedArc(dots, Vector2.zero, r, -(spread + 6f), spread + 6f);
                    break;
                }
                case ShotPattern.Ram:
                {
                    // 돌진이 닿는 높이 = 속도² / (2 × 중력), 몸 반지름만큼 더
                    float h = c.dashSpeedPx * c.dashSpeedPx / (2f * c.dashGravityPx) + c.ufoBodyRadiusPx - c.muzzleHeightPx;
                    h = Mathf.Min(h, toTop);
                    DottedLine(dots, Vector2.zero, new Vector2(0f, h));
                    DottedLine(dots, new Vector2(-c.ufoBodyRadiusPx, h), new Vector2(c.ufoBodyRadiusPx, h));
                    break;
                }
                case ShotPattern.Bomb:
                {
                    float h = Mathf.Min(BombShot.ThrowSpeedPx * BombShot.ThrowSpeedPx / (2f * BombShot.GravityPx), toTop);
                    DottedLine(dots, Vector2.zero, new Vector2(0f, h));
                    DottedArc(dots, new Vector2(0f, h), BombShot.BlastRadiusPx, -180f, 180f);
                    break;
                }
                default:
                {
                    float r = t.rangePx > 0f ? t.rangePx : toTop;
                    DottedLine(dots, Vector2.zero, new Vector2(0f, r));
                    break;
                }
            }
            // 그림 크기: 점들을 모두 담는 상자(가로는 가운데 기준 대칭)
            int maxX = 1, maxY = 1, minY = 0;
            foreach (var d in dots) { maxX = Mathf.Max(maxX, Mathf.Abs(d.x)); maxY = Mathf.Max(maxY, d.y); minY = Mathf.Min(minY, d.y); }
            int w = maxX * 2 + 3, h2 = maxY - minY + 2;
            var tex = new Texture2D(w, h2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h2];
            int cx = maxX + 1;
            foreach (var d in dots)
            {
                int x = cx + d.x, y = d.y - minY;
                if (x >= 0 && x < w && y >= 0 && y < h2) px[y * w + x] = new Color32(255, 255, 255, 255);
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            var pivot = new Vector2((cx + 0.5f) / w, (-minY) / (float)h2);
            return Sprite.Create(tex, new Rect(0, 0, w, h2), pivot, c.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        /// <summary>점선: 2픽셀 그리고 2픽셀 띄움. 총구 바로 위 6픽셀은 비운다(UFO에 겹치지 않게).</summary>
        private static void DottedLine(System.Collections.Generic.List<Vector2Int> dots, Vector2 a, Vector2 b)
        {
            float len = (b - a).magnitude;
            for (float t = 0f; t <= len; t += 1f)
            {
                if (((int)t) % 4 >= 2) continue;
                Vector2 p = Vector2.Lerp(a, b, len > 0f ? t / len : 0f);
                if (p.sqrMagnitude < 36f) continue;
                dots.Add(new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)));
            }
        }

        /// <summary>점선 호(각도는 위쪽 0도 기준, 오른쪽 +).</summary>
        private static void DottedArc(System.Collections.Generic.List<Vector2Int> dots, Vector2 center, float r, float fromDeg, float toDeg)
        {
            float len = r * Mathf.Abs(toDeg - fromDeg) * Mathf.Deg2Rad;
            int steps = Mathf.Max(1, Mathf.CeilToInt(len));
            for (int i = 0; i <= steps; i++)
            {
                if (i % 3 == 2) continue;
                float a = Mathf.Lerp(fromDeg, toDeg, i / (float)steps) * Mathf.Deg2Rad;
                Vector2 p = center + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r;
                dots.Add(new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)));
            }
        }

        // ---------------- 폭탄형 (11/29) ----------------

        private void ThrowBomb()
        {
            Vector2 muzzle = (Vector2)transform.position + new Vector2(0f, U(Config.muzzleHeightPx) + hopOffset);
            BombShot.Throw(muzzle);
            if (visual != null) visual.Nudge(-Config.squashOnHit);
            Fired?.Invoke();
        }

        // ---------------- 장전 바 (UFO 아래) ----------------

        private void BuildReloadBar()
        {
            var a = GameAssets.Instance;
            if (a == null || a.pixelSprite == null) return;
            px = a.pixelSprite.bounds.size.x;
            reloadBar = new GameObject("ReloadBar").transform;
            reloadBar.SetParent(transform, false);
            reloadBar.localPosition = new Vector3(0f, -U(Config.ufoBodyRadiusPx + 4f), 0f);
            reloadBack = a.CreateSprite("Back", a.pixelSprite, SortOrder.Ufo + 2, reloadBar);
            reloadBack.color = new Color(0.04f, 0.03f, 0.1f, 0.9f);
            reloadBack.transform.localScale = new Vector3(U(Config.reloadBarWidthPx + 2f) / px, U(4f) / px, 1f);
            reloadFill = a.CreateSprite("Fill", a.pixelSprite, SortOrder.Ufo + 3, reloadBar);
            reloadFill.color = new Color(1f, 0.85f, 0.35f);
            reloadBar.gameObject.SetActive(false);
        }

        private void UpdateReloadBar()
        {
            if (reloadBar == null) return;
            bool show = IsReloading;
            if (reloadBar.gameObject.activeSelf != show) reloadBar.gameObject.SetActive(show);
            if (!show) return;
            float width = Config.reloadBarWidthPx;
            int w = Mathf.Clamp(Mathf.CeilToInt(width * ReloadProgress), 0, Mathf.RoundToInt(width));
            reloadFill.gameObject.SetActive(w > 0);
            reloadFill.transform.localScale = new Vector3(U(w) / px, U(2f) / px, 1f);
            reloadFill.transform.localPosition = new Vector3(U(-width * 0.5f + w * 0.5f), 0f, 0f);
        }
    }
}
