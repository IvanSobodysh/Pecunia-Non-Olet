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
    public sealed partial class CounterView : MonoBehaviour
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
        readonly HashSet<string> usedPhrases = new HashSet<string>();

        Counter counter;
        ScrollRect chatScroll;
        TextMeshProUGUI moneyLabel;
        TextMeshProUGUI eventLabel;
        TextMeshProUGUI statusLabel;
        bool inspecting;
        Slider offerSlider;
        TextMeshProUGUI offerLabel;

        Sprite[] bodies = new Sprite[0];
        Sprite[] heads = new Sprite[0];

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
            TickCustomer();
        }

        void Rebuild()
        {
            if (moneyLabel != null)
            {
                moneyLabel.text = Loc.T("header", day.Day, PhaseName(day.Phase), counter.Money, day.Served, day.CustomersToday, day.Rent);
                eventLabel.text = day.Current != null ? Loc.T("news.event", Loc.T("event." + day.Current.id)) : "";
            }

            CustomerVisit visit = counter.Visit;
            if (visit == null || visit.fled)
                inspecting = false;

            if (stockRoot == null)
                return;

            RebuildTrade();
            RefreshOffer();
        }

        static string PhaseName(DayPhase phase)
        {
            return Loc.T("phase." + phase.ToString().ToLowerInvariant());
        }

        void ShowOffer(float value)
        {
            if (offerLabel != null)
                offerLabel.text = Loc.T("offer.label", Mathf.RoundToInt(value));
            if (totalLabel != null)
                totalLabel.text = basket.Count > 0 ? Summary(Mathf.RoundToInt(value)) : Loc.T("total.empty");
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
            int index = (int)visit.wantRarity - (int)ItemRarity.White;
            return index > 0 ? want + " " + Loc.T("rarity." + index) : want;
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
            // На широкому чи вузькому екрані нічого не наїжджає: всі 1920×1080 завжди видно.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            bool hasForest = MakeBackground(canvasObject.transform, "Backgrounds/forest");
            var panel = CreateRect("Panel", canvasObject.transform);
            Stretch(panel);
            panel.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.1f, 0.08f, hasForest ? 0.6f : 0.94f);

            var stage = CreateRect("Stage", panel);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(1920f, 1080f);
            panel = stage;

            moneyLabel = CreateText("Гроші", panel, 36, TextAnchor.UpperLeft);
            Place(moneyLabel.rectTransform, 40f, -24f, 1600f, 48f);

            eventLabel = CreateText("", panel, 22, TextAnchor.UpperRight);
            Place(eventLabel.rectTransform, 1000f, -78f, 740f, 50f);

            statusLabel = CreateText("", panel, 24, TextAnchor.UpperLeft);
            Place(statusLabel.rectTransform, 40f, -78f, 1200f, 36f);

            BuildTrade(panel);

            MakeButton(panel, Loc.T("btn.next"), new Vector2(40f, 36f), NextCustomer);
            MakeButton(panel, Loc.T("btn.loupe"), new Vector2(800f, 36f), ToggleInspect);
            MakeButton(panel, Loc.T("btn.expose"), new Vector2(1180f, 36f), Expose);
            MakeButton(panel, Loc.T("btn.nostock"), new Vector2(420f, 36f), NoStock);
            BuildTavern(canvasObject.transform);
            if (debugTools)
                MakeButton(panel, Loc.T("btn.debug"), new Vector2(1540f, 36f), () => counter.AddRandomStock());
            BuildBanner(canvasObject.transform);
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
            var rng = new SeededRng(System.Environment.TickCount);
            foreach (ChatLine line in TavernChat.Build(phrases, events, nicks, rng, 24, usedPhrases))
                chatQueue.Enqueue(line.nick.Length == 0
                    ? "<color=#c58bff>★ " + line.text + "</color>"
                    : "<color=#7fd0ff>" + line.nick + ":</color> " + line.text);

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
            PlaceBottom(root, position.x, position.y, 570f, 40f);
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
            if (banner.activeSelf)
                return;

            if (day.IsEvening)
            {
                tavern.SetActive(false);
                statusLabel.text = "";
                if (day.GameOver)
                {
                    priceKey = null;
                    CreateGame();
                    day.CallCustomer();
                }
                else
                    day.StartNextDay();
            }
            else if (counter.Visit != null && !counter.Visit.fled && !counter.Visit.served)
                ShowBanner("banner.cancel");
            else
                Advance();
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
