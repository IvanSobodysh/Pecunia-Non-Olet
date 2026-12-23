using System.Collections.Generic;
using Pecunia.Core;
using Pecunia.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Pecunia.UI
{
    public sealed class InventoryPrototype : MonoBehaviour
    {
        [SerializeField] ItemCatalog catalog;
        [SerializeField] RarityTable rarityTable;
        [SerializeField] int seed = 23012;

        Inventory inventory;
        SeededRng rng;
        RectTransform listRoot;
        Font font;

        void Awake()
        {
            inventory = new Inventory();
            rng = new SeededRng(seed);
            inventory.Changed += Rebuild;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildCanvas();
            Rebuild();
        }

        void OnDestroy()
        {
            if (inventory != null)
                inventory.Changed -= Rebuild;
        }

        public void AddRandomItem()
        {
            if (catalog == null || catalog.items == null || catalog.items.Length == 0)
            {
                Debug.LogError("ItemCatalog порожній.");
                return;
            }

            ItemDef def = catalog.items[rng.NextIndex(catalog.items.Length)];
            int condition = rng.NextInt(35, 101);
            inventory.Add(ItemFactory.Create(def, condition, 0));
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
                return;

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        void BuildCanvas()
        {
            var canvasObject = new GameObject("InventoryCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            var panel = CreateRect("Panel", canvasObject.transform);
            Stretch(panel);
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = new Color(0.12f, 0.1f, 0.08f, 0.92f);

            var title = CreateText("Інвентар", panel, 42, TextAnchor.UpperLeft);
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -24f);
            titleRect.sizeDelta = new Vector2(-80f, 64f);

            var buttonObject = new GameObject("AddRandom", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(panel, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0f, 1f);
            buttonRect.anchorMax = new Vector2(0f, 1f);
            buttonRect.pivot = new Vector2(0f, 1f);
            buttonRect.anchoredPosition = new Vector2(40f, -110f);
            buttonRect.sizeDelta = new Vector2(520f, 64f);
            buttonObject.GetComponent<Image>().color = new Color(0.45f, 0.32f, 0.16f, 1f);
            buttonObject.GetComponent<Button>().onClick.AddListener(AddRandomItem);

            var buttonLabel = CreateText("Додати випадковий предмет", buttonObject.transform, 28, TextAnchor.MiddleCenter);
            Stretch(buttonLabel.rectTransform);

            var list = CreateRect("List", panel);
            listRoot = list;
            list.anchorMin = new Vector2(0f, 0f);
            list.anchorMax = new Vector2(1f, 1f);
            list.offsetMin = new Vector2(40f, 40f);
            list.offsetMax = new Vector2(-40f, -200f);
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 8f;
        }

        void Rebuild()
        {
            if (listRoot == null)
                return;

            for (int i = listRoot.childCount - 1; i >= 0; i--)
                Destroy(listRoot.GetChild(i).gameObject);

            IReadOnlyList<ItemInstance> items = inventory.Items;
            for (int i = 0; i < items.Count; i++)
            {
                ItemInstance instance = items[i];
                ItemDef def = catalog != null ? catalog.Find(instance.defId) : null;
                float rarityMultiplier = def != null && rarityTable != null
                    ? rarityTable.Multiplier(def.rarity)
                    : 1f;
                int price = PriceCalculator.Calculate(def, instance.condition, rarityMultiplier, null);
                string name = def != null ? def.displayName : instance.defId;
                string rarity = def != null ? RarityName(def.rarity) : "невідома";
                CreateRow($"{name}   ·   {rarity}   ·   стан {instance.condition}   ·   {price}");
            }
        }

        void CreateRow(string value)
        {
            var row = CreateText(value, listRoot, 30, TextAnchor.MiddleLeft);
            var layout = row.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 42f;
            layout.preferredHeight = 42f;
        }

        Text CreateText(string value, Transform parent, int size, TextAnchor anchor)
        {
            var textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            var text = textObject.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = new Color(0.95f, 0.9f, 0.8f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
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

        static string RarityName(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.White: return "біла";
                case ItemRarity.Green: return "зелена";
                case ItemRarity.Blue: return "синя";
                case ItemRarity.Purple: return "фіолетова";
                case ItemRarity.Gold: return "золота";
                case ItemRarity.Orange: return "помаранчева";
                default: return rarity.ToString();
            }
        }
    }
}
