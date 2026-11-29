using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 도감 (11/29 사용자 요청): 로비 오른쪽 위 아이콘 → 직업·UFO·몬스터 탭, &lt; &gt;로 한 장씩.
    /// - 직업·UFO: 전부 보여 주고(그림·이름·능력 숫자), 안 가진 건 해금 조건(플레이 레벨 + 골드). 해금·구매는 출격 준비 창에서.
    /// - 몬스터: 일반 11종 + 스테이지 보스 4 + 진보스 4. **만난 것만 공개**(저장 seenMonsters), 안 만난 건 검은 실루엣 + ??? + 첫 등장 라운드만.
    /// </summary>
    public sealed class EncyclopediaPanel : ModalPanel
    {
        private enum Tab { Job, Ufo, Monster }

        private Tab tab = Tab.Job;
        private int index;
        private readonly PixelButton[] tabButtons = new PixelButton[3];
        private TextMeshPro title;
        private TextMeshPro body;
        private TextMeshPro pageLabel;
        private SpriteRenderer picture;
        private PilotView pilot;
        private readonly List<Entry> monsters = new List<Entry>();

        /// <summary>몬스터 도감 한 칸.</summary>
        private struct Entry
        {
            public MonsterDefinition def;
            public string label;   // 보스 이름(번역 형식 + 번호) 또는 null(def.nameKey 사용)
            public int stage;      // 보스: 스테이지 번호(0부터), 일반: -1
            public bool final;     // 진보스
        }

        public static EncyclopediaPanel Create(Transform parent, int sortingOrder)
        {
            var go = new GameObject("EncyclopediaPanel");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<EncyclopediaPanel>();
            p.Build(new Vector2(170f, 280f), "dex.title", sortingOrder);
            p.BuildContent();
            return p;
        }

        private void BuildContent()
        {
            string[] keys = { "dex.tab.job", "dex.tab.ufo", "dex.tab.monster" };
            for (int i = 0; i < 3; i++)
            {
                int t = i;
                var b = CreateButton("Tab" + i, new Vector2(-54f + i * 54f, 108f), new Vector2(50f, 16f), keys[i], new Color(0.3f, 0.4f, 0.7f), GameText.Style.Body);
                b.Clicked += () => { tab = (Tab)t; index = 0; Sound.Play(Sfx.Click); Refresh(); };
                tabButtons[i] = b;
            }

            picture = CreateSprite("Picture", null, new Vector2(0f, 66f), 6);
            pilot = PilotView.Create(Content, new Vector3(U(0f), U(66f), 0f), 2, Order + 6);

            title = CreateText("Name", new Vector2(0f, 30f), GameText.Style.Title, TextAlignmentOptions.Center, 150f);
            title.color = new Color(1f, 0.9f, 0.5f);

            body = CreateText("Body", new Vector2(0f, 18f), GameText.Style.Body, TextAlignmentOptions.Top, 150f, true);
            body.rectTransform.pivot = new Vector2(0.5f, 1f);
            body.rectTransform.sizeDelta = new Vector2(U(150f), U(110f));

            var prev = CreateButton("Prev", new Vector2(-56f, -112f), new Vector2(30f, 16f), null, new Color(0.3f, 0.4f, 0.7f));
            GameText.SetPlain(GameText.Create("L", prev.transform, GameText.Style.Title, Order + 8), "<");
            prev.Clicked += () => Turn(-1);
            var next = CreateButton("Next", new Vector2(56f, -112f), new Vector2(30f, 16f), null, new Color(0.3f, 0.4f, 0.7f));
            GameText.SetPlain(GameText.Create("R", next.transform, GameText.Style.Title, Order + 8), ">");
            next.Clicked += () => Turn(1);
            pageLabel = CreateText("Page", new Vector2(0f, -112f), GameText.Style.Body);

            BuildMonsterList();
        }

        private void BuildMonsterList()
        {
            monsters.Clear();
            var a = GameAssets.Instance;
            if (a.monsters != null)
                foreach (var d in a.monsters)
                    if (d != null) monsters.Add(new Entry { def = d, stage = -1 });
            if (a.stageBosses != null)
                for (int i = 0; i < a.stageBosses.Length; i++)
                    if (a.stageBosses[i] != null) monsters.Add(new Entry { def = a.stageBosses[i], label = "dex.boss", stage = i });
            if (a.finalBosses != null)
                for (int i = 0; i < a.finalBosses.Length; i++)
                    if (a.finalBosses[i] != null) monsters.Add(new Entry { def = a.finalBosses[i], label = "dex.finalboss", stage = i, final = true });
        }

        private int Count => tab == Tab.Job ? JobTypes.All.Length : tab == Tab.Ufo ? UfoTypes.All.Length : monsters.Count;

        private void Turn(int delta)
        {
            int n = Mathf.Max(1, Count);
            index = (index + delta + n) % n;
            Sound.Play(Sfx.Click);
            Refresh();
        }

        protected override void OnOpened() => Refresh();

        private void Refresh()
        {
            for (int i = 0; i < 3; i++)
                tabButtons[i].SetColor(i == (int)tab ? new Color(0.95f, 0.75f, 0.3f) : new Color(0.3f, 0.4f, 0.7f));
            index = Mathf.Clamp(index, 0, Mathf.Max(0, Count - 1));
            GameText.SetPlain(pageLabel, (index + 1) + " / " + Count);
            picture.color = Color.white;
            switch (tab)
            {
                case Tab.Job: ShowJob(index); break;
                case Tab.Ufo: ShowUfo(index); break;
                default: ShowMonster(index); break;
            }
        }

        private static string Lines(params string[] parts) => string.Join("\n", parts);

        private static string Num(float v) => v.ToString(Mathf.Approximately(v, Mathf.Round(v)) ? "0" : "0.##");

        private void ShowJob(int i)
        {
            var j = JobTypes.All[i];
            pilot.gameObject.SetActive(true);
            pilot.Refresh();
            picture.gameObject.SetActive(false);
            GameText.SetPlain(title, Localization.Get(j.nameKey));
            string owned = JobTypes.IsOwned(i) ? Localization.Get("dex.owned") : string.Format(Localization.Get("dex.unlock"), j.unlock.level, j.unlock.gold);
            GameText.SetPlain(body, Lines(Localization.Get(j.descKey), "", owned));
        }

        private void ShowUfo(int i)
        {
            var u = UfoTypes.All[i];
            pilot.gameObject.SetActive(false);
            picture.gameObject.SetActive(true);
            UfoTypes.Apply(picture, i);
            picture.transform.localScale = Vector3.one * 2f;
            GameText.SetPlain(title, Localization.Get(u.nameKey));
            string range = u.rangePx > 0f ? Num(u.rangePx) + "px" : Localization.Get("dex.range.full");
            string stats = string.Format(Localization.Get("dex.ufo.stats"),
                Num(u.fireInterval), u.magazine, Num(u.reloadTime), Num(u.bulletSpeed), u.pierce, range, Num(u.moveSpeed));
            string owned = UfoTypes.IsOwned(i) ? Localization.Get("dex.owned") : string.Format(Localization.Get("dex.unlock"), u.unlock.level, u.unlock.gold);
            GameText.SetPlain(body, Lines(Localization.Get(u.descKey), "", stats, "", owned));
        }

        private void ShowMonster(int i)
        {
            var e = monsters[i];
            var d = e.def;
            pilot.gameObject.SetActive(false);
            picture.gameObject.SetActive(true);
            picture.sprite = d.sprite;
            // 도트가 깨지지 않게 정수 배율: 작은 몬스터 3배, 중간 2배, 큰 보스 1배
            float size = d.sprite != null ? Mathf.Max(d.sprite.rect.width, d.sprite.rect.height) : 32f;
            picture.transform.localScale = Vector3.one * (size >= 48f ? 1f : 2f); // 몬스터 칸(32) 2배, 보스 칸(48) 1배

            bool seen = SaveSystem.Data.seenMonsters.Contains(d.name);
            string first = FirstAppearance(e);
            if (!seen)
            {
                picture.color = Color.black; // 실루엣
                GameText.SetPlain(title, "???");
                GameText.SetPlain(body, Lines(Localization.Get("dex.unseen"), "", string.Format(Localization.Get("dex.first"), first)));
                return;
            }
            string name = e.label != null ? string.Format(Localization.Get(e.label), e.stage + 1) : Localization.Get(d.nameKey);
            GameText.SetPlain(title, name);
            string desc = e.stage >= 0 ? BossTraits(d) : Localization.Get("dex.desc." + d.name);
            // 보스는 맞혀야 하는 수가 라운드로 정해진다(Stages.BossHits)
            int lo = Stages.BossHits(Stages.IndexOf(Mathf.Max(0, e.stage), 0), e.final), hi = Stages.BossHits(Stages.IndexOf(Mathf.Max(0, e.stage), Stages.RoundsPerStage - 1), e.final);
            string hits = e.stage >= 0 ? (lo == hi ? lo.ToString() : lo + "~" + hi)
                : d.special == MonsterDefinition.Special.Tentacle ? "1~2"
                : d.special == MonsterDefinition.Special.Ghost ? string.Format(Localization.Get("dex.light"), Num(d.lightKillSeconds))
                : d.maxHp.ToString();
            string stats = string.Format(Localization.Get("dex.monster.stats"), first, hits, d.earthDamage);
            GameText.SetPlain(body, Lines(desc, "", stats));
        }

        /// <summary>처음 나오는 라운드("2-2", 고고는 "4-1 밤", 보스는 "1스테이지").</summary>
        private static string FirstAppearance(Entry e)
        {
            if (e.stage >= 0) return e.final ? Stages.Label(Stages.IndexOf(e.stage, Stages.RoundsPerStage - 1)) : (e.stage + 1) + "-1";
            int idx = Mathf.Clamp(e.def.unlockWave - 1, 0, Stages.TotalRounds - 1);
            string s = Stages.Label(idx);
            if (e.def.special == MonsterDefinition.Special.Ghost) s += " " + Localization.Get("dex.night");
            return s;
        }

        private static string BossTraits(MonsterDefinition d)
        {
            var parts = new List<string>();
            if (d.Has(MonsterDefinition.BossTrait.Summon)) parts.Add(Localization.Get("dex.trait.summon"));
            if (d.Has(MonsterDefinition.BossTrait.SideCharge)) parts.Add(Localization.Get("dex.trait.charge"));
            if (d.Has(MonsterDefinition.BossTrait.Shield)) parts.Add(Localization.Get("dex.trait.shield"));
            if (d.Has(MonsterDefinition.BossTrait.Split)) parts.Add(Localization.Get("dex.trait.split"));
            return string.Format(Localization.Get("dex.boss.desc"), parts.Count > 0 ? string.Join(" · ", parts) : "-");
        }
    }
}
