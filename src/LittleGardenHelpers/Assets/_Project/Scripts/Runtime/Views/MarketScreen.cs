using System;
using System.Collections;
using System.Collections.Generic;
using LGH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// The Market: sell the harvest on one tab, buy tool tiers on the other.
    /// docs/UI.md §6.10.
    ///
    /// It decides nothing. Which tier a row offers, which tab opens and what
    /// "Sell all" pays come from <see cref="Market"/>; every coin moves through
    /// <see cref="Shop.Buy"/> and <see cref="Shop.Sell"/>. The screen checks
    /// the refusals first so a tap that cannot work bounces instead of asking,
    /// and still draws whatever LGH.Core answers if a refusal gets through.
    ///
    /// Opened from the menu, so its one exit - the close disc - goes back to
    /// MainMenu. Child content, like Badges, so no second wide Back button.
    ///
    /// Rows are built once, on the first Open, and redrawn in place after
    /// every tap; a tap allocates only its strings. Its coin flights run on
    /// its own FeedbackLayer, which GardenScreen ticks, so the panel has no
    /// Update of its own.
    /// </summary>
    public class MarketScreen : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;

        [Header("Wallet chip")]
        [SerializeField] private RectTransform walletCoin;
        [SerializeField] private TMP_Text walletAmount;
        [SerializeField] private TMP_Text walletGain;

        [Header("Tabs")]
        [SerializeField] private Button sellTab;
        [SerializeField] private GameObject sellTick;
        [SerializeField] private Button buyTab;
        [SerializeField] private GameObject buyTick;

        [Header("Lists and footers")]
        [SerializeField] private RectTransform sellList;
        [SerializeField] private RectTransform buyList;
        [SerializeField] private Button sellAllButton;
        [SerializeField] private TMP_Text sellAllLabel;
        [SerializeField] private GameObject emptyNote;
        [SerializeField] private GameObject buyNote;

        [Header("Shared")]
        [Tooltip("The canvas-level confirmation, shared with Settings.")]
        [SerializeField] private ConfirmDialog confirmDialog;

        [Tooltip("MarketFx: this card's own pooled coins, drawn over the card.")]
        [SerializeField] private FeedbackLayer fx;

        [Header("Sprites")]
        [Tooltip("button_cream, drawn at pixelsPerUnitMultiplier 2.")]
        [SerializeField] private Sprite rowSprite;
        [SerializeField] private Sprite pillActSprite;
        [SerializeField] private Sprite pillIdleSprite;
        [SerializeField] private Sprite tabOnSprite;
        [SerializeField] private Sprite tabOffSprite;
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Sprite tickSprite;
        [SerializeField] private Sprite pipOnSprite;
        [SerializeField] private Sprite pipOffSprite;
        [SerializeField] private Sprite gloveSprite;
        [SerializeField] private Sprite canSprite;
        [SerializeField] private Sprite basketSprite;

        private const float BounceSeconds = 0.2f;
        private const float BouncePeak = 1.06f;
        private const float WalletPopSeconds = 0.22f;
        private const float WalletPopPeak = 1.15f;
        private const float PipPopSeconds = 0.22f;
        private const float PipPopPeak = 1.25f;
        private const float GainPopSeconds = 0.15f;
        private const float GainHoldSeconds = 0.6f;
        private const float GainFadeSeconds = 0.2f;

        // The art pack's ink, #3A3226, kept in step with every other screen. docs/UI.md §1.
        private static readonly Color Ink = new Color(0.227f, 0.196f, 0.149f);
        private static readonly Color MutedInk = new Color(0.227f, 0.196f, 0.149f, 0.80f);

        private sealed class Row
        {
            public bool IsBuy;
            public ToolId Tool;
            public string CropId;
            public RectTransform Rect;
            public TMP_Text Line2;
            public TMP_Text Status;
            public Image[] Pips;
            public GameObject BonusGlyph;
            public TMP_Text BonusLabel;
            public RectTransform Pill;
            public Image PillImage;
            public TMP_Text PillLabel;
            public GameObject OwnedTick;
        }

        private readonly List<Row> _buyRows = new List<Row>();
        private readonly List<Row> _sellRows = new List<Row>();

        private GameManager _game;
        private IShopCatalogue _catalogue;
        private MarketTab _tab;
        private Row _pendingRow;
        private string _pendingItemId;
        private Action _confirmBuy;
        private Coroutine _gain;
        private Coroutine _walletPop;

        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            // Nothing hides the panel here: the builder saves it inactive, so
            // this Awake runs inside the first Open's SetActive(true).
            _confirmBuy = ConfirmBuy;

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(() =>
                {
                    AudioManager.Play(SoundId.UiBack);
                    if (GameManager.Instance != null) GameManager.Instance.GoTo(GameState.MainMenu);
                });
            }

            if (sellTab != null)
            {
                sellTab.onClick.RemoveAllListeners();
                sellTab.onClick.AddListener(() => OnTabTapped(MarketTab.Sell));
            }

            if (buyTab != null)
            {
                buyTab.onClick.RemoveAllListeners();
                buyTab.onClick.AddListener(() => OnTabTapped(MarketTab.Buy));
            }

            if (sellAllButton != null)
            {
                sellAllButton.onClick.RemoveAllListeners();
                sellAllButton.onClick.AddListener(SellAll);
            }
        }

        public void Open()
        {
            _game = GameManager.Instance;
            if (_game == null)
            {
                Debug.LogError("[MarketScreen] No GameManager in the scene.");
                return;
            }

            if (_catalogue == null) _catalogue = EconomyTable.Catalogue();

            if (panel != null) panel.SetActive(true);
            if (confirmDialog != null) confirmDialog.Hide();

            if (_buyRows.Count == 0 && _sellRows.Count == 0) BuildRows();

            // Read from the active profile on every open, never cached. D9.
            SaveData profile = _game.Profile;
            _tab = Market.OpeningTab(profile.Coins, profile.Basket, profile.OwnedTools, _catalogue);

            ResetMotion();
            Redraw();
        }

        /// <summary>Hides the panel. Driven by the state change, like every other panel.</summary>
        public void Hide()
        {
            if (confirmDialog != null) confirmDialog.Hide();
            if (panel != null) panel.SetActive(false);
        }

        // ---- Drawing ------------------------------------------------------

        private void Redraw()
        {
            SaveData profile = _game.Profile;
            int coins = profile.Coins;
            OwnedTools owned = profile.OwnedTools;
            Inventory basket = profile.Basket;

            foreach (Row row in _buyRows) DrawBuyRow(row, coins, owned);
            foreach (Row row in _sellRows) DrawSellRow(row, basket, owned);

            DrawWallet(coins);
            DrawTabs(basket, owned);
        }

        private void DrawBuyRow(Row row, int coins, OwnedTools owned)
        {
            BuyOffer offer = Market.OfferFor(coins, owned, _catalogue, row.Tool);
            bool atTop = offer.State == BuyRowState.Owned;

            row.Line2.text = MarketCopy.ToolLine(row.Tool, owned);
            row.Status.text = MarketCopy.Status(offer);

            row.Pill.gameObject.SetActive(!atTop);
            row.OwnedTick.SetActive(atTop);
            if (!atTop)
            {
                row.PillImage.sprite = offer.State == BuyRowState.CanBuy ? pillActSprite : pillIdleSprite;
                row.PillLabel.text = MarketCopy.Number(offer.Price);
            }

            for (int k = 0; k < row.Pips.Length; k++)
            {
                row.Pips[k].sprite = k < offer.PipsFilled ? pipOnSprite : pipOffSprite;
            }
        }

        private void DrawSellRow(Row row, Inventory basket, OwnedTools owned)
        {
            SellOffer offer = _catalogue.GetSellOffer(row.CropId);
            int count = basket != null ? basket.CountOf(row.CropId) : 0;
            bool bonus = Market.BonusApplies(owned, _catalogue, row.CropId);

            row.Line2.text = offer != null ? MarketCopy.PriceEach(offer.PriceCoins) : "";
            row.Status.text = MarketCopy.Holding(count);
            row.PillImage.sprite = count > 0 ? pillActSprite : pillIdleSprite;

            row.BonusGlyph.SetActive(bonus);
            row.BonusLabel.gameObject.SetActive(bonus);
            if (bonus) row.BonusLabel.text = MarketCopy.Gain(offer.BonusCoins);
        }

        /// <summary>
        /// Centres the coin and the number as one pair: g = 72 + the number's
        /// width. GetPreferredValues rather than preferredWidth, which is a
        /// frame behind a text change.
        /// </summary>
        private void DrawWallet(int coins)
        {
            if (walletAmount == null) return;

            string text = MarketCopy.Number(coins);
            walletAmount.text = text;

            float half = (72f + walletAmount.GetPreferredValues(text).x) * 0.5f;
            if (walletCoin != null) walletCoin.anchoredPosition = new Vector2(-half + 32f, 0f);
            walletAmount.rectTransform.anchoredPosition = new Vector2(-half + 72f, 0f);
            if (walletGain != null) walletGain.rectTransform.anchoredPosition = new Vector2(half + 16f, 0f);
        }

        /// <summary>Selected is three channels: the green fill, the tick and the list under it.</summary>
        private void DrawTabs(Inventory basket, OwnedTools owned)
        {
            bool sell = _tab == MarketTab.Sell;

            if (sellTab != null) sellTab.image.sprite = sell ? tabOnSprite : tabOffSprite;
            if (buyTab != null) buyTab.image.sprite = sell ? tabOffSprite : tabOnSprite;
            if (sellTick != null) sellTick.SetActive(sell);
            if (buyTick != null) buyTick.SetActive(!sell);
            if (sellList != null) sellList.gameObject.SetActive(sell);
            if (buyList != null) buyList.gameObject.SetActive(!sell);

            bool hasItems = Market.BasketCount(basket) > 0;
            if (sellAllButton != null) sellAllButton.gameObject.SetActive(sell && hasItems);
            if (emptyNote != null) emptyNote.SetActive(sell && !hasItems);
            if (buyNote != null) buyNote.SetActive(!sell);

            if (sell && hasItems && sellAllLabel != null)
            {
                sellAllLabel.text = MarketCopy.SellAll(Market.SellAllTotal(basket, owned, _catalogue));
            }
        }

        // ---- Taps ---------------------------------------------------------

        private void OnTabTapped(MarketTab tab)
        {
            AudioManager.Play(SoundId.UiTap);
            if (tab == _tab) return;

            _tab = tab;
            SaveData profile = _game.Profile;
            DrawTabs(profile.Basket, profile.OwnedTools);
        }

        private void OnRowTapped(Row row)
        {
            if (row.IsBuy) OnBuyRowTapped(row);
            else OnSellRowTapped(row);
        }

        /// <summary>
        /// Only an affordable, unowned tier opens the question. Everything else
        /// bounces, so a can't-afford or already-owned tap can never open
        /// anything.
        /// </summary>
        private void OnBuyRowTapped(Row row)
        {
            SaveData profile = _game.Profile;
            BuyOffer offer = Market.OfferFor(profile.Coins, profile.OwnedTools, _catalogue, row.Tool);

            if (offer.State != BuyRowState.CanBuy || confirmDialog == null)
            {
                Refuse(row);
                return;
            }

            AudioManager.Play(SoundId.UiPanel);
            _pendingRow = row;
            _pendingItemId = offer.ItemId;

            confirmDialog.Show(MarketCopy.ConfirmTitle(row.Tool),
                MarketCopy.ConfirmEffect(offer.ItemId),
                MarketCopy.ConfirmCost(offer.Price),
                MarketCopy.ConfirmLeft(profile.Coins, offer.Price),
                MarketCopy.KeepCoins, MarketCopy.BuyFor(offer.Price), ToolSprite(row.Tool), _confirmBuy);
        }

        /// <summary>"Buy for N". The dialog has already closed.</summary>
        private void ConfirmBuy()
        {
            Row row = _pendingRow;
            string itemId = _pendingItemId;
            _pendingRow = null;
            _pendingItemId = null;
            if (row == null) return;

            SaveData profile = _game.Profile;
            BuyOutcome outcome = Shop.Buy(profile, profile.OwnedTools, _catalogue, itemId);

            if (outcome != BuyOutcome.Bought)
            {
                if (outcome == BuyOutcome.NotSold) Debug.LogWarning($"[MarketScreen] The shop does not sell '{itemId}'.");
                AudioManager.Play(SoundId.UiTap);
                Redraw();
                return;
            }

            AudioManager.Play(SoundId.UiConfirm);
            _game.SaveNow();

            int price = _catalogue.Get(itemId).PriceCoins;
            Redraw();
            ShowCoinsChanged(MarketCopy.Spent(price));

            if (fx != null && walletCoin != null) fx.PlayCoin(fx.ToLocal(walletCoin), fx.ToLocal(row.Pill));

            int newPip = Market.PipsFilled(profile.OwnedTools, row.Tool) - 1;
            if (newPip >= 0 && newPip < row.Pips.Length)
            {
                StartCoroutine(Pulse(row.Pips[newPip].rectTransform, PipPopSeconds, PipPopPeak));
            }
        }

        /// <summary>A row sells its whole stack, with no confirmation: nothing is lost.</summary>
        private void OnSellRowTapped(Row row)
        {
            SaveData profile = _game.Profile;
            int count = profile.Basket.CountOf(row.CropId);

            if (count <= 0)
            {
                Refuse(row);
                return;
            }

            int paid = 0;
            if (SellStack(row, count, ref paid))
            {
                AudioManager.Play(SoundId.Harvest);
                AfterSale(paid);
            }
            else
            {
                AudioManager.Play(SoundId.UiTap);
                Redraw();
            }
        }

        /// <summary>Every non-empty row, in list order: one sound, one "+N", a coin per row and per bonus.</summary>
        private void SellAll()
        {
            SaveData profile = _game.Profile;
            int paid = 0;
            bool soldAny = false;

            foreach (Row row in _sellRows)
            {
                int count = profile.Basket.CountOf(row.CropId);
                if (count > 0 && SellStack(row, count, ref paid)) soldAny = true;
            }

            if (!soldAny)
            {
                AudioManager.Play(SoundId.UiTap);
                Redraw();
                return;
            }

            AudioManager.Play(SoundId.Harvest);
            AfterSale(paid);
        }

        /// <summary>Sells one row's stack and flies its coins. False if LGH.Core refused.</summary>
        private bool SellStack(Row row, int count, ref int paid)
        {
            SaveData profile = _game.Profile;
            bool bonus = Market.BonusApplies(profile.OwnedTools, _catalogue, row.CropId);
            SellResult result = Shop.Sell(profile, profile.Basket, profile.OwnedTools, _catalogue, row.CropId, count);

            if (result.Outcome != SellOutcome.Sold)
            {
                if (result.Outcome == SellOutcome.NotBought)
                {
                    Debug.LogWarning($"[MarketScreen] The market does not buy '{row.CropId}'.");
                }
                return false;
            }

            // CoinsPaid, not count x price: they differ only at the wallet cap.
            paid += result.CoinsPaid;

            if (fx != null && walletCoin != null)
            {
                Vector2 wallet = fx.ToLocal(walletCoin);
                fx.PlayCoin(fx.ToLocal(row.Pill), wallet);
                if (bonus) fx.PlayCoin(fx.ToLocal(row.BonusGlyph.transform), wallet);
            }

            return true;
        }

        private void AfterSale(int paid)
        {
            _game.SaveNow();
            Redraw();
            ShowCoinsChanged(MarketCopy.Gain(paid));

            // A sale is the only coin source here, and "Rich Gardener" counts
            // coins earned - so it can unlock now rather than on the next plot tap.
            _game.CheckAchievements();
        }

        private void Refuse(Row row)
        {
            AudioManager.Play(SoundId.UiTap);
            StartCoroutine(Pulse(row.Rect, BounceSeconds, BouncePeak));
        }

        // ---- Motion -------------------------------------------------------

        private void ShowCoinsChanged(string gainText)
        {
            if (walletAmount != null)
            {
                if (_walletPop != null) StopCoroutine(_walletPop);
                _walletPop = StartCoroutine(Pulse(walletAmount.rectTransform, WalletPopSeconds, WalletPopPeak));
            }

            if (walletGain != null)
            {
                if (_gain != null) StopCoroutine(_gain);
                walletGain.text = gainText;
                _gain = StartCoroutine(Gain());
            }
        }

        /// <summary>Pop 0.8 to 1 over 150 ms, hold 600 ms, fade 200 ms.</summary>
        private IEnumerator Gain()
        {
            RectTransform rect = walletGain.rectTransform;
            walletGain.gameObject.SetActive(true);
            walletGain.alpha = 1f;

            float elapsed = 0f;
            while (elapsed < GainPopSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / GainPopSeconds);
                float scale = Mathf.Lerp(0.8f, 1f, 1f - (1f - t) * (1f - t));
                rect.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
            rect.localScale = Vector3.one;

            yield return new WaitForSeconds(GainHoldSeconds);

            elapsed = 0f;
            while (elapsed < GainFadeSeconds)
            {
                elapsed += Time.deltaTime;
                // TMP's own alpha, not the CanvasRenderer's: TMP rebuilds its
                // mesh on its own schedule and can drop a renderer alpha. One
                // short label for 200 ms is a rebuild nobody will measure.
                walletGain.alpha = 1f - Mathf.Clamp01(elapsed / GainFadeSeconds);
                yield return null;
            }

            walletGain.gameObject.SetActive(false);
            walletGain.alpha = 1f;
            _gain = null;
        }

        /// <summary>
        /// 1 to peak and back, half-sine. The inert-row bounce, the wallet pop
        /// and the pip pop are all this. A coroutine, not a tween: DOTween is
        /// not in the project.
        /// </summary>
        private static IEnumerator Pulse(RectTransform rect, float seconds, float peak)
        {
            float elapsed = 0f;

            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / seconds);
                float scale = Mathf.Lerp(1f, peak, Mathf.Sin(t * Mathf.PI));
                rect.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            rect.localScale = Vector3.one;
        }

        /// <summary>
        /// Closing the panel stops its coroutines wherever they were, so every
        /// open starts from rest.
        /// </summary>
        private void ResetMotion()
        {
            _gain = null;
            _walletPop = null;

            if (walletGain != null)
            {
                walletGain.gameObject.SetActive(false);
                walletGain.rectTransform.localScale = Vector3.one;
                walletGain.alpha = 1f;
            }

            if (walletAmount != null) walletAmount.rectTransform.localScale = Vector3.one;

            foreach (Row row in _buyRows) ResetRow(row);
            foreach (Row row in _sellRows) ResetRow(row);
        }

        private static void ResetRow(Row row)
        {
            row.Rect.localScale = Vector3.one;
            foreach (Image pip in row.Pips) pip.rectTransform.localScale = Vector3.one;
        }

        // ---- Building the rows, once -------------------------------------

        private void BuildRows()
        {
            if (buyList != null)
            {
                foreach (ToolId tool in Market.BuyOrder)
                {
                    Row row = BuildRow(buyList, $"Buy_{tool}", ToolSprite(tool), MarketCopy.ToolName(tool),
                        true, Market.PipSlots(tool));
                    row.Tool = tool;
                    _buyRows.Add(row);
                }
            }

            if (sellList != null)
            {
                foreach (string cropId in Market.SellOrder)
                {
                    // The seed picker's own name and ripe sprite, so the two can never drift.
                    PlantDefinitionAsset crop = _game.AssetFor(cropId);
                    Sprite ripe = crop != null ? crop.SpriteForStage(crop.StageSpriteCount - 1) : null;
                    string name = crop != null ? crop.displayName : cropId;

                    Row row = BuildRow(sellList, $"Sell_{cropId}", ripe, name, false, 0);
                    row.CropId = cropId;
                    row.PillLabel.text = MarketCopy.SellPill;
                    _sellRows.Add(row);
                }
            }
        }

        /// <summary>
        /// 860 x 212. The whole row is the Button and nothing inside it takes a
        /// ray, so there is nothing inside it to miss. docs/UI.md §6.10 "A row".
        /// </summary>
        private Row BuildRow(RectTransform list, string name, Sprite icon, string title, bool isBuy, int pipSlots)
        {
            var rowGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)rowGo.transform;
            rect.SetParent(list, false);

            Image background = rowGo.GetComponent<Image>();
            background.sprite = rowSprite;
            background.type = Image.Type.Sliced;
            // At 1 the face outline runs through the pips and the last line's
            // descenders (y 182); at 2 it drops to y 197.
            background.pixelsPerUnitMultiplier = 2f;
            background.color = Color.white;

            var row = new Row { Rect = rect, IsBuy = isBuy };

            Image iconImage = MakeImage("Icon", rect, new Vector2(0f, 0.5f), new Vector2(96f, 0f), new Vector2(160f, 160f), icon);
            iconImage.preserveAspect = true;

            row.Pips = new Image[pipSlots];
            for (int k = 0; k < pipSlots; k++)
            {
                float x = 158f - (pipSlots - 1 - k) * 56f;
                row.Pips[k] = MakeImage($"Pip_{k}", rect, new Vector2(0f, 0.5f), new Vector2(x, -62f),
                    new Vector2(52f, 52f), pipOffSprite);
                row.Pips[k].preserveAspect = true;
            }

            TMP_Text titleLabel = MakeText("Title", rect, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(404f, -58f), new Vector2(416f, 48f), 40, TextAlignmentOptions.Left, Ink);
            titleLabel.text = title;
            row.Line2 = MakeText("Line2", rect, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(404f, -106f), new Vector2(416f, 48f), 40, TextAlignmentOptions.Left, Ink);
            row.Status = MakeText("Status", rect, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(404f, -154f), new Vector2(416f, 48f), 40, TextAlignmentOptions.Left, MutedInk);

            if (!isBuy)
            {
                Image bonusGlyph = MakeImage("BonusGlyph", rect, new Vector2(0f, 1f), new Vector2(492f, -106f),
                    new Vector2(48f, 48f), basketSprite);
                bonusGlyph.preserveAspect = true;
                row.BonusGlyph = bonusGlyph.gameObject;
                row.BonusLabel = MakeText("BonusLabel", rect, new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                    new Vector2(524f, -106f), new Vector2(88f, 48f), 40, TextAlignmentOptions.Left, Ink);
            }

            Image pill = MakeImage("Pill", rect, new Vector2(1f, 0.5f), new Vector2(-124f, 0f), new Vector2(200f, 140f), pillIdleSprite);
            pill.type = Image.Type.Sliced;
            row.Pill = pill.rectTransform;
            row.PillImage = pill;

            Image pillCoin = MakeImage("Coin", row.Pill, new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(64f, 64f), coinSprite);
            pillCoin.preserveAspect = true;

            row.PillLabel = MakeText("Label", row.Pill, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                48, TextAlignmentOptions.Center, Ink);
            RectTransform pillLabelRect = row.PillLabel.rectTransform;
            pillLabelRect.anchorMax = Vector2.one;
            pillLabelRect.offsetMin = new Vector2(84f, 14f);
            pillLabelRect.offsetMax = new Vector2(-12f, -14f);

            Image tick = MakeImage("OwnedTick", rect, new Vector2(1f, 0.5f), new Vector2(-124f, 0f), new Vector2(96f, 96f), tickSprite);
            tick.preserveAspect = true;
            row.OwnedTick = tick.gameObject;
            row.OwnedTick.SetActive(false);

            var button = rowGo.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => OnRowTapped(row));

            return row;
        }

        private Sprite ToolSprite(ToolId tool)
        {
            switch (tool)
            {
                case ToolId.Glove: return gloveSprite;
                case ToolId.Can: return canSprite;
                default: return basketSprite;
            }
        }

        private static Image MakeImage(string name, RectTransform parent, Vector2 anchor, Vector2 position,
            Vector2 size, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text MakeText(string name, RectTransform parent, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var label = go.AddComponent<TextMeshProUGUI>();
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }
    }
}
