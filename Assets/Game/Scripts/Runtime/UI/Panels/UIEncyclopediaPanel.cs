using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 도감(11/29 프리팹 UI 3-2, 프리팹 Encyclopedia_UI): 탭 직업·UFO·몬스터, &lt; &gt;로 한 장씩.
    /// - 직업·UFO: 전부(그림·이름·능력 숫자) + 안 가진 건 해금 조건. 해금·구매는 출격 준비 창에서.
    /// - 몬스터: 일반 + 스테이지 보스 + 진보스. 만난 것만 공개(저장 seenMonsters), 안 만난 건 검은 실루엣 + ??? + 첫 등장 라운드.
    /// 그림은 picture(Image, 원래 크기 비율 유지) 또는 직업일 때 pilot(UIPilot).
    /// </summary>
    public sealed class UIEncyclopediaPanel : UIPanel
    {
        private enum Tab { Job, Ufo, Monster }

        [Tooltip("탭 3개: 직업·UFO·몬스터")]
        public Button[] tabs = new Button[3];
        public Color tabOn = new Color(0.95f, 0.75f, 0.3f);
        public Color tabOff = new Color(0.3f, 0.4f, 0.7f);
        public Image picture;
        [Tooltip("그림 도트 1칸의 UI 크기(6 = 화면 기준 1배). 몬스터 칸(32)은 이것의 2배, 보스·UFO(48)는 몬스터 1배·UFO 2배로 정수 배율")]
        public float dotSize = 6f;
        public UIPilot pilot;
        public TMP_Text title;
        public TMP_Text body;
        public Button prev;
        public Button next;
        public TMP_Text page;

        private Tab tab = Tab.Job;
        private int index;
        private readonly List<Entry> monsters = new List<Entry>();

        private struct Entry
        {
            public MonsterDefinition def;
            public string label;   // 보스 이름(번역 형식 + 번호) 또는 null(def.nameKey 사용)
            public int stage;      // 보스: 스테이지 번호(0부터), 일반: -1
            public bool final;     // 진보스
        }

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < tabs.Length; i++)
            {
                int t = i;
                if (tabs[i] != null) tabs[i].onClick.AddListener(() => { tab = (Tab)t; index = 0; Refresh(); });
            }
            if (prev != null) prev.onClick.AddListener(() => Turn(-1));
            if (next != null) next.onClick.AddListener(() => Turn(1));
        }

        protected override void OnOpened()
        {
            BuildMonsterList();
            Refresh();
        }

        private void BuildMonsterList()
        {
            monsters.Clear();
            var a = GameAssets.Instance;
            if (a == null) return;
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
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                var img = tabs[i] != null ? tabs[i].targetGraphic as Image : null;
                if (img != null) img.color = i == (int)tab ? tabOn : tabOff;
            }
            index = Mathf.Clamp(index, 0, Mathf.Max(0, Count - 1));
            if (page != null) page.text = (index + 1) + " / " + Count;
            if (Count == 0) return;
            switch (tab)
            {
                case Tab.Job: ShowJob(index); break;
                case Tab.Ufo: ShowUfo(index); break;
                default: ShowMonster(index); break;
            }
        }

        private static string Lines(params string[] parts) => string.Join("\n", parts);
        private static string Num(float v) => v.ToString(Mathf.Approximately(v, Mathf.Round(v)) ? "0" : "0.##");

        private void SetText(string t, string b)
        {
            if (title != null) title.text = t;
            if (body != null) body.text = b;
        }

        private void ShowPicture(Sprite s, Color c, int scale)
        {
            if (pilot != null) pilot.gameObject.SetActive(false);
            if (picture == null) return;
            picture.gameObject.SetActive(true);
            picture.sprite = s;
            picture.color = c;
            picture.enabled = s != null;
            picture.preserveAspect = true;
            if (s != null) picture.rectTransform.sizeDelta = s.rect.size * dotSize * scale; // 도트가 고르게 보이게 정수 배율
        }

        private void ShowJob(int i)
        {
            var j = JobTypes.All[i];
            if (picture != null) picture.gameObject.SetActive(false);
            if (pilot != null) { pilot.gameObject.SetActive(true); pilot.Refresh(); }
            string owned = JobTypes.IsOwned(i) ? Localization.Get("dex.owned") : string.Format(Localization.Get("dex.unlock"), j.unlock.level, j.unlock.gold);
            SetText(Localization.Get(j.nameKey), Lines(Localization.Get(j.descKey), "", owned));
        }

        private void ShowUfo(int i)
        {
            var u = UfoTypes.All[i];
            ShowPicture(UfoTypes.SpriteOf(i), u.tint, 2);
            string range = u.rangePx > 0f ? Num(u.rangePx) + "px" : Localization.Get("dex.range.full");
            string stats = string.Format(Localization.Get("dex.ufo.stats"),
                Num(u.fireInterval), u.magazine, Num(u.reloadTime), Num(u.bulletSpeed), u.pierce, range, Num(u.moveSpeed));
            string owned = UfoTypes.IsOwned(i) ? Localization.Get("dex.owned") : string.Format(Localization.Get("dex.unlock"), u.unlock.level, u.unlock.gold);
            SetText(Localization.Get(u.nameKey), Lines(Localization.Get(u.descKey), "", stats, "", owned));
        }

        private void ShowMonster(int i)
        {
            var e = monsters[i];
            var d = e.def;
            bool seen = SaveSystem.Data.seenMonsters.Contains(d.name);
            float size = d.sprite != null ? Mathf.Max(d.sprite.rect.width, d.sprite.rect.height) : 32f;
            ShowPicture(d.sprite, seen ? Color.white : Color.black, size >= 48f ? 1 : 2); // 안 만난 건 실루엣, 몬스터 칸 2배·보스 칸 1배
            string first = FirstAppearance(e);
            if (!seen)
            {
                SetText("???", Lines(Localization.Get("dex.unseen"), "", string.Format(Localization.Get("dex.first"), first)));
                return;
            }
            string name = e.label != null ? string.Format(Localization.Get(e.label), e.stage + 1) : Localization.Get(d.nameKey);
            string desc = e.stage >= 0 ? BossTraits(d) : Localization.Get("dex.desc." + d.name);
            // 보스는 맞혀야 하는 수가 라운드로 정해진다(Stages.BossHits)
            int lo = Stages.BossHits(Stages.IndexOf(Mathf.Max(0, e.stage), 0), e.final), hi = Stages.BossHits(Stages.IndexOf(Mathf.Max(0, e.stage), Stages.RoundsPerStage - 1), e.final);
            string hits = e.stage >= 0 ? (lo == hi ? lo.ToString() : lo + "~" + hi)
                : d.special == MonsterDefinition.Special.Tentacle ? "1~2"
                : d.special == MonsterDefinition.Special.Ghost ? string.Format(Localization.Get("dex.light"), Num(d.lightKillSeconds))
                : d.maxHp.ToString();
            string stats = string.Format(Localization.Get("dex.monster.stats"), first, hits, d.earthDamage);
            SetText(name, Lines(desc, "", stats));
        }

        /// <summary>처음 나오는 라운드("2-2", 고고는 "4-1 밤", 보스는 "1-1").</summary>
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
