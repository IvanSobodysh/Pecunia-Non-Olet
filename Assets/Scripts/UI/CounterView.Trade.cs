using System.Collections.Generic;
using Pecunia.Core;
using Pecunia.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pecunia.UI
{
    public sealed partial class CounterView
    {
        const int Cells = 42;
        const int BasketCells = 18;

        readonly List<ItemInstance> basket = new List<ItemInstance>();
        CustomerVisit basketVisit;
        bool selling;
        RectTransform stockRoot, basketRoot, heroRoot, tooltip;
        TextMeshProUGUI infoLabel, totalLabel, heroTitle;
        string priceKey;
        RectTransform avatar, patienceFill, bustHead, heroCard;
        RectTransform avatarSpot, bustSpot;
        TextMeshProUGUI heroName, heroClass, heroWant;
        TextMeshProUGUI bustLetter, bannerText;
        GameObject bust, banner;
        float bannerTimer;
        [SerializeField] float resultSeconds = 2.5f;
        [Header("Штрафи терпіння (частка шкали)")]
        [SerializeField, Range(0f, 1f)] float badOfferPenalty = 0.34f;
        [SerializeField, Range(0f, 1f)] float insultPenalty = 0.67f;
        [SerializeField, Range(0f, 1f)] float accusationPenalty = 0.5f;
        [SerializeField, Range(0f, 1f)] float noStockPenalty = 0.25f;

        void BuildTrade(Transform panel)
        {
            Title(panel, Loc.T("title.stock"), 40f);
            Title(panel, Loc.T("title.deal"), 675f);
            heroTitle = Title(panel, Loc.T("title.customer"), 1310f);
            stockRoot = Grid(panel, 40f, 7);
            basketRoot = Grid(panel, 675f, 3);
            heroRoot = Grid(panel, 1310f, 7);

            totalLabel = CreateText("", panel, 26, TextAnchor.UpperLeft);
            Place(totalLabel.rectTransform, 675f, -462f, 570f, 62f);
            totalLabel.fontSize = 22;
            offerSlider = MakeSlider(panel, new Vector2(675f, 510f));
            offerLabel = CreateText("", panel, 26, TextAnchor.UpperLeft);
            Place(offerLabel.rectTransform, 675f, -580f, 570f, 36f);
            SmallButton(panel, Loc.T("btn.buy"), 675f, Buy);
            SmallButton(panel, Loc.T("btn.sell"), 867f, Sell);
            SmallButton(panel, Loc.T("btn.offer"), 1059f, Haggle);

            infoLabel = CreateText("", panel, 22, TextAnchor.UpperLeft);
            Place(infoLabel.rectTransform, 675f, -860f, 570f, 110f);

            // Картка героя: ім'я, клас і запит окремими рядками.
            heroCard = CreateRect("HeroCard", panel);
            Place(heroCard, 675f, -690f, 570f, 160f);
            heroCard.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.04f, 0.08f, 0.85f);
            heroName = CreateText("", heroCard, 38, TextAnchor.UpperLeft);
            Place(heroName.rectTransform, 20f, -10f, 530f, 46f);
            heroName.fontStyle = FontStyles.Bold;
            heroClass = CreateText("", heroCard, 22, TextAnchor.UpperLeft);
            Place(heroClass.rectTransform, 20f, -56f, 530f, 28f);
            heroClass.color = new Color(1f, 0.78f, 0.3f);
            heroWant = CreateText("", heroCard, 28, TextAnchor.UpperLeft);
            Place(heroWant.rectTransform, 20f, -90f, 530f, 66f);

            avatar = CreateRect("Avatar", panel);
            Place(avatar, 1320f, -850f, 200f, 200f);

            var bar = CreateRect("Patience", panel);
            Place(bar, 675f, -162f, 570f, 10f);
            bar.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            patienceFill = CreateRect("Fill", bar);
            Stretch(patienceFill);
            patienceFill.gameObject.AddComponent<Image>();

            GameObject bustPrefab = Resources.Load<GameObject>("UI/Bust");
            bust = bustPrefab != null ? Instantiate(bustPrefab) : UiParts.CreateBust();
            bust.transform.SetParent(panel, false);
            Image frame = bust.GetComponent<Image>();
            Image mask = bust.transform.Find("Mask").GetComponent<Image>();
            if (frame.sprite == null)
                frame.sprite = UiParts.Circle();
            if (mask.sprite == null)
                mask.sprite = UiParts.Circle();
            bustHead = (RectTransform)mask.transform.Find("Head");
            bustLetter = mask.transform.Find("Letter").GetComponent<TextMeshProUGUI>();

            // Розміщення зі сцени (меню Pecunia → Add layout to scene) має перевагу.
            avatarSpot = UiSpot.Find("avatar");
            bustSpot = UiSpot.Find("bust");
            UiSpot.Copy(avatarSpot, avatar);
            if (bustSpot != null)
            {
                UiSpot.Copy(bustSpot, (RectTransform)bust.transform);
                UiSpot.Copy(bustSpot.Find("Head"), bustHead);
            }

            Canvas layout = avatarSpot != null ? avatarSpot.GetComponentInParent<Canvas>()
                : bustSpot != null ? bustSpot.GetComponentInParent<Canvas>() : null;
            if (layout != null)
                layout.gameObject.SetActive(false);

            GameObject prefab = Resources.Load<GameObject>("UI/Tooltip");
            GameObject tip = prefab != null ? Instantiate(prefab) : UiParts.CreateTooltip();
            tooltip = (RectTransform)tip.transform;
            tooltip.SetParent(panel.GetComponentInParent<Canvas>().transform, false);
            tip.SetActive(false);
        }

        // Напис про результат угоди: перекриває екран і не пропускає кліки.
        void BuildBanner(Transform canvas)
        {
            var root = CreateRect("Banner", canvas);
            Stretch(root);
            root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
            bannerText = CreateText("", root, 80, TextAnchor.MiddleCenter);
            Stretch(bannerText.rectTransform);
            bannerText.fontStyle = FontStyles.Bold;
            banner = root.gameObject;
            banner.SetActive(false);
        }

        void ShowBanner(string key)
        {
            inspecting = false;
            tooltip.gameObject.SetActive(false);
            bannerText.text = Loc.T(key);
            bannerTimer = resultSeconds;
            banner.SetActive(true);
            banner.transform.SetAsLastSibling();
        }

        void TickCustomer()
        {
            if (day.IsEvening)
                return;

            if (banner.activeSelf)
            {
                bannerTimer -= Time.deltaTime;
                if (bannerTimer <= 0f)
                {
                    banner.SetActive(false);
                    Advance();
                }

                return;
            }

            CustomerVisit visit = counter.Visit;
            if (visit != null && (visit.fled || visit.served))
            {
                ShowBanner(visit.served ? "banner.done" : "banner.fail");
                return;
            }

            // Поки вікно гри не в фокусі, клієнт чекає.
            if (Application.isFocused)
            {
                counter.TickPatience(Time.deltaTime);
                if (inspecting)
                    counter.TickInspection(Time.deltaTime);
            }

            float share = visit != null ? Mathf.Clamp01(visit.patience / visit.patienceMax) : 0f;
            patienceFill.anchorMax = new Vector2(share, 1f);
            patienceFill.GetComponent<Image>().color = Color.Lerp(new Color(0.85f, 0.2f, 0.15f), new Color(0.3f, 0.75f, 0.3f), share);
        }

        void Advance()
        {
            inspecting = false;
            statusLabel.text = "";
            if (day.CanCallCustomer)
                day.CallCustomer();
            else
            {
                day.EndDay();
                OpenTavern();
            }
        }

        void NoStock()
        {
            if (counter.Visit == null || counter.Visit.intent != DealIntent.Request)
                return;

            basket.Clear();
            if (counter.SayNoStock())
                statusLabel.text = Loc.T(string.IsNullOrEmpty(counter.Visit.wantDefId) ? "nostock.wait" : "nostock.other");
            Rebuild();
        }

        void ShowBust(CustomerVisit visit)
        {
            bust.SetActive(visit != null);
            Clear(bustHead);
            if (visit == null)
                return;

            AddLayer(bustHead, heads, visit.hero.look / 997);
            bustLetter.text = heads.Length == 0 ? visit.hero.name.Substring(0, 1).ToUpper() : "";
        }

        TextMeshProUGUI Title(Transform panel, string value, float x)
        {
            var title = CreateText(value, panel, 30, TextAnchor.UpperLeft);
            Place(title.rectTransform, x, -125f, 570f, 40f);
            return title;
        }

        RectTransform Grid(Transform panel, float x, int rows)
        {
            var root = CreateRect("Grid", panel);
            Place(root, x, -175f, 570f, rows * 96f - 6f);
            var grid = root.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(90f, 90f);
            grid.spacing = new Vector2(6f, 6f);
            return root;
        }

        void SmallButton(Transform panel, string label, float x, UnityEngine.Events.UnityAction action)
        {
            MakeButton(panel, label, new Vector2(x, 400f), action);
            ((RectTransform)panel.GetChild(panel.childCount - 1)).sizeDelta = new Vector2(186f, 64f);
        }

        void RebuildTrade()
        {
            tooltip.gameObject.SetActive(false);
            CustomerVisit visit = day.IsEvening ? null : counter.Visit;
            if (visit != basketVisit)
            {
                basketVisit = visit;
                basket.Clear();
            }

            bool here = visit != null && !visit.fled;
            bool request = here && visit.intent == DealIntent.Request;
            selling = request;
            if (here && !request)
            {
                // Поличку продавця заповнює сам герой.
                basket.Clear();
                basket.AddRange(visit.shelf.FindAll(item => visit.bag.Contains(item)));
            }
            else
                basket.RemoveAll(item => !here || !Contains(counter.Stock.Items, item));
            heroTitle.text = here ? visit.hero.name : Loc.T("title.customer");

            var mine = new List<ItemInstance>();
            for (int i = counter.Stock.Items.Count - 1; i >= 0 && mine.Count < Cells; i--)
            {
                if (!basket.Contains(counter.Stock.Items[i]))
                    mine.Add(counter.Stock.Items[i]);
            }

            var theirs = here ? visit.bag.FindAll(item => !basket.Contains(item)) : new List<ItemInstance>();
            System.Action<ItemInstance> put = null, take = null;
            if (request)
            {
                put = Put;
                take = item => { basket.Remove(item); Changed(); };
            }

            Fill(stockRoot, mine, Cells, put);
            Fill(heroRoot, theirs, Cells, null);
            Fill(basketRoot, basket, BasketCells, take);
            ShowBust(here ? visit : null);
            heroCard.gameObject.SetActive(here);
            if (here)
            {
                heroName.text = visit.hero.name;
                heroClass.text = HeroTitle(visit.hero.typeId);
                heroWant.text = Request(visit);
            }

            infoLabel.text = Info(visit);
            Clear(avatar);
            if (here)
            {
                AddLayer(avatar, bodies, visit.hero.look, avatarSpot != null ? avatarSpot.Find("Body") : null);
                AddLayer(avatar, heads, visit.hero.look / 997, avatarSpot != null ? avatarSpot.Find("Head") : null);
            }
        }

        // Номер вигляду береться з героя, тому аватар не змінюється.
        static void AddLayer(RectTransform box, Sprite[] set, int number, Transform template = null)
        {
            if (set.Length == 0)
                return;

            var layer = CreateRect("Layer", box);
            Stretch(layer);
            UiSpot.Copy(template, layer);
            var image = layer.gameObject.AddComponent<Image>();
            image.sprite = set[number % set.Length];
            image.preserveAspect = true;
        }

        static bool Contains(IReadOnlyList<ItemInstance> list, ItemInstance item)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == item)
                    return true;
            }

            return false;
        }

        void Put(ItemInstance item)
        {
            if (basket.Count < BasketCells && !basket.Contains(item))
                basket.Add(item);
            Changed();
        }

        void Changed()
        {
            if (counter.Visit != null)
                counter.Visit.counterTotal = 0;
            Rebuild();
        }

        void Fill(RectTransform root, IReadOnlyList<ItemInstance> items, int cells, System.Action<ItemInstance> click)
        {
            Clear(root);
            GameObject prefab = Resources.Load<GameObject>("UI/Slot");
            for (int i = 0; i < cells; i++)
            {
                GameObject slot = prefab != null ? Instantiate(prefab) : UiParts.CreateSlot();
                slot.transform.SetParent(root, false);
                var back = slot.GetComponent<Image>();
                var icon = slot.transform.Find("Icon").GetComponent<Image>();
                var label = slot.transform.Find("Label").GetComponent<TextMeshProUGUI>();
                if (i >= items.Count)
                {
                    back.color = new Color(0f, 0f, 0f, 0.45f);
                    icon.enabled = false;
                    label.text = "";
                    continue;
                }

                ItemInstance item = items[i];
                ItemDef def = counter.Def(item);
                back.color = RarityColor(def);
                icon.sprite = def != null ? def.sprite : null;
                icon.enabled = icon.sprite != null;
                label.text = icon.enabled ? "" : ItemName(item);
                label.overflowMode = TextOverflowModes.Ellipsis;

                if (click != null)
                {
                    var drag = slot.AddComponent<DragItem>();
                    drag.slot = basketRoot;
                    drag.picked = () => click(item);
                }
                var hover = slot.AddComponent<SlotHover>();
                hover.enter = position => ShowTip(item, position);
                hover.exit = () => tooltip.gameObject.SetActive(false);
            }
        }

        static Color RarityColor(ItemDef def)
        {
            Color[] colors =
            {
                new Color(0.45f, 0.45f, 0.45f), new Color(0.2f, 0.5f, 0.2f), new Color(0.18f, 0.35f, 0.65f),
                new Color(0.45f, 0.22f, 0.6f), new Color(0.65f, 0.52f, 0.12f), new Color(0.75f, 0.38f, 0.08f)
            };
            return colors[def != null ? Mathf.Clamp((int)def.rarity - (int)ItemRarity.White, 0, 5) : 0];
        }

        void ShowTip(ItemInstance item, Vector2 position)
        {
            CustomerVisit visit = counter.Visit;
            ItemDef def = counter.Def(item);
            bool theirs = visit != null && visit.bag.Contains(item);
            int step = theirs && item == visit.item ? Mathf.Min(visit.revealedFacts, Appraisal.Steps) : item.studied;
            string color = ColorUtility.ToHtmlStringRGB(Color.Lerp(RarityColor(def), Color.white, 0.45f));
            string text = "<b><color=#" + color + ">" + ItemName(item) + "</color></b>";
            if (def != null)
            {
                text += "\n" + Loc.T("category." + (int)def.category);
                text += "\n" + Loc.T("tip.level", def.level);
                text += "\n" + Loc.T("tip.condition", item.condition);
                if (Appraisal.IsGear(def))
                {
                    // Показники відповідають тій заточці, яку гравець бачить.
                    int plus = step >= Appraisal.Steps ? item.plus : item.shownPlus;
                    int stat = Appraisal.Stat(def.baseStat, plus);
                    string key = def.category == ItemCategory.Weapon ? "tip.damage"
                        : def.category == ItemCategory.Armor ? "tip.defense" : "tip.bonus";
                    text += "\n" + Loc.T(key, stat, Mathf.RoundToInt(stat * 1.2f));
                    if (step > 0)
                        text += "\n" + Loc.T("tip.loupe", PlusText(item, step));
                }

                if (!string.IsNullOrEmpty(def.description))
                    text += "\n<i><color=#b9b09a>" + Loc.Or("desc." + def.id, def.description) + "</color></i>";
                text += "\n<color=#ffd45a>" + Loc.T("tip.market", counter.SuggestedPrice(item)) + "</color>";
            }

            if (theirs)
                text += "\n" + Loc.T("tip.price", counter.AskPrice(item));
            else if (item.buyPrice > 0)
                text += "\n" + Loc.T("tip.paid", item.buyPrice);

            tooltip.GetComponentInChildren<TextMeshProUGUI>().text = text;
            tooltip.gameObject.SetActive(true);
            tooltip.SetAsLastSibling();
            // Біля правого й нижнього краю підказка відкривається в інший бік.
            tooltip.pivot = new Vector2(position.x > Screen.width * 0.7f ? 1f : 0f, position.y < Screen.height * 0.35f ? 0f : 1f);
            tooltip.position = position;
        }

        string Request(CustomerVisit visit)
        {
            if (visit.intent == DealIntent.Request)
            {
                ItemDef wanted = string.IsNullOrEmpty(visit.wantDefId) ? null : catalog.Find(visit.wantDefId);
                return wanted != null
                    ? Loc.T("want.item", Loc.Or("item." + wanted.id, wanted.displayName), visit.budget)
                    : Loc.T("want.gear", Want(visit), visit.levelMin, visit.levelMax, visit.budget);
            }

            return visit.bag.Contains(visit.item)
                ? Loc.T("want.sell", ItemName(visit.item), visit.price)
                : string.IsNullOrEmpty(visit.greeting) ? "" : visit.greeting;
        }

        string Info(CustomerVisit visit)
        {
            if (day.IsEvening)
                return Loc.T("visit.news") + "\n" + string.Join("\n", day.News);
            if (visit == null || visit.hero == null)
                return Loc.T("visit.nobody");
            if (visit.fled)
                return Loc.T("visit.leaving", visit.hero.name);
            if (visit.intent == DealIntent.Request || !visit.bag.Contains(visit.item))
                return "";

            int step = Mathf.Min(visit.revealedFacts, Appraisal.Steps);
            string text = step == 0 ? Loc.T("visit.nothing") : Loc.T("visit.under", PlusText(visit.item, step));
            return Appraisal.HasEvidence(visit.item, step) ? text + "\n" + Loc.T("visit.suspicious") : text;
        }

        int Asked()
        {
            CustomerVisit visit = counter.Visit;
            if (visit == null || basket.Count == 0)
                return 0;
            if (visit.counterTotal > 0)
                return visit.counterTotal;
            return selling ? counter.SellTotal(basket) : counter.AskTotal(basket);
        }

        void RefreshOffer()
        {
            int price = Asked();
            offerSlider.interactable = price > 0;
                        // Повзунок скидається лише коли змінився набір або ціна.
            string key = selling + ":" + basket.Count + ":" + price;
            if (key != priceKey)
            {
                priceKey = key;
                offerSlider.maxValue = Mathf.Max(2, selling ? price * 2 : price);
                offerSlider.value = price;
            }

            ShowOffer(offerSlider.value);
        }

        // Підсумок угоди: ринкова ціна, за скільки брав і що заробиш.
        string Summary(int price)
        {
            int market = 0, paid = 0;
            foreach (ItemInstance item in basket)
            {
                market += counter.SuggestedPrice(item);
                paid += item.buyPrice;
            }

            return selling
                ? Loc.T("total.sell", market, paid, (price - paid).ToString("+0;-0;0"))
                : Loc.T("total.buy", market, price, (market - price).ToString("+0;-0;0"));
        }

        void Buy()
        {
            if (basket.Count == 0 || selling)
                statusLabel.text = Loc.T("total.empty");
            else
                Purchase(Asked());
        }

        void Sell()
        {
            if (basket.Count == 0 || !selling)
                statusLabel.text = Loc.T("total.empty");
            else
                Deliver(Mathf.RoundToInt(offerSlider.value));
        }

        void Haggle()
        {
            if (basket.Count == 0)
                statusLabel.text = Loc.T("total.empty");
            else if (selling)
                Deliver(Mathf.RoundToInt(offerSlider.value));
            else
                Purchase(Mathf.RoundToInt(offerSlider.value));
        }

        void Purchase(int offer)
        {
            switch (counter.BuyBasket(new List<ItemInstance>(basket), offer))
            {
                case OfferResult.Accepted: inspecting = false; statusLabel.text = Loc.T("deal.done"); break;
                case OfferResult.Countered: statusLabel.text = Loc.T("deal.counter", counter.Visit.counterTotal); break;
                case OfferResult.Left: statusLabel.text = Loc.T("deal.impatient"); break;
                case OfferResult.NotEnoughMoney: statusLabel.text = Loc.T("deal.nomoney"); break;
                default: statusLabel.text = Loc.T("deal.failed"); break;
            }

            Rebuild();
        }

        void Deliver(int ask)
        {
            switch (counter.SellBasket(new List<ItemInstance>(basket), ask))
            {
                case SaleResult.Sold: statusLabel.text = Loc.T("sale.sold"); break;
                case SaleResult.Countered: statusLabel.text = Loc.T("sale.counter", counter.Visit.counterTotal); break;
                case SaleResult.Left: statusLabel.text = Loc.T("sale.left"); break;
                case SaleResult.Caught: statusLabel.text = Loc.T("sale.caught"); break;
                case SaleResult.NotSuitable: statusLabel.text = Loc.T("sale.wrong"); break;
                default: statusLabel.text = Loc.T("sale.nobody"); break;
            }

            Rebuild();
        }
    }
}
