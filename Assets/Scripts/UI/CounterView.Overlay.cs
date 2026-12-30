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
    public sealed partial class CounterView
    {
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
            Sound(key == "banner.done" ? Sfx.DealDone : key == "banner.cancel" ? Sfx.DealCancel : Sfx.DealFail);
            bannerTimer = resultSeconds;
            banner.SetActive(true);
            banner.transform.SetAsLastSibling();
        }

        void TickCustomer()
        {
            // Поки крамар у майстрів, клієнт чекає.
            if (day.IsEvening || openShop != null)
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
                // Спершу репліки прощання, потім напис.
                if (visit == talkVisit && SayGoodbye(visit))
                    ShowBanner(visit.served ? "banner.done" : cancelled ? "banner.cancel" : "banner.fail");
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
            {
                day.CallCustomer();
                Sound(Sfx.Customer);
            }
            else
            {
                day.EndDay();
                OpenTavern();
            }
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
            {
                cancelled = true;
                counter.Cancel();
            }
            else
                Advance();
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
            Sound(Sfx.Chat);
            if (atBottom)
            {
                Canvas.ForceUpdateCanvases();
                chatScroll.verticalNormalizedPosition = 0f;
            }
            chatDelay = UnityEngine.Random.Range(1f, 3f);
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

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
                return;

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

    }
}
