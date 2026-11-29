using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 출격 준비 창(11/29 프리팹 UI 3-2, 프리팹 Launch_UI): 스테이지·라운드, 직업, UFO(+ 스킨 색)를 고르고 출격.
    /// 라운드는 앞 라운드를 깨야 열린다(고른 것 = 노랑, 깬 것 = 초록, 열림 = 파랑, 잠김 = 회색).
    /// 직업·UFO는 &lt; &gt;로 넘겨 보며, 가진 것으로 넘기면 바로 고른 것으로 저장. 없는 것은 "Lv N 필요" 또는 "해금 골드" 버튼.
    /// 둘 다 가진 것을 골라야 "출격"이 켜진다.
    /// </summary>
    public sealed class UILaunchPanel : UIPanel
    {
        [Header("위")]
        public TMP_Text gold;
        public TMP_Text level;

        [Header("스테이지·라운드")]
        public Button prevStage;
        public Button nextStage;
        public TMP_Text stageName;
        [Tooltip("라운드 버튼 5개(1~5)")]
        public Button[] rounds = new Button[Stages.RoundsPerStage];
        public TMP_Text roundInfo;

        [Header("직업")]
        public LaunchSection job;
        public UIPilot pilot;

        [Header("UFO")]
        public LaunchSection ufo;
        public Image ufoPicture;
        public Button skinPrev;
        public Button skinNext;
        public TMP_Text skinLabel;

        public Button launch;

        [Header("색")]
        public Color roundSelected = new Color(0.95f, 0.8f, 0.3f);
        public Color roundCleared = new Color(0.3f, 0.65f, 0.4f);
        public Color roundOpen = new Color(0.3f, 0.4f, 0.7f);
        public Color roundLocked = new Color(0.25f, 0.25f, 0.3f);
        public Color launchOn = new Color(0.3f, 0.75f, 0.45f);
        public Color launchOff = new Color(0.3f, 0.32f, 0.38f);

        /// <summary>골드를 쓰거나 고른 것이 바뀜(로비 갱신).</summary>
        public event Action Changed;

        private int jobIndex, ufoIndex, skinIndex, stage, selectedRound;

        protected override void Awake()
        {
            base.Awake();
            On(prevStage, () => BrowseStage(-1));
            On(nextStage, () => BrowseStage(1));
            for (int i = 0; i < rounds.Length; i++)
            {
                int r = i;
                On(rounds[i], () => PickRound(r));
            }
            if (job != null)
            {
                On(job.prev, () => Browse(true, -1));
                On(job.next, () => Browse(true, 1));
                On(job.action, () => Unlock(true));
            }
            if (ufo != null)
            {
                On(ufo.prev, () => Browse(false, -1));
                On(ufo.next, () => Browse(false, 1));
                On(ufo.action, () => Unlock(false));
            }
            On(skinPrev, () => BrowseSkin(-1));
            On(skinNext, () => BrowseSkin(1));
            On(launch, Launch);
        }

        private static void On(Button b, UnityEngine.Events.UnityAction a)
        {
            if (b != null) b.onClick.AddListener(a);
        }

        protected override void OnOpened()
        {
            jobIndex = JobTypes.SelectedIndex;
            ufoIndex = UfoTypes.SelectedIndex;
            skinIndex = UfoTypes.SelectedSkin(ufoIndex);
            // 지난번 고른 라운드(잠겼으면 열린 마지막 라운드)
            var save = SaveSystem.Data;
            selectedRound = Mathf.Clamp(save.selectedRound, 0, Mathf.Min(save.roundsCleared, Stages.TotalRounds - 1));
            stage = Stages.StageOf(selectedRound);
            Refresh();
        }

        /// <summary>바깥에서 골드가 바뀌었을 때(개발 키 등) 다시 그린다.</summary>
        public void Redraw()
        {
            if (IsOpen) Refresh();
        }

        private void BrowseStage(int delta)
        {
            stage = Mathf.Clamp(stage + delta, 0, Stages.StageCount - 1);
            Refresh();
        }

        private void PickRound(int r)
        {
            int index = Stages.IndexOf(stage, r);
            if (!Stages.IsUnlocked(index)) { Sound.Play(Sfx.Hit, 0.7f); return; }
            selectedRound = index;
            SaveSystem.Data.selectedRound = index;
            SaveSystem.Save();
            Refresh();
        }

        private static int Count(bool isJob) => isJob ? JobTypes.All.Length : UfoTypes.All.Length;
        private static bool Owned(bool isJob, int i) => isJob ? JobTypes.IsOwned(i) : UfoTypes.IsOwned(i);
        private static UnlockRule Rule(bool isJob, int i) => isJob ? JobTypes.All[i].unlock : UfoTypes.All[i].unlock;

        private void Browse(bool isJob, int delta)
        {
            int n = Count(isJob);
            int index = (((isJob ? jobIndex : ufoIndex) + delta) % n + n) % n;
            if (isJob) jobIndex = index;
            else { ufoIndex = index; skinIndex = UfoTypes.SelectedSkin(index); }
            // 가진 것으로 넘기면 바로 고른 것으로 저장
            if (Owned(isJob, index))
            {
                if (isJob) SaveSystem.Data.selectedJob = index; else SaveSystem.Data.selectedUfo = index;
                SaveSystem.Save();
                Changed?.Invoke();
            }
            Refresh();
        }

        private void BrowseSkin(int delta)
        {
            int n = Mathf.Max(1, UfoTypes.SkinCount(ufoIndex));
            skinIndex = ((skinIndex + delta) % n + n) % n;
            // 가진 UFO의 가진 색이면 바로 고른 것으로 저장
            if (UfoTypes.IsOwned(ufoIndex) && UfoTypes.IsSkinOwned(ufoIndex, skinIndex))
            {
                UfoTypes.SelectSkin(ufoIndex, skinIndex);
                SaveSystem.Save();
                Changed?.Invoke();
            }
            Refresh();
        }

        private void Unlock(bool isJob)
        {
            int index = isJob ? jobIndex : ufoIndex;
            // UFO는 가졌는데 보고 있는 색을 안 가졌으면: 스킨 사기
            if (!isJob && Owned(false, index) && !UfoTypes.IsSkinOwned(index, skinIndex))
            {
                if (!UfoTypes.BuySkin(index, skinIndex)) { Sound.Play(Sfx.Hit, 0.7f); return; }
                SaveSystem.Save();
                Sound.Play(Sfx.LevelUp);
                Changed?.Invoke();
                Refresh();
                return;
            }
            if (Owned(isJob, index)) return;
            var rule = Rule(isJob, index);
            var save = SaveSystem.Data;
            if (!rule.LevelMet || save.gold < rule.gold) { Sound.Play(Sfx.Hit, 0.7f); return; }
            save.gold -= rule.gold;
            if (isJob) { save.ownedJobs.Add(index); save.selectedJob = index; }
            else { save.ownedUfos.Add(index); save.selectedUfo = index; }
            SaveSystem.Save();
            Sound.Play(Sfx.LevelUp);
            Changed?.Invoke();
            Refresh();
        }

        private void Launch()
        {
            if (!Owned(true, jobIndex) || !Owned(false, ufoIndex)) return;
            var save = SaveSystem.Data;
            save.selectedJob = jobIndex;
            save.selectedUfo = ufoIndex;
            save.selectedRound = selectedRound;
            SaveSystem.Save();
            SceneFlow.StartRound(selectedRound);
        }

        private void Refresh()
        {
            var save = SaveSystem.Data;
            if (gold != null) gold.text = save.gold.ToString();
            if (level != null) level.text = "Lv " + UnlockRule.PlayerLevel;
            if (pilot != null) pilot.Refresh();
            RefreshStage();

            var j = JobTypes.All[jobIndex];
            if (job != null)
            {
                SetKey(job.title, j.nameKey);
                SetKey(job.desc, j.descKey);
            }
            RefreshAction(job, true);

            var u = UfoTypes.All[ufoIndex];
            if (ufo != null)
            {
                SetKey(ufo.title, u.nameKey);
                SetKey(ufo.desc, u.descKey);
            }
            if (ufoPicture != null)
            {
                ufoPicture.sprite = UfoTypes.SpriteOf(ufoIndex, skinIndex);
                ufoPicture.enabled = ufoPicture.sprite != null;
                bool skinOwned = UfoTypes.IsSkinOwned(ufoIndex, skinIndex);
                ufoPicture.color = !Owned(false, ufoIndex) ? new Color(0.35f, 0.35f, 0.45f) // 없는 UFO는 어둡게
                    : skinOwned ? u.tint : new Color(0.65f, 0.65f, 0.72f);                  // 안 산 색은 살짝 어둡게
            }
            if (skinLabel != null) skinLabel.text = (skinIndex + 1) + "/" + UfoTypes.SkinCount(ufoIndex);
            RefreshAction(ufo, false);

            bool ready = Owned(true, jobIndex) && Owned(false, ufoIndex);
            if (launch != null)
            {
                launch.interactable = ready;
                Tint(launch, ready ? launchOn : launchOff);
            }
        }

        private void RefreshStage()
        {
            if (stageName != null) stageName.text = "STAGE " + (stage + 1);
            for (int i = 0; i < rounds.Length; i++)
            {
                int index = Stages.IndexOf(stage, i);
                Tint(rounds[i], index == selectedRound ? roundSelected
                    : Stages.IsCleared(index) ? roundCleared
                    : Stages.IsUnlocked(index) ? roundOpen
                    : roundLocked);
            }
            if (roundInfo == null) return;
            var save = SaveSystem.Data;
            int best = selectedRound < save.roundBest.Count ? save.roundBest[selectedRound] : 0;
            bool cleared = Stages.IsCleared(selectedRound);
            int reward = cleared ? Stages.ReplayGold(selectedRound) : Stages.FirstClearGold(selectedRound);
            roundInfo.text = Stages.Label(selectedRound) + "  " + string.Format(Localization.Get("launch.best"), best)
                + "  " + string.Format(Localization.Get(cleared ? "launch.reward_again" : "launch.reward_first"), reward);
        }

        private void RefreshAction(LaunchSection s, bool isJob)
        {
            if (s == null || s.action == null) return;
            int index = isJob ? jobIndex : ufoIndex;
            var save = SaveSystem.Data;
            bool owned = Owned(isJob, index);
            var rule = Rule(isJob, index);
            string text;
            Color color;
            bool interactable;
            if (!isJob && owned && !UfoTypes.IsSkinOwned(index, skinIndex))
            {
                bool afford = save.gold >= UfoTypes.SkinPrice; // 스킨 사기
                interactable = afford;
                color = afford ? new Color(0.6f, 0.45f, 0.85f) : new Color(0.4f, 0.35f, 0.45f);
                text = string.Format(Localization.Get("launch.skin_buy"), UfoTypes.SkinPrice);
            }
            else if (owned)
            {
                interactable = false;
                color = new Color(0.25f, 0.45f, 0.32f);
                text = Localization.Get("launch.owned");
            }
            else if (!rule.LevelMet)
            {
                interactable = false;
                color = new Color(0.3f, 0.3f, 0.38f);
                text = string.Format(Localization.Get("launch.need_level"), rule.level);
            }
            else
            {
                bool afford = save.gold >= rule.gold;
                interactable = afford;
                color = afford ? new Color(0.85f, 0.6f, 0.25f) : new Color(0.4f, 0.35f, 0.3f);
                text = string.Format(Localization.Get("launch.unlock"), rule.gold);
            }
            s.action.interactable = interactable;
            Tint(s.action, color);
            if (s.actionLabel != null) s.actionLabel.text = text;
        }

        private static void SetKey(TMP_Text t, string key)
        {
            if (t == null) return;
            var ui = t.GetComponent<UIText>();
            if (ui != null) ui.Key = key; else t.text = Localization.Get(key);
        }

        private static void Tint(Button b, Color c)
        {
            var img = b != null ? b.targetGraphic as Image : null;
            if (img != null) img.color = c;
        }
    }
}
