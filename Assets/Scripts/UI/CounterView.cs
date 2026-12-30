using System.Collections.Generic;
using Pecunia.Core;
using Pecunia.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Pecunia.UI
{
    // Гра працює з об'єктами сцени (меню Pecunia → Setup shop UI): рухай їх як хочеш.
    public sealed partial class CounterView : MonoBehaviour
    {
        const int Cells = 40;
        const int BasketCells = 18;

        [SerializeField] ItemCatalog catalog;
        [SerializeField] HeroCatalog heroes;
        [SerializeField] RarityTable rarityTable;
        [SerializeField] int seed = 23012;
        [SerializeField] int startingMoney = 80;
        [SerializeField] int customersPerDay = 12;
        [SerializeField] int rent = 60;
        [SerializeField] string language = "uk";
        [SerializeField] float resultSeconds = 2.5f;
        [Header("Штрафи терпіння (частка шкали)")]
        [SerializeField, Range(0f, 1f)] float badOfferPenalty = 0.34f;
        [SerializeField, Range(0f, 1f)] float insultPenalty = 0.67f;
        [SerializeField, Range(0f, 1f)] float accusationPenalty = 0.5f;
        [SerializeField, Range(0f, 1f)] float noStockPenalty = 0.25f;

        [Tooltip("Як швидко міняється небо: 1 = увесь перехід ранок-день за секунду.")]
        [SerializeField] float sunSpeed = 0.15f;

        Sprite[] sky;
        Image skyBase, skyNext;
        float sun;
        int sunDay;

        GameAudio sounds;
        [Header("Прапорці складу та хмаринка")]
        [SerializeField] float flagSlide = 16f;
        [SerializeField] float cloudFadeSeconds = 0.35f;

        static readonly string[] FlagNames = { "Flag_Weapons", "Flag_Armors", "Flag_Amulets", "Flag_Resources", "Flag_Potions" };
        readonly RectTransform[] flags = new RectTransform[5];
        float flagBase;
        int tab;
        CanvasGroup cloud;
        CustomerVisit cloudVisit;

        Counter counter;
        DayCycle day;
        Sprite[] bodies = new Sprite[0];
        Sprite[] heads = new Sprite[0];
        bool inspecting, selling;
        string priceKey;
        float bannerTimer, chatDelay;
        CustomerVisit basketVisit;
        readonly List<ItemInstance> basket = new List<ItemInstance>();
        readonly Queue<string> chatQueue = new Queue<string>();
        readonly HashSet<string> usedPhrases = new HashSet<string>();

        Dictionary<string, RectTransform> scene;
        RectTransform stockRoot, basketRoot, heroRoot, heroSpot, patienceFill, tooltip, chatRoot;
        GameObject offerPanel, historyPanel, stockPanel, heroPanel, tavern, banner;
        Slider offerSlider;
        ScrollRect chatScroll;
        TextMeshProUGUI statusLabel, totalLabel, offerLabel, infoLabel, heroTitle, heroName, heroClass, heroWant,
            eventLabel, timeLabel, moneyLabel, queueLabel, rentLabel, historyLabel, bannerText, tavernButtonLabel;
        readonly List<RectTransform> queuePoints = new List<RectTransform>();

        void Awake()
        {
            TextAsset texts = Resources.Load<TextAsset>("Localization/" + language);
            Loc.Load(texts != null ? texts.text : string.Empty);
            Patience.BadOffer = badOfferPenalty;
            Patience.Insult = insultPenalty;
            Patience.FalseAccusation = accusationPenalty;
            Patience.NoStock = noStockPenalty;
            CreateGame();
            EnsureEventSystem();
            bodies = Resources.LoadAll<Sprite>("Avatars/Bodies");
            heads = Resources.LoadAll<Sprite>("Avatars/Heads");
            if (!Bind())
            {
                Debug.LogError("Спершу виконай меню Pecunia → Setup shop UI і збережи сцену.");
                enabled = false;
                return;
            }

            sounds = FindAnyObjectByType<GameAudio>();
            BuildOverlay();
            SetupMasters();
            day.CallCustomer();
        }

        void Update()
        {
            TickChat();
            TickCustomer();
            TickSky();
            TickFlags();
            TickCloud();
            TickDialog();
            TickMusic();
        }

        void CreateGame()
        {
            if (counter != null)
                counter.Changed -= Rebuild;

            var rng = new SeededRng(seed);
            counter = new Counter(catalog, heroes, rarityTable, rng, startingMoney);
            day = new DayCycle(counter, heroes, catalog, rng, customersPerDay, rent);
            day.Events = Resources.LoadAll<EventDef>("Events");
            counter.MasterPriceFactor = masterPriceFactor;
            counter.RepPerItem = repPerItem;
            counter.RepPerStack = repPerStack;
            counter.DiscountPerTier = discountPerTier;
            counter.AddStarterStock();
            counter.Changed += Rebuild;
        }

        void OnDestroy()
        {
            if (counter != null)
                counter.Changed -= Rebuild;
        }

        // Ранок, день і вечір плавно перетікають один в одного.
        void SetupSky()
        {
            string[] names = { "Morning", "Day", "Evening" };
            var found = new List<Sprite>();
            foreach (string part in names)
            {
                Sprite[] sprites = Resources.LoadAll<Sprite>("UI/UI_Elements/Background_" + part + "_Temnolissia");
                if (sprites.Length > 0)
                    found.Add(sprites[0]);
            }

            if (found.Count != names.Length || !scene.ContainsKey("Background"))
            {
                Debug.LogWarning("Не знайдено три фони ранку, дня та вечора.");
                return;
            }

            sky = found.ToArray();
            skyBase = scene["Background"].GetComponent<Image>();
            RectTransform layer = CreateRect("NextSky", scene["Background"]);
            Stretch(layer);
            layer.SetAsFirstSibling();
            skyNext = layer.gameObject.AddComponent<Image>();
            skyNext.raycastTarget = false;
            sunDay = 0;
        }

        void TickSky()
        {
            if (sky == null || day.IsEvening)
                return;

            float target = day.CustomersToday > 1
                ? Mathf.Clamp01((day.Served - 1f) / (day.CustomersToday - 1f)) * 2f : 0f;
            // Новий день починається одразу з ранку, далі сонце рухається плавно.
            if (sunDay != day.Day)
            {
                sunDay = day.Day;
                sun = target;
            }
            else
                sun = Mathf.MoveTowards(sun, target, Time.deltaTime * sunSpeed);

            int from = sun < 1f ? 0 : 1;
            skyBase.sprite = sky[from];
            skyNext.sprite = sky[from + 1];
            skyNext.color = new Color(1f, 1f, 1f, Mathf.Clamp01(sun - from));
        }

        static int TabOf(ItemDef def)
        {
            if (def == null)
                return 3;

            switch (def.category)
            {
                case ItemCategory.Weapon: return 0;
                case ItemCategory.Armor: return 1;
                case ItemCategory.Trinket: return 2;
                case ItemCategory.Consumable: return 4;
                default: return 3;
            }
        }

        void SetupFlags()
        {
            flagBase = float.MaxValue;
            for (int i = 0; i < FlagNames.Length; i++)
            {
                if (!scene.TryGetValue(FlagNames[i], out flags[i]))
                    continue;

                int index = i;
                flagBase = Mathf.Min(flagBase, flags[i].anchoredPosition.x);
                flags[i].GetComponent<Image>().raycastTarget = true;
                Click(FlagNames[i], Sfx.Item, () => { tab = index; Rebuild(); });
                var hover = flags[i].gameObject.AddComponent<SlotHover>();
                hover.enter = position => ShowHint(Loc.T("tab." + index), position);
                hover.exit = () => tooltip.gameObject.SetActive(false);
            }
        }

        // Вибраний прапорець висунутий і яскравий, інші заправлені й темніші.
        void TickFlags()
        {
            for (int i = 0; i < flags.Length; i++)
            {
                if (flags[i] == null)
                    continue;

                Vector2 position = flags[i].anchoredPosition;
                position.x = Mathf.MoveTowards(position.x, flagBase + (i == tab ? flagSlide : 0f), Time.deltaTime * 120f);
                flags[i].anchoredPosition = position;
                flags[i].GetComponent<Image>().color = i == tab ? Color.white : new Color(0.6f, 0.6f, 0.6f, 1f);
            }
        }

        void ToggleStock()
        {
            bool open = !stockPanel.activeSelf;
            stockPanel.SetActive(open);
            foreach (RectTransform flag in flags)
            {
                if (flag != null)
                    flag.gameObject.SetActive(open);
            }
        }

        void ShowHint(string text, Vector2 position)
        {
            tooltip.GetComponentInChildren<TextMeshProUGUI>().text = text;
            tooltip.gameObject.SetActive(true);
            tooltip.SetAsLastSibling();
            tooltip.pivot = new Vector2(0f, 1f);
            tooltip.position = position;
        }

        // Хмаринка плавно з'являється з новим клієнтом і тане після угоди.
        void TickCloud()
        {
            if (cloud == null)
            {
                GameObject card = scene["HeroCard"].gameObject;
                cloud = card.GetComponent<CanvasGroup>();
                if (cloud == null)
                    cloud = card.AddComponent<CanvasGroup>();
                cloud.blocksRaycasts = false;
                cloud.alpha = 0f;
                card.SetActive(true);
            }

            CustomerVisit visit = day.IsEvening ? null : counter.Visit;
            if (visit != cloudVisit)
            {
                cloudVisit = visit;
                cloud.alpha = 0f;
            }

            bool talking = visit != null && !banner.activeSelf;
            cloud.alpha = Mathf.MoveTowards(cloud.alpha, talking ? 1f : 0f,
                Time.deltaTime / Mathf.Max(0.01f, cloudFadeSeconds));
        }

        bool Bind()
        {
            scene = new Dictionary<string, RectTransform>();
            foreach (RectTransform rect in FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!scene.ContainsKey(rect.name))
                    scene.Add(rect.name, rect);
            }

            if (!scene.ContainsKey("HeroSpot") || !scene.ContainsKey("PlayerCells"))
                return false;

            stockRoot = scene["PlayerCells"];
            heroRoot = scene["HeroCells"];
            basketRoot = scene["DealCells"];
            heroSpot = scene["HeroSpot"];
            stockPanel = scene["Inventory_Player"].gameObject;
            heroPanel = scene["Inventory_Hero"].gameObject;
            offerPanel = scene["OfferPanel"].gameObject;
            historyPanel = scene["HistoryPanel"].gameObject;
            heroTitle = Label("HeroTitle");
            heroName = Label("HeroName");
            heroClass = Label("HeroClass");
            heroWant = Label("HeroWant");
            infoLabel = Label("HeroInfo");
            eventLabel = Label("EventText");
            statusLabel = Label("Message");
            totalLabel = Label("Summary");
            offerLabel = Label("OfferLabel");
            historyLabel = Label("HistoryText");
            timeLabel = Label("TimeText");
            moneyLabel = Label("MoneyText");
            queueLabel = Label("QueueText");
            rentLabel = Label("RentText");
            SetupFlags();
            for (int i = 1; scene.ContainsKey("Point" + i); i++)
                queuePoints.Add(scene["Point" + i]);

            var table = basketRoot.GetComponent<GridLayoutGroup>();
            var shelf = stockRoot.GetComponent<GridLayoutGroup>();
            table.cellSize = shelf.cellSize;
            table.spacing = shelf.spacing;
            table.childAlignment = TextAnchor.MiddleCenter;
            SetupSky();

            RectTransform bar = scene["PatienceBar"];
            patienceFill = (RectTransform)bar.Find("Fill");
            offerSlider = MakeSlider(scene["OfferPanel"], new Vector2(10f, 8f));
            offerPanel.SetActive(false);
            historyPanel.SetActive(false);

            SetupDialog();
            Click("Next", Sfx.Bell, NextCustomer);
            Click("DealDone", Sfx.Gavel, Confirm);
            Click("Torg", Sfx.Scales, ToggleScales);
            Click("Loopa", Sfx.Loupe, ToggleInspect);
            Click("Ukazka", Sfx.Pointer, Expose);
            Click("NoItems", Sfx.NoStock, NoStock);
            Click("Inventory", Sfx.Chest, ToggleStock);
            Click("Book", Sfx.Book, ToggleHistory);
            // Клац по імені героя ставить або знімає позначку «гівнюк».
            heroName.raycastTarget = true;
            Click("HeroName", Sfx.Item, ToggleMark);
            return true;
        }

        TextMeshProUGUI Label(string name)
        {
            return scene[name].GetComponent<TextMeshProUGUI>();
        }

        void Click(string name, Sfx sound, UnityEngine.Events.UnityAction action)
        {
            if (!scene.TryGetValue(name, out RectTransform target))
            {
                Debug.LogWarning("Немає кнопки в сцені: " + name);
                return;
            }

            var button = target.GetComponent<Button>();
            if (button == null)
                button = target.gameObject.AddComponent<Button>();
            button.targetGraphic = target.GetComponent<Graphic>();
            button.onClick.AddListener(() => Sound(sound));
            button.onClick.AddListener(action);
        }

        // Банер угоди, таверна та підказка живуть на окремому полотні поверх крамниці.
        void BuildOverlay()
        {
            var canvasObject = new GameObject("Overlay", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            BuildTavern(canvasObject.transform);
            BuildBanner(canvasObject.transform);

            GameObject prefab = Resources.Load<GameObject>("UI/Tooltip");
            GameObject tip = prefab != null ? Instantiate(prefab) : UiParts.CreateTooltip();
            tooltip = (RectTransform)tip.transform;
            tooltip.SetParent(canvasObject.transform, false);
            tip.SetActive(false);
        }

        void Sound(Sfx sound)
        {
            if (sounds != null)
                sounds.Play(sound);
        }

        void TickMusic()
        {
            if (sounds == null)
                return;

            sounds.SetMusic(tavern.activeSelf ? Music.Tavern : Music.Forest);
        }

        void Rebuild()
        {
            if (stockRoot == null)
                return;

            tooltip.gameObject.SetActive(false);
            CustomerVisit visit = day.IsEvening ? null : counter.Visit;
            if (visit != basketVisit)
            {
                basketVisit = visit;
                basket.Clear();
                offerPanel.SetActive(false);
            }

            bool here = visit != null && !visit.fled;
            if (!here)
                inspecting = false;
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

            var mine = new List<ItemInstance>();
            for (int i = counter.Stock.Items.Count - 1; i >= 0; i--)
            {
                if (!basket.Contains(counter.Stock.Items[i]) && TabOf(counter.Def(counter.Stock.Items[i])) == tab)
                    mine.Add(counter.Stock.Items[i]);
            }

            var theirs = here ? visit.bag.FindAll(item => !basket.Contains(item)) : new List<ItemInstance>();
            System.Action<ItemInstance> put = null, take = null;
            if (request)
            {
                put = Put;
                take = item =>
                {
                    Sound(Sfx.Item);
                    if (Stacks(item))
                        basket.RemoveAll(other => other.defId == item.defId);
                    else
                        basket.Remove(item);
                    Changed();
                };
            }

            Label("PlayerTitle").text = Loc.T("tab." + tab);
            Fill(stockRoot, mine, Cells, put);
            Fill(heroRoot, theirs, Cells, null);
            // На столі лише викладені речі, того ж розміру, що й в інвентарі.
            Fill(basketRoot, basket, -1, take);

            heroPanel.SetActive(visit != null);
            heroTitle.text = visit != null ? visit.hero.name : "";
            heroName.text = visit != null ? (visit.hero.marked ? "✖ " : "") + visit.hero.name : "";
            heroClass.text = visit != null ? Loc.T("title." + (int)visit.hero.discipline + "." + visit.hero.title) + " · " + HeroTitle(visit.hero.typeId) + " · " + Loc.T("trust", visit.hero.trust) : "";
            if (here && !visit.served)
            {
                // Без панелі запиту інформація лишається на старому місці.
                infoLabel.text = requestPanel == null ? Request(visit) + " " + Info(visit) : "";
            }
            eventLabel.text = Loc.T("rating", counter.Rating)
                + (day.Current != null ? "   " + Loc.T("news.event", Loc.T("event." + day.Current.id)) : "");
            timeLabel.text = day.Day + " · " + PhaseName(day.Phase);
            moneyLabel.text = counter.Money.ToString();
            queueLabel.text = day.Served + "/" + day.CustomersToday;
            rentLabel.text = day.Rent.ToString();

            ShowFigure(heroSpot, visit != null ? visit.hero : null);
            ShowQueue();
            RefreshOffer();
        }

        // Хто чекає на стежці: перша точка найближча до крамниці.
        void ShowQueue()
        {
            counter.FillQueue(queuePoints.Count);
            int waiting = day.IsEvening ? 0 : day.CustomersToday - day.Served;
            for (int i = 0; i < queuePoints.Count; i++)
                ShowFigure(queuePoints[i], i < waiting && i < counter.Upcoming.Count ? counter.Upcoming[i] : null);
        }

        // Фігура з тіла та голови всередині точки; сама точка задає місце й розмір.
        void ShowFigure(RectTransform spot, HeroInstance hero)
        {
            Image marker = spot.GetComponent<Image>();
            if (marker != null)
                marker.enabled = false;
            Clear(spot);
            if (hero == null)
                return;

            AddLayer(spot, bodies, hero.look);
            AddLayer(spot, heads, hero.look / 997);
        }

        // Номер вигляду береться з героя, тому аватар не змінюється.
        static void AddLayer(RectTransform box, Sprite[] set, int number)
        {
            if (set.Length == 0)
                return;

            var layer = CreateRect("Layer", box);
            Stretch(layer);
            var image = layer.gameObject.AddComponent<Image>();
            image.sprite = set[number % set.Length];
            image.preserveAspect = true;
            image.raycastTarget = false;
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

        void ShowOffer(float value)
        {
            if (offerLabel == null)
                return;

            offerLabel.text = Loc.T("offer.label", Mathf.RoundToInt(value));
            totalLabel.text = basket.Count == 0 ? Loc.T("total.empty")
                : Summary(offerPanel.activeSelf ? Mathf.RoundToInt(value) : Asked());
        }

        // Молоток: за ціною з повзунка, якщо ваги відкриті, інакше за названою.
        void Confirm()
        {
            if (banner.activeSelf || basket.Count == 0)
            {
                statusLabel.text = Loc.T("total.empty");
                return;
            }

            int price = offerPanel.activeSelf ? Mathf.RoundToInt(offerSlider.value) : Asked();
            if (selling)
                Deliver(price);
            else
                Purchase(price);
        }

        string People()
        {
            var jerks = new List<string>();
            var friends = new List<string>();
            foreach (HeroInstance hero in counter.Regulars)
            {
                if (hero.marked)
                    jerks.Add(hero.name + " (" + hero.trust + ")" + (hero.alive ? "" : " †"));
                else if (hero.alive && hero.trust >= 65)
                    friends.Add(hero.name + " (" + hero.trust + ")");
            }

            return Loc.T("book.jerks") + "\n" + (jerks.Count > 0 ? string.Join(", ", jerks) : "—")
                + "\n\n" + Loc.T("book.friends") + "\n" + (friends.Count > 0 ? string.Join(", ", friends) : "—");
        }

        void ToggleMark()
        {
            CustomerVisit visit = counter.Visit;
            if (visit == null || visit.hero == null)
                return;

            visit.hero.marked = !visit.hero.marked;
            statusLabel.text = Loc.T(visit.hero.marked ? "mark.on" : "mark.off", visit.hero.name);
            Rebuild();
        }

        // Книга гортається: угоди, потім знайомі, потім закривається.
        int bookPage;

        void ToggleHistory()
        {
            bookPage = historyPanel.activeSelf ? bookPage + 1 : 0;
            historyPanel.SetActive(bookPage < 2);
            if (bookPage == 1)
            {
                historyLabel.text = People();
                return;
            }

            var lines = new List<string>();
            for (int i = counter.Journal.Entries.Count - 1; i >= 0 && lines.Count < 14; i--)
            {
                JournalEntry entry = counter.Journal.Entries[i];
                if (entry.kind != "buy" && entry.kind != "sell")
                    continue;

                ItemDef def = catalog.Find(entry.itemDefId);
                lines.Add(Loc.T("history." + entry.kind, entry.day, def != null ? def.displayName : entry.itemDefId,
                    entry.price, entry.heroName));
            }

            historyLabel.text = lines.Count > 0 ? string.Join("\n", lines) : Loc.T("history.empty");
        }

        void ToggleInspect()
        {
            CustomerVisit visit = counter.Visit;
            if (visit == null || visit.fled || visit.intent != DealIntent.Sell || !visit.bag.Contains(visit.item))
            {
                inspecting = false;
                statusLabel.text = Loc.T("loupe.only");
                return;
            }

            inspecting = !inspecting;
            if (inspecting && !saidLoupe)
            {
                saidLoupe = true;
                HeroTypeDef type = heroes.Find(visit.hero.typeId);
                React(null, !Appraisal.IsFake(visit.item) ? "loupe_ok"
                    : type != null && type.plantsFakes ? "loupe_nervous" : "loupe_unsure");
            }
            statusLabel.text = inspecting ? Loc.T("loupe.on") : Loc.T("loupe.off");
        }

        void Expose()
        {
            CustomerVisit visit = counter.Visit;
            HeroTypeDef type = visit != null && visit.hero != null ? heroes.Find(visit.hero.typeId) : null;
            switch (counter.Expose())
            {
                case OfferResult.Accepted:
                    React("seller.expose", type != null && type.plantsFakes ? "ultimatum" : "exposed");
                    break;
                case OfferResult.Countered: React(null, "offended"); break;
                case OfferResult.Left: saidGoodbye = true; React("seller.expose", "grab"); break;
                default: statusLabel.text = Loc.T("expose.none"); break;
            }
        }

        void NoStock()
        {
            CustomerVisit visit = counter.Visit;
            if (visit == null || visit.fled || visit.served || visit.intent != DealIntent.Request)
                return;

            basket.Clear();
            bool stays = counter.SayNoStock();
            saidGoodbye = !stays;
            React("seller.nostock", !stays ? "nostock_leave"
                : string.IsNullOrEmpty(visit.wantDefId) ? "wish_gear" : "wish_item");
            Rebuild();
        }

        void ToggleScales()
        {
            offerPanel.SetActive(!offerPanel.activeSelf);
            if (offerPanel.activeSelf && !saidHaggle && basket.Count > 0)
            {
                saidHaggle = true;
                React(null, "haggle_start");
            }
        }

        void Purchase(int offer)
        {
            bool bargaining = offerPanel.activeSelf;
            var words = talkVisit != null ? Words(talkVisit) : null;
            if (words != null)
                words["price"] = offer.ToString();
            statusLabel.text = "";
            switch (counter.BuyBasket(new List<ItemInstance>(basket), offer))
            {
                case OfferResult.Accepted: inspecting = false; break;
                case OfferResult.Countered:
                    var reply = Words(talkVisit);
                    React(bargaining ? "seller.offer" : null, null, words);
                    Enqueue(false, "counter", talkVisit, reply);
                    break;
                case OfferResult.Left: saidGoodbye = true; React(null, "angry_leave"); break;
                case OfferResult.NotEnoughMoney: React("seller.nomoney", null); break;
                default: statusLabel.text = Loc.T("deal.failed"); break;
            }

            Rebuild();
        }

        void Deliver(int ask)
        {
            statusLabel.text = "";
            var words = talkVisit != null ? Words(talkVisit) : null;
            if (words != null)
                words["price"] = ask.ToString();
            switch (counter.SellBasket(new List<ItemInstance>(basket), ask))
            {
                case SaleResult.Sold: break;
                case SaleResult.Countered:
                    var reply = Words(talkVisit);
                    React("seller.offer", null, words);
                    Enqueue(false, "too_expensive", talkVisit, reply);
                    break;
                case SaleResult.Left: saidGoodbye = true; React(null, "angry_leave"); break;
                case SaleResult.Caught: saidGoodbye = true; React(null, "caught"); break;
                case SaleResult.NotSuitable: React(null, "wrong"); break;
                default: statusLabel.text = Loc.T("sale.nobody"); break;
            }

            Rebuild();
        }

        // Стек кладеться одним кліком: стільки, скільки просить герой.
        void Put(ItemInstance item)
        {
            Sound(Sfx.Item);
            CustomerVisit visit = counter.Visit;
            int count = 1;
            if (visit != null && visit.wantDefId == item.defId)
                count = Mathf.Max(1, visit.wantCount - basket.FindAll(other => other.defId == item.defId).Count);

            for (int i = counter.Stock.Items.Count - 1; i >= 0 && count > 0; i--)
            {
                ItemInstance next = counter.Stock.Items[i];
                bool same = next == item || (Stacks(item) && next.defId == item.defId);
                if (same && !basket.Contains(next))
                {
                    basket.Add(next);
                    count--;
                }
            }

            Changed();
        }

        bool Stacks(ItemInstance item)
        {
            ItemDef def = counter.Def(item);
            return def != null && !Appraisal.IsGear(def);
        }

        // Одна комірка на кожну річ або на весь стек.
        List<ItemInstance> Grouped(IReadOnlyList<ItemInstance> items, Dictionary<string, int> counts)
        {
            var cells = new List<ItemInstance>();
            foreach (ItemInstance item in items)
            {
                if (!Stacks(item))
                    cells.Add(item);
                else if (counts.ContainsKey(item.defId))
                    counts[item.defId]++;
                else
                {
                    counts[item.defId] = 1;
                    cells.Add(item);
                }
            }

            return cells;
        }

        static string ConditionText(int condition)
        {
            string color = condition >= 75 ? "#57d957" : condition >= 50 ? "#ffd83d" : condition >= 25 ? "#ff9a2e" : "#ff4a4a";
            return "<color=" + color + ">" + condition + "</color>";
        }

        void Changed()
        {
            if (counter.Visit != null)
                counter.Visit.counterTotal = 0;
            Rebuild();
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

        void Fill(RectTransform root, IReadOnlyList<ItemInstance> items, int cells, System.Action<ItemInstance> click)
        {
            Clear(root);
            var counts = new Dictionary<string, int>();
            items = Grouped(items, counts);
            if (cells < 0)
                cells = items.Count;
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
                    // Порожня комірка вже намальована на панелі.
                    back.color = new Color(0f, 0f, 0f, 0f);
                    icon.enabled = false;
                    label.text = "";
                    continue;
                }

                ItemInstance item = items[i];
                ItemDef def = counter.Def(item);
                Color tint = RarityColor(def);
                tint.a = 0.75f;
                back.color = tint;
                icon.sprite = def != null ? def.sprite : null;
                icon.enabled = icon.sprite != null;
                label.text = icon.enabled ? "" : ItemName(item);
                label.overflowMode = TextOverflowModes.Ellipsis;
                // У кутку: кількість у стеку або міцність спорядження.
                if (def != null)
                {
                    string corner = Appraisal.IsGear(def) ? ConditionText(item.condition) : "×" + counts[item.defId];
                    label.text = icon.enabled ? corner : label.text + "\n" + corner;
                    label.alignment = icon.enabled ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.Center;
                }

                if (click != null)
                {
                    var drag = slot.AddComponent<DragItem>();
                    drag.slot = (RectTransform)basketRoot.parent;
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
                if (Appraisal.IsGear(def))
                {
                    text += "\n" + Loc.T("tip.condition", ConditionText(item.condition));
                    if (def.discipline != Discipline.Any)
                        text += "\n" + Loc.T("discipline." + (int)def.discipline + "." + (int)def.category);
                }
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

        string ItemName(ItemInstance item)
        {
            ItemDef def = catalog != null ? catalog.Find(item.defId) : null;
            string name = def != null ? Loc.Or("item." + def.id, def.displayName) : item.defId;
            int plus = item.studied >= Appraisal.Steps ? item.plus : item.shownPlus;
            return plus > 0 ? name + " +" + plus : name;
        }

        static string PlusText(ItemInstance item, int step)
        {
            if (step <= 0)
                return "+" + item.shownPlus + "?";

            Appraisal.Range(item, step, out int low, out int high);
            return low == high ? "+" + low : "+" + low + "…+" + high;
        }

        static string Want(CustomerVisit visit)
        {
            string want = Loc.T("want." + (int)visit.wantCategory);
            if (visit.wantCategory == ItemCategory.Weapon || visit.wantCategory == ItemCategory.Armor)
                want += " (" + Loc.T("discipline." + (int)visit.hero.discipline + "." + (int)visit.wantCategory) + ")";
            int index = (int)visit.wantRarity - (int)ItemRarity.White;
            return index > 0 ? want + " " + Loc.T("rarity." + index) : want;
        }

        string Request(CustomerVisit visit)
        {
            if (visit.intent == DealIntent.Request)
            {
                ItemDef wanted = string.IsNullOrEmpty(visit.wantDefId) ? null : catalog.Find(visit.wantDefId);
                return wanted != null
                    ? Loc.T("want.item", Loc.Or("item." + wanted.id, wanted.displayName), visit.budget, Mathf.Max(1, visit.wantCount))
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

        string HeroTitle(string typeId)
        {
            HeroTypeDef type = heroes != null ? heroes.Find(typeId) : null;
            return type != null ? type.displayName : typeId;
        }

        static string PhaseName(DayPhase phase)
        {
            return Loc.T("phase." + phase.ToString().ToLowerInvariant());
        }

        Slider MakeSlider(Transform parent, Vector2 position)
        {
            var root = CreateRect("OfferSlider", parent);
            PlaceBottom(root, position.x, position.y, 360f, 24f);
            var back = root.gameObject.AddComponent<Image>();
            back.color = new Color(0.3f, 0.25f, 0.18f, 1f);

            var area = CreateRect("HandleArea", root);
            Stretch(area);
            area.offsetMin = new Vector2(16f, 0f);
            area.offsetMax = new Vector2(-16f, 0f);

            var handle = CreateRect("Handle", area);
            handle.sizeDelta = new Vector2(32f, 0f);
            var knob = handle.gameObject.AddComponent<Image>();
            knob.color = new Color(0.91f, 0.7f, 0.18f, 1f);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.targetGraphic = knob;
            slider.handleRect = handle;
            slider.minValue = 1;
            slider.maxValue = 2;
            slider.wholeNumbers = true;
            slider.onValueChanged.AddListener(ShowOffer);
            return slider;
        }

        static void PlaceBottom(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

    }
}
