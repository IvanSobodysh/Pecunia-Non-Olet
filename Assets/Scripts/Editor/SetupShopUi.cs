using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Pecunia.EditorTools
{
    // Один клік: масштабування під будь-який екран і всі службові об'єкти в сцені.
    public static class SetupShopUi
    {
        static float k = 1f;
        static readonly Color Ink = new Color(0.22f, 0.13f, 0.07f);
        static readonly Color Light = new Color(0.97f, 0.91f, 0.78f);

        [MenuItem("Pecunia/Setup shop UI")]
        static void Run()
        {
            GameObject ui = GameObject.Find("Canvas");
            GameObject world = GameObject.Find("Scene");
            if (ui == null || world == null)
            {
                Debug.LogError("Не знайдено об'єкти Canvas та Scene.");
                return;
            }

            if (ui.transform.Find("Stage") != null)
            {
                Debug.Log("Інтерфейс уже налаштований.");
                return;
            }

            // Поточний розмір вікна Game, при якому все стоїть на місцях, стає еталоном.
            Canvas.ForceUpdateCanvases();
            Vector2 size = ((RectTransform)ui.transform).rect.size;
            k = size.y / 895f;
            RectTransform stage = Prepare(ui, size, 1);
            RectTransform backdrop = Prepare(world, size, 0);

            Cells("PlayerCells", Find(stage, "Inventory_Player"), 1.5f, -18f, 5, 8, 54f, 54f, 12f, 12f);
            Cells("HeroCells", Find(stage, "Inventory_Hero"), 1.5f, -18f, 5, 8, 54f, 54f, 12f, 12f);
            Cells("DealCells", Find(stage, "Table"), 0f, 1.5f, 6, 3, 54f, 31f, 12f, 5f);
            Text("PlayerTitle", Find(stage, "Inventory_Player"), 0f, 290f, 250f, 34f, 22, Ink);
            Text("HeroTitle", Find(stage, "Inventory_Hero"), 0f, 290f, 250f, 34f, 22, Ink);

            RectTransform top = Find(stage, "Status_Bar_Top");
            Text("HeroName", top, 0f, 194f, 400f, 30f, 24, Ink);
            Text("HeroClass", top, 0f, 172f, 400f, 20f, 15, new Color(0.55f, 0.27f, 0.05f));
            RectTransform bar = Box("PatienceBar", top, 0f, 136f, 390f, 12f);
            bar.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);
            RectTransform fill = Box("Fill", bar, 0f, 0f, 0f, 0f);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.gameObject.AddComponent<Image>().color = new Color(0.3f, 0.75f, 0.3f);

            RectTransform bottom = Find(stage, "Status_Bar_Bottom");
            Text("TimeText", bottom, -237f, -323f, 90f, 34f, 17, Ink);
            Text("MoneyText", bottom, -42f, -323f, 150f, 34f, 24, Ink);
            Text("QueueText", bottom, 139f, -323f, 62f, 34f, 20, Ink);
            Text("RentText", bottom, 280f, -323f, 82f, 34f, 22, Ink);

            RectTransform card = Panel("HeroCard", stage, 0f, 262f, 440f, 78f);
            Text("HeroWant", card, 0f, 14f, 420f, 44f, 18, Light);
            Text("HeroInfo", card, 0f, -23f, 420f, 30f, 14, new Color(1f, 0.8f, 0.35f));
            Text("EventText", stage, 0f, 430f, 600f, 20f, 14, Light);
            Text("Message", stage, 0f, -55f, 600f, 28f, 20, Light);
            RectTransform offer = Panel("OfferPanel", stage, 10f, -95f, 390f, 62f);
            Text("OfferLabel", offer, 0f, 12f, 370f, 26f, 19, Light);
            Text("Summary", stage, 10f, -137f, 640f, 26f, 16, Light);
            RectTransform history = Panel("HistoryPanel", stage, 0f, 20f, 560f, 480f);
            Text("HistoryText", history, 0f, 0f, 530f, 450f, 17, Light);

            // Герой стоїть за прилавком: між задником і лавкою.
            RectTransform hero = Box("HeroSpot", backdrop, 0f, 10f, 420f, 420f);
            hero.SetSiblingIndex(Mathf.Max(0, Find(backdrop, "Lavka").GetSiblingIndex()));
            Marker(hero);
            float[,] path = { { 320f, -65f, 150f }, { 255f, -25f, 115f }, { 218f, 10f, 92f }, { 255f, 45f, 74f }, { 292f, 74f, 60f } };
            for (int i = 0; i < 5; i++)
            {
                RectTransform point = Box("Point" + (i + 1), backdrop, path[i, 0], path[i, 1], path[i, 2], path[i, 2]);
                point.SetAsFirstSibling();
                Marker(point);
            }

            // Великі картинки з прозорими полями не повинні перехоплювати кліки.
            foreach (string name in new[] { "Status_Bar_Top", "Status_Bar_Bottom", "Table", "Inventory_Player", "Inventory_Hero" })
                Find(stage, name).GetComponent<Image>().raycastTarget = false;
            Find(backdrop, "Lavka").GetComponent<Image>().raycastTarget = false;
            foreach (string name in new[] { "Next", "Loopa", "DealDone", "NoItems", "Inventory", "Torg", "Ukazka", "Book" })
            {
                RectTransform button = Find(stage, name);
                float pad = button.rect.width * 0.15f;
                button.GetComponent<Image>().raycastPadding = new Vector4(pad, pad, pad, pad);
            }

            EditorSceneManager.MarkSceneDirty(ui.scene);
            Debug.Log("Готово. Еталонний розмір " + size + ". Збережи сцену (Ctrl+S).");
        }

        static RectTransform Prepare(GameObject canvasObject, Vector2 size, int order)
        {
            Undo.RegisterFullObjectHierarchyUndo(canvasObject, "Shop UI");
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.sortingOrder = order;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = size;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (canvasObject.GetComponent<GraphicRaycaster>() == null)
                canvasObject.AddComponent<GraphicRaycaster>();

            RectTransform stage = Box("Stage", canvasObject.transform, 0f, 0f, 0f, 0f);
            stage.sizeDelta = size;
            for (int i = canvasObject.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = canvasObject.transform.GetChild(i);
                if (child != stage && child.name != "Background")
                {
                    child.SetParent(stage, false);
                    child.SetAsFirstSibling();
                }
            }

            // Задник заповнює весь екран будь-яких пропорцій.
            Transform background = canvasObject.transform.Find("Background");
            if (background != null)
            {
                background.SetAsFirstSibling();
                var image = background.GetComponent<Image>();
                image.raycastTarget = false;
                var fit = background.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectRatio = size.x / size.y;
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            }

            return stage;
        }

        static RectTransform Find(Transform parent, string name)
        {
            return (RectTransform)parent.Find(name);
        }

        // Координати задані для висоти 895 і масштабуються під твою.
        static RectTransform Box(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y) * k;
            rect.sizeDelta = new Vector2(width, height) * k;
            return rect;
        }

        static RectTransform Panel(string name, Transform parent, float x, float y, float width, float height)
        {
            RectTransform rect = Box(name, parent, x, y, width, height);
            rect.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.05f, 0.03f, 0.85f);
            return rect;
        }

        static void Text(string name, Transform parent, float x, float y, float width, float height, int size, Color color)
        {
            var text = Box(name, parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size * k;
            text.enableAutoSizing = true;
            text.fontSizeMin = 8f;
            text.fontSizeMax = size * k;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.text = name;
        }

        static void Cells(string name, Transform parent, float x, float y, int columns, int rows,
            float width, float height, float gapX, float gapY)
        {
            RectTransform root = Box(name, parent, x, y, columns * (width + gapX) - gapX, rows * (height + gapY) - gapY);
            var grid = root.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(width, height) * k;
            grid.spacing = new Vector2(gapX, gapY) * k;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
        }

        // Напівпрозорий прямокутник видно лише в редакторі, у грі його замінює фігура.
        static void Marker(RectTransform rect)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(1f, 0.3f, 0.9f, 0.35f);
            image.raycastTarget = false;
        }
    }
}
