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
    public sealed class CounterView : MonoBehaviour
    {
        [SerializeField] ItemCatalog catalog;
        [SerializeField] HeroCatalog heroes;
        [SerializeField] RarityTable rarityTable;
        [SerializeField] int seed = 23012;
        [SerializeField] int startingMoney = 80;
        [SerializeField] int customersPerDay = 12;
        [SerializeField] int rent = 60;
        [SerializeField] bool debugTools;
        [SerializeField] string language = "uk";

        DayCycle day;
        GameObject tavern;
        RectTransform chatRoot;
        TextMeshProUGUI tavernButtonLabel;
        readonly Queue<string> chatQueue = new Queue<string>();
        float chatDelay;
        TextMeshProUGUI nextLabel;

        Counter counter;
        ScrollRect chatScroll;
        RectTransform stockRoot;
        RectTransform visitRoot;
        TextMeshProUGUI moneyLabel;
        TextMeshProUGUI eventLabel;
        TextMeshProUGUI statusLabel;
        bool inspecting;
        Slider offerSlider;
        TextMeshProUGUI offerLabel;
        CustomerVisit offeredTo;
        string offeredUid;
        string slotUid;
        CustomerVisit slotVisit;
        RectTransform slot;
        TextMeshProUGUI slotLabel;
        TextMeshProUGUI offerButtonLabel;

        Sprite[] bodies = new Sprite[0];
        Sprite[] heads = new Sprite[0];

        void Awake()
        {
            TextAsset texts = Resources.Load<TextAsset>("Localization/" + language);
            Loc.Load(texts != null ? texts.text : string.Empty);
            CreateGame();
            EnsureEventSystem();
            bodies = Resources.LoadAll<Sprite>("Avatars/Bodies");
            heads = Resources.LoadAll<Sprite>("Avatars/Heads");
            BuildCanvas();
            day.CallCustomer();
        }

        void CreateGame()
        {
            if (counter != null)
                counter.Changed -= Rebuild;

            var rng = new SeededRng(seed);
            counter = new Counter(catalog, heroes, rarityTable, rng, startingMoney);
            day = new DayCycle(counter, heroes, catalog, rng, customersPerDay, rent);
            day.Events = Resources.LoadAll<EventDef>("Events");
            // Стартовий товар, щоб зранку було що продавати.
            for (int i = 0; i < 8; i++)
                counter.AddRandomStock();
            counter.Changed += Rebuild;
        }

        void OnDestroy()
        {
            if (counter != null)
                counter.Changed -= Rebuild;
        }

        void Update()
        {
            TickChat();
            if (inspecting)
                counter.TickInspection(Time.deltaTime);
        }

        void Rebuild()
        {
            if (moneyLabel != null)
            {
                moneyLabel.text = Loc.T("header", day.Day, PhaseName(day.Phase), counter.Money, day.Served, day.CustomersToday, day.Rent);
                eventLabel.text = day.Current != null ? Loc.T("news.event", Loc.T("event." + day.Current.id)) : "";
            }

            if (nextLabel != null)
                nextLabel.text = day.GameOver ? Loc.T("btn.restart")
                    : day.IsEvening ? Loc.T("btn.newday")
                    : day.CanCallCustomer ? Loc.T("btn.next") : Loc.T("btn.close");

            CustomerVisit visit = counter.Visit;
            if (visit == null || visit.fled)
                inspecting = false;

            if (visit != slotVisit || (slotUid != null && counter.Stock.Find(slotUid) == null))
            {
                slotVisit = visit;
                slotUid = null;
            }

            bool request = !day.IsEvening && visit != null && !visit.fled && visit.intent == DealIntent.Request;
            if (slot != null)
            {
                slot.gameObject.SetActive(request);
                ItemInstance placed = slotUid != null ? counter.Stock.Find(slotUid) : null;
                slotLabel.text = placed != null ? Describe(placed) : Loc.T("slot.empty");
                offerButtonLabel.text = request ? Loc.T("btn.sell") : Loc.T("btn.offer");
            }

            RebuildStock();
            RebuildVisit();
            RefreshOffer();
        }

        static string PhaseName(DayPhase phase)
        {
            return Loc.T("phase." + phase.ToString().ToLowerInvariant());
        }

        void RefreshOffer()
        {
            if (offerSlider == null)
                return;

            CustomerVisit visit = counter.Visit;
            bool request = visit != null && visit.intent == DealIntent.Request;
            bool active = visit != null && !visit.fled && visit.hero != null && (!request || slotUid != null);
            offerSlider.interactable = active;
            string uid = request ? slotUid : null;
            if (active && (visit != offeredTo || uid != offeredUid))
            {
                offeredTo = visit;
                offeredUid = uid;
                int price = request ? counter.SuggestedPrice(counter.Stock.Find(slotUid)) : visit.price;
                offerSlider.maxValue = Mathf.Max(2, price * 3);
                offerSlider.value = price;
            }
            ShowOffer(offerSlider.value);
        }

        void ShowOffer(float value)
        {
            if (offerLabel != null)
                offerLabel.text = Loc.T("offer.label", Mathf.RoundToInt(value));
        }

        void Offer()
        {
            if (counter.Visit != null && counter.Visit.intent == DealIntent.Request)
            {
                Sell();
                return;
            }

            switch (counter.MakeOffer(Mathf.RoundToInt(offerSlider.value)))
            {
                case OfferResult.Accepted:
                    inspecting = false;
                    statusLabel.text = Loc.T("deal.shake");
                    break;
                case OfferResult.Countered:
                    statusLabel.text = Loc.T("deal.counter", counter.Visit.price);
                    break;
                case OfferResult.Left:
                    statusLabel.text = Loc.T("deal.impatient");
                    break;
                case OfferResult.NotEnoughMoney:
                    statusLabel.text = Loc.T("deal.nomoney");
                    break;
                default:
                    statusLabel.text = Loc.T("deal.nobody");
                    break;
            }
        }

        void Sell()
        {
            if (slotUid == null)
            {
                statusLabel.text = Loc.T("sale.putfirst");
                return;
            }

            switch (counter.SellRequested(slotUid, Mathf.RoundToInt(offerSlider.value)))
            {
                case SaleResult.Sold: statusLabel.text = Loc.T("sale.sold"); break;
                case SaleResult.Countered: statusLabel.text = Loc.T("sale.counter", counter.Visit.price); break;
                case SaleResult.Left: statusLabel.text = Loc.T("sale.left"); break;
                case SaleResult.Caught: statusLabel.text = Loc.T("sale.caught"); break;
                case SaleResult.NotSuitable: statusLabel.text = Loc.T("sale.wrong"); break;
                default: statusLabel.text = Loc.T("sale.nobody"); break;
            }
        }

        void Expose()
        {
            switch (counter.Expose())
            {
                case OfferResult.Accepted: statusLabel.text = Loc.T("expose.ok", counter.Visit.price); break;
                case OfferResult.Countered: statusLabel.text = Loc.T("expose.offended"); break;
                case OfferResult.Left: statusLabel.text = Loc.T("expose.fled"); break;
                default: statusLabel.text = Loc.T("expose.none"); break;
            }
        }

        string ItemName(ItemInstance item)
        {
            if (!string.IsNullOrEmpty(item.fancyName))
                return Loc.T(item.fancyName);

            ItemDef def = catalog != null ? catalog.Find(item.defId) : null;
            return def != null ? Loc.Or("item." + def.id, def.displayName) : item.defId;
        }

        static string PowerText(ItemInstance item, int step)
        {
            if (step <= 0)
                return Loc.T("power.guess", item.apparentPower);

            Appraisal.Range(item, step, out int low, out int high);
            return Loc.T("power.value", low == high ? low.ToString() : low + "–" + high);
        }

        string Describe(ItemInstance item)
        {
            return Loc.T("item.describe", ItemName(item), PowerText(item, item.studied), item.condition);
        }

        void RebuildStock()
        {
            if (stockRoot == null)
                return;

            Clear(stockRoot);
            IReadOnlyList<ItemInstance> items = counter.Stock.Items;
            if (items.Count == 0)
            {
                AddLine(stockRoot, Loc.T("stock.empty"));
                return;
            }

            // Поки без прокрутки: показуємо 21 найновішу річ.
            for (int i = items.Count - 1; i >= Mathf.Max(0, items.Count - 21); i--)
            {
                ItemInstance item = items[i];
                var card = CreateRect("Card", stockRoot);
                card.gameObject.AddComponent<Image>().color = new Color(0.3f, 0.25f, 0.18f, 1f);
                var text = CreateText(Describe(item), card, 20, TextAnchor.MiddleCenter);
                Stretch(text.rectTransform);
                ItemDef def = catalog.Find(item.defId);
                if (def != null && def.sprite != null)
                {
                    var icon = CreateRect("Icon", card);
                    icon.anchorMin = Vector2.zero;
                    icon.anchorMax = new Vector2(0f, 1f);
                    icon.offsetMin = new Vector2(6f, 6f);
                    icon.offsetMax = new Vector2(78f, -6f);
                    var image = icon.gameObject.AddComponent<Image>();
                    image.sprite = def.sprite;
                    image.preserveAspect = true;
                    text.rectTransform.offsetMin = new Vector2(82f, 0f);
                }
                var drag = card.gameObject.AddComponent<DragItem>();
                drag.slot = slot;
                string uid = item.uid;
                drag.picked = () => { slotUid = uid; Rebuild(); };
            }
        }

        void RebuildVisit()
        {
            if (visitRoot == null)
                return;

            Clear(visitRoot);
            if (day.IsEvening)
            {
                AddLine(visitRoot, Loc.T("visit.news"));
                int first = Mathf.Max(0, day.News.Count - 12);
                for (int i = first; i < day.News.Count; i++)
                    AddLine(visitRoot, day.News[i]);
                return;
            }

            CustomerVisit visit = counter.Visit;
            if (visit == null || visit.hero == null)
            {
                AddLine(visitRoot, Loc.T("visit.nobody"));
                return;
            }

            if (visit.fled)
            {
                AddLine(visitRoot, Loc.T("visit.leaving", visit.hero.name));
                return;
            }

            AddAvatar(visit.hero);
            string who = visit.hero.name + " (" + HeroTitle(visit.hero.typeId) + ")";
            if (visit.intent == DealIntent.Request)
            {
                AddLine(visitRoot, Loc.T("visit.want", who, Want(visit)));
                return;
            }

            int step = Mathf.Min(visit.revealedFacts, Appraisal.Steps);
            if (!string.IsNullOrEmpty(visit.greeting))
                AddLine(visitRoot, "«" + visit.greeting + "»");
            AddLine(visitRoot, Loc.T("visit.sells", who, ItemName(visit.item), visit.price));
            AddLine(visitRoot, Loc.T("visit.looks", visit.item.apparentPower, visit.claimedCondition));
            AddLine(visitRoot, Loc.T("visit.nerves", Mathf.RoundToInt(visit.nervousness)));
            AddLine(visitRoot, step == 0 ? Loc.T("visit.nothing") : Loc.T("visit.under", PowerText(visit.item, step)));
            if (Appraisal.HasEvidence(visit.item, step))
                AddLine(visitRoot, Loc.T("visit.suspicious"));
        }

        static string Want(CustomerVisit visit)
        {
            string want = Loc.T("want." + (int)visit.wantCategory);
            int index = (int)visit.wantRarity - (int)ItemRarity.White;
            return index > 0 ? want + " " + Loc.T("rarity." + index) : want;
        }

        // Аватар складається з тіла та голови; номер береться з героя, тому він не змінюється.
        void AddAvatar(HeroInstance hero)
        {
            if (bodies.Length == 0 && heads.Length == 0)
                return;

            var box = CreateRect("Avatar", visitRoot);
            var size = box.gameObject.AddComponent<LayoutElement>();
            size.minHeight = 220f;
            AddLayer(box, bodies, hero.look);
            AddLayer(box, heads, hero.look / 997);
        }

        static void AddLayer(RectTransform box, Sprite[] set, int number)
        {
            if (set.Length == 0)
                return;

            var layer = CreateRect("Layer", box);
            Stretch(layer);
            var image = layer.gameObject.AddComponent<Image>();
            image.sprite = set[number % set.Length];
            image.preserveAspect = true;
        }

        void Accept()
        {
            CustomerVisit visit = counter.Visit;
            if (visit == null || visit.fled || visit.intent != DealIntent.Sell)
                return;

            if (visit.intent == DealIntent.Sell && counter.Money < visit.price)
            {
                statusLabel.text = Loc.T("deal.nomoney");
                return;
            }

            if (!counter.TryAccept())
            {
                statusLabel.text = Loc.T("deal.failed");
                return;
            }

            inspecting = false;
            statusLabel.text = Loc.T("deal.done");
        }

        void ToggleInspect()
        {
            CustomerVisit visit = counter.Visit;
            if (visit == null || visit.fled || visit.intent != DealIntent.Sell)
            {
                inspecting = false;
                statusLabel.text = Loc.T("loupe.only");
                return;
            }

            inspecting = !inspecting;
            statusLabel.text = inspecting ? Loc.T("loupe.on") : Loc.T("loupe.off");
        }

        void BuildCanvas()
        {
            var canvasObject = new GameObject("CounterCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            bool hasForest = MakeBackground(canvasObject.transform, "Backgrounds/forest");
            var panel = CreateRect("Panel", canvasObject.transform);
            Stretch(panel);
            panel.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.1f, 0.08f, hasForest ? 0.6f : 0.94f);

            moneyLabel = CreateText("Гроші", panel, 36, TextAnchor.UpperLeft);
            Place(moneyLabel.rectTransform, 40f, -24f, 1600f, 48f);

            eventLabel = CreateText("", panel, 22, TextAnchor.UpperRight);
            Place(eventLabel.rectTransform, 1100f, -78f, 780f, 50f);

            statusLabel = CreateText("", panel, 24, TextAnchor.UpperLeft);
            Place(statusLabel.rectTransform, 40f, -78f, 1200f, 36f);

            CreateText(Loc.T("title.stock"), panel, 30, TextAnchor.UpperLeft);
            var stockTitle = panel.GetChild(panel.childCount - 1).GetComponent<TextMeshProUGUI>();
            Place(stockTitle.rectTransform, 40f, -130f, 800f, 40f);

            stockRoot = CreateRect("Stock", panel);
            stockRoot.anchorMin = new Vector2(0f, 0f);
            stockRoot.anchorMax = new Vector2(0f, 1f);
            stockRoot.pivot = new Vector2(0f, 1f);
            stockRoot.anchoredPosition = new Vector2(40f, -180f);
            stockRoot.sizeDelta = new Vector2(860f, -360f);
            var grid = stockRoot.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(280f, 84f);
            grid.spacing = new Vector2(8f, 8f);

            var visitTitle = CreateText(Loc.T("title.customer"), panel, 30, TextAnchor.UpperLeft);
            Place(visitTitle.rectTransform, 960f, -130f, 800f, 40f);

            visitRoot = CreateRect("Visit", panel);
            visitRoot.anchorMin = new Vector2(0f, 0f);
            visitRoot.anchorMax = new Vector2(0f, 1f);
            visitRoot.pivot = new Vector2(0f, 1f);
            visitRoot.anchoredPosition = new Vector2(960f, -180f);
            visitRoot.sizeDelta = new Vector2(900f, -360f);
            AddList(visitRoot);

            slot = CreateRect("SellSlot", panel);
            PlaceBottom(slot, 960f, 200f, 500f, 110f);
            slot.gameObject.AddComponent<Image>().color = new Color(0.25f, 0.3f, 0.2f, 1f);
            slotLabel = CreateText("", slot, 22, TextAnchor.MiddleCenter);
            Stretch(slotLabel.rectTransform);

            offerSlider = MakeSlider(panel, new Vector2(40f, 128f));
            offerLabel = CreateText("", panel, 28, TextAnchor.MiddleLeft);
            PlaceBottom(offerLabel.rectTransform, 780f, 116f, 360f, 64f);
            MakeButton(panel, Loc.T("btn.offer"), new Vector2(1180f, 116f), Offer);
            offerButtonLabel = panel.GetChild(panel.childCount - 1).GetComponentInChildren<TextMeshProUGUI>();

            MakeButton(panel, Loc.T("btn.next"), new Vector2(40f, 36f), NextCustomer);
            nextLabel = panel.GetChild(panel.childCount - 1).GetComponentInChildren<TextMeshProUGUI>();
            MakeButton(panel, Loc.T("btn.buy"), new Vector2(420f, 36f), Accept);
            MakeButton(panel, Loc.T("btn.loupe"), new Vector2(800f, 36f), ToggleInspect);
            MakeButton(panel, Loc.T("btn.expose"), new Vector2(1180f, 36f), Expose);
            BuildTavern(canvasObject.transform);
            if (debugTools)
                MakeButton(panel, Loc.T("btn.debug"), new Vector2(1540f, 36f), () => counter.AddRandomStock());
        }

        static bool MakeBackground(Transform parent, string path)
        {
            var texture = Resources.Load<Texture2D>(path);
            if (texture == null)
                return false;

            var rect = CreateRect("Background", parent);
            Stretch(rect);
            rect.gameObject.AddComponent<RawImage>().texture = texture;
            var fit = rect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)texture.width / texture.height;
            return true;
        }

        void BuildTavern(Transform canvas)
        {
            var root = CreateRect("Tavern", canvas);
            Stretch(root);
            root.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.09f, 0.05f, 1f);
            tavern = root.gameObject;
            MakeBackground(root, "Backgrounds/tavern");

            var box = CreateRect("Chat", root);
            PlaceBottom(box, 40f, 130f, 1000f, 900f);
            box.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
            box.gameObject.AddComponent<RectMask2D>();
            chatRoot = CreateRect("Lines", box);
            chatRoot.anchorMin = Vector2.zero;
            chatRoot.anchorMax = new Vector2(1f, 0f);
            chatRoot.pivot = new Vector2(0.5f, 0f);
            chatRoot.sizeDelta = Vector2.zero;
            AddList(chatRoot);
            var list = chatRoot.GetComponent<VerticalLayoutGroup>();
            list.padding = new RectOffset(20, 20, 16, 16);
            chatRoot.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            chatScroll = box.gameObject.AddComponent<ScrollRect>();
            chatScroll.viewport = box;
            chatScroll.content = chatRoot;
            chatScroll.horizontal = false;
            chatScroll.movementType = ScrollRect.MovementType.Clamped;
            chatScroll.scrollSensitivity = 30f;

            MakeButton(root, Loc.T("btn.newday"), new Vector2(40f, 40f), NextCustomer);
            tavernButtonLabel = root.GetChild(root.childCount - 1).GetComponentInChildren<TextMeshProUGUI>();
            tavern.SetActive(false);
        }

        void OpenTavern()
        {
            Clear(chatRoot);
            chatQueue.Clear();
            tavern.SetActive(true);
            tavernButtonLabel.text = day.GameOver ? Loc.T("btn.restart") : Loc.T("btn.newday");

            foreach (string line in day.News)
                chatQueue.Enqueue("<color=#ffd45a>" + Loc.T("chat.news") + " " + line + "</color>");

            var events = new List<ChatEvent>();
            foreach (JournalEntry entry in counter.Journal.Entries)
            {
                if (entry.day != day.Day)
                    continue;

                string kind = entry.kind == "sell" ? "sold" : entry.kind == "buy" ? "bought" : entry.kind;
                ItemDef def = catalog.Find(entry.itemDefId);
                events.Add(new ChatEvent { kind = kind, hero = entry.heroName, item = def != null ? Loc.Or("item." + def.id, def.displayName) : Loc.T("something") });
            }

            events.AddRange(day.Outcomes);

            var nicks = new List<string>();
            foreach (HeroTypeDef type in heroes.types)
            {
                if (type != null && type.namePool != null)
                    nicks.AddRange(type.namePool);
            }

            TextAsset source = Resources.Load<TextAsset>("Localization/chat_" + language);
            var phrases = TavernChat.Parse(source != null ? source.text : string.Empty);
            var rng = new SeededRng(seed + day.Day);
            foreach (ChatLine line in TavernChat.Build(phrases, events, nicks, rng, 16))
                chatQueue.Enqueue("<color=#7fd0ff>" + line.nick + ":</color> " + line.text);

            if (day.Upcoming != null)
                chatQueue.Enqueue("<color=#7fd0ff>" + nicks[rng.NextIndex(nicks.Count)] + ":</color> " + Loc.T("hint." + day.Upcoming.id));

            chatDelay = 0.3f;
        }

        void TickChat()
        {
            if (tavern == null || !tavern.activeSelf || chatQueue.Count == 0)
                return;

            chatDelay -= Time.deltaTime;
            if (chatDelay > 0f)
                return;

            // Якщо гравець гортає старе, чат його не смикає вниз.
            bool atBottom = chatRoot.rect.height <= ((RectTransform)chatScroll.transform).rect.height
                || chatScroll.verticalNormalizedPosition <= 0.02f;
            AddLine(chatRoot, chatQueue.Dequeue());
            if (atBottom)
            {
                Canvas.ForceUpdateCanvases();
                chatScroll.verticalNormalizedPosition = 0f;
            }
            chatDelay = UnityEngine.Random.Range(1f, 3f);
        }

        Slider MakeSlider(Transform parent, Vector2 position)
        {
            var root = CreateRect("OfferSlider", parent);
            PlaceBottom(root, position.x, position.y, 700f, 40f);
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

        void NextCustomer()
        {
            inspecting = false;
            statusLabel.text = "";
            if (tavern != null)
                tavern.SetActive(false);

            if (day.GameOver)
            {
                offeredTo = null;
                CreateGame();
                day.CallCustomer();
            }
            else if (day.IsEvening)
                day.StartNextDay();
            else if (day.CanCallCustomer)
                day.CallCustomer();
            else
            {
                day.EndDay();
                OpenTavern();
            }
        }

        void MakeButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var buttonObject = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(340f, 64f);
            buttonObject.GetComponent<Image>().color = new Color(0.45f, 0.32f, 0.16f, 1f);
            buttonObject.GetComponent<Button>().onClick.AddListener(action);
            var text = CreateText(label, buttonObject.transform, 24, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
        }

        string HeroTitle(string typeId)
        {
            HeroTypeDef type = heroes != null ? heroes.Find(typeId) : null;
            return type != null ? type.displayName : typeId;
        }

        void AddLine(Transform parent, string value)
        {
            var line = CreateText(value, parent, 26, TextAnchor.MiddleLeft);
            var layout = line.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 36f;
        }

        static void AddList(RectTransform root)
        {
            var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 4f;
        }

        static void Clear(RectTransform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
                Destroy(root.GetChild(i).gameObject);
        }

        TextMeshProUGUI CreateText(string value, Transform parent, int size, TextAnchor anchor)
        {
            var textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.alignment = anchor == TextAnchor.UpperLeft ? TextAlignmentOptions.TopLeft
                : anchor == TextAnchor.UpperRight ? TextAlignmentOptions.TopRight
                : anchor == TextAnchor.MiddleLeft ? TextAlignmentOptions.Left
                : TextAlignmentOptions.Center;
            text.color = new Color(0.95f, 0.9f, 0.8f, 1f);
            text.text = value;
            return text;
        }

        static RectTransform CreateRect(string name, Transform parent)
        {
            var rectObject = new GameObject(name, typeof(RectTransform));
            rectObject.transform.SetParent(parent, false);
            return rectObject.GetComponent<RectTransform>();
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
                return;

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
    }
}
