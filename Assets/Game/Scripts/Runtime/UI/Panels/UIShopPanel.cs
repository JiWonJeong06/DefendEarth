using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 증강 상점(11/29 프리팹 UI 4-2, 프리팹 Shop_UI). 상점 우주선이 다 내려오면 열리고 게임은 멈춘다.
    /// - 증강 3개 진열(과학자는 4개). 가진 다이아보다 비싼 증강은 진열되지 않는다. 같은 진열품은 한 번만.
    /// - 새로고침: 다이아 1부터, 누를 때마다 +1(상점마다 다시 1부터, 과학자는 첫 번 무료).
    /// - "떠나기"로 닫는다. 다이아는 판 안에서만 쓰는 재화(유료 아님).
    /// 카드 칸 수에 맞춰 카드 너비를 바꾼다(cardWidth3·cardWidth4, 카드들은 가로 정렬 상자 안).
    /// </summary>
    public sealed class UIShopPanel : UIPanel
    {
        public TMP_Text diamonds;
        [Tooltip("카드(최대 4장, 왼쪽부터)")]
        public ShopCard[] cards = new ShopCard[0];
        public float cardWidth3 = 312f;
        public float cardWidth4 = 240f;
        public TMP_Text empty;
        public Button refresh;
        public TMP_Text refreshLabel;
        public Button leave;

        [Header("색")]
        public Color buyOn = new Color(0.3f, 0.6f, 0.85f);
        public Color buyOff = new Color(0.3f, 0.32f, 0.4f);
        public Color soldColor = new Color(0.3f, 0.32f, 0.38f);
        public Color refreshOn = new Color(0.45f, 0.4f, 0.75f);
        public Color refreshOff = new Color(0.3f, 0.3f, 0.4f);

        /// <summary>판 안 증강(WaveDirector가 넣어 준다).</summary>
        [NonSerialized] public LevelSystem levels;

        private readonly List<CardDefinition> offer = new List<CardDefinition>(4);
        private int slotCount = 3;
        private int refreshCost;
        private bool freeRefresh;
        private Action onClosed;

        private RunStats Stats => GameSession.Instance != null ? GameSession.Instance.Stats : null;
        private int Diamonds => Stats != null ? Stats.Diamonds : 0;

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                if (cards[i] != null && cards[i].buy != null) cards[i].buy.onClick.AddListener(() => Buy(index));
            }
            if (refresh != null) refresh.onClick.AddListener(Refresh);
            if (leave != null) leave.onClick.AddListener(Close);
        }

        /// <summary>상점을 연다(게임 멈춤). 닫히면 closed.</summary>
        public void Open(Action closed)
        {
            onClosed = closed;
            var job = JobTypes.Current;
            slotCount = Mathf.Clamp(job.shopSlots > 0 ? job.shopSlots : 3, 1, Mathf.Max(1, cards.Length));
            refreshCost = PlayArea.Config.shopRefreshBaseCost;
            freeRefresh = job.freeFirstRefresh; // 과학자: 상점마다 첫 새로고침 무료
            GameSession.Instance?.Pause();
            Open();
            float w = slotCount >= 4 ? cardWidth4 : cardWidth3;
            foreach (var c in cards)
            {
                if (c == null) continue;
                var le = c.GetComponent<LayoutElement>();
                if (le != null) le.preferredWidth = w;
                else ((RectTransform)c.transform).sizeDelta = new Vector2(w, ((RectTransform)c.transform).sizeDelta.y);
            }
            Restock();
            Sound.Play(Sfx.Start);
        }

        protected override void OnClosed()
        {
            GameSession.Instance?.Resume();
            var done = onClosed;
            onClosed = null;
            done?.Invoke();
        }

        /// <summary>남은 다이아 이하 가격의 증강으로 새로 진열.</summary>
        private void Restock()
        {
            if (levels != null) levels.BuildOffer(offer, slotCount, Diamonds);
            else offer.Clear();
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] == null) continue;
                cards[i].card = i < offer.Count && i < slotCount ? offer[i] : null;
                cards[i].sold = false;
            }
            Redraw();
        }

        private void Buy(int index)
        {
            var c = cards[index];
            if (c.card == null || c.sold || Stats == null || levels == null) return;
            if (!Stats.SpendDiamonds(LevelSystem.PriceOf(c.card))) { Sound.Play(Sfx.Hit, 0.7f); return; }
            c.sold = true;
            levels.Add(c.card);
            Redraw();
        }

        private int CurrentRefreshCost => freeRefresh ? 0 : refreshCost;

        private void Refresh()
        {
            if (Stats == null || !Stats.SpendDiamonds(CurrentRefreshCost)) { Sound.Play(Sfx.Hit, 0.7f); return; }
            if (freeRefresh) freeRefresh = false; else refreshCost++;
            Sound.Play(Sfx.CardPick);
            Restock();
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

        private void Redraw()
        {
            if (diamonds != null) diamonds.text = Diamonds.ToString();
            bool any = false;
            for (int i = 0; i < cards.Length; i++)
            {
                var s = cards[i];
                if (s == null) continue;
                bool show = s.card != null;
                s.gameObject.SetActive(show);
                if (!show) continue;
                any = true;
                var c = s.card;
                if (s.frame != null) s.frame.color = s.sold ? soldColor : c.color;
                if (s.icon != null)
                {
                    s.icon.sprite = c.icon;
                    s.icon.enabled = c.icon != null;
                    s.icon.color = s.sold ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
                }
                SetKey(s.title, c.nameKey);
                if (s.title != null) s.title.color = s.sold ? new Color(0.5f, 0.5f, 0.55f) : c.color;
                SetKey(s.desc, c.descKey);
                Pips(s);

                int price = LevelSystem.PriceOf(c);
                bool afford = Diamonds >= price;
                if (s.buy != null) s.buy.interactable = !s.sold && afford;
                if (s.priceGem != null) s.priceGem.gameObject.SetActive(!s.sold);
                if (s.sold)
                {
                    Tint(s.buy, soldColor);
                    SetKey(s.priceLabel, "shop.sold");
                }
                else
                {
                    Tint(s.buy, afford ? buyOn : buyOff);
                    if (s.priceLabel != null) s.priceLabel.text = price.ToString();
                }
            }
            if (empty != null) empty.gameObject.SetActive(!any);

            bool canRefresh = Diamonds >= CurrentRefreshCost;
            if (refresh != null)
            {
                refresh.interactable = canRefresh;
                Tint(refresh, canRefresh ? refreshOn : refreshOff);
            }
            if (refreshLabel != null)
                refreshLabel.text = Localization.Get("shop.refresh") + " " + (CurrentRefreshCost == 0 ? Localization.Get("shop.free") : CurrentRefreshCost.ToString());
        }

        /// <summary>카드 아래 점: 이미 산 단계는 흰색, 아직은 어둡게. 최대 단계보다 많은 점은 끈다.</summary>
        private void Pips(ShopCard s)
        {
            int max = s.card.maxStacks;
            int have = levels != null ? levels.StacksOf(s.card) : 0;
            for (int i = 0; i < s.pips.Length; i++)
            {
                if (s.pips[i] == null) continue;
                bool on = max > 0 && i < max;
                s.pips[i].gameObject.SetActive(on);
                if (on) s.pips[i].color = i < have ? Color.white : new Color(0.3f, 0.3f, 0.4f);
            }
        }
    }
}
