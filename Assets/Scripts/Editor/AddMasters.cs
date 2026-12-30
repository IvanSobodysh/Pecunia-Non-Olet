using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Pecunia.EditorTools
{
    // Заготовки екранів майстрів: звичайні об'єкти сцени, перемальовуй як хочеш.
    public static class AddMasters
    {
        [MenuItem("Pecunia/Add masters")]
        static void Create()
        {
            GameObject ui = GameObject.Find("Canvas");
            Transform stage = ui != null ? ui.transform.Find("Stage") : null;
            if (stage == null || GameObject.Find("Masters") != null)
            {
                Debug.LogWarning("Немає Canvas/Stage або майстри вже додані.");
                return;
            }

            var root = new GameObject("Masters", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            string[] shops = { "Smith", "Armorer", "Jeweler", "Apothecary" };
            for (int i = 0; i < shops.Length; i++)
            {
                RectTransform go = Box("Go_" + shops[i], stage, 330f, 210f - i * 52f, 170f, 46f);
                Paint(go, new Color(0.45f, 0.3f, 0.15f));
                Text("Go_" + shops[i] + "_Text", go, 0f, 0f, 160f, 40f, 20);

                // Фон розтягується на весь екран і закриває крамницю.
                RectTransform screen = Box("Master_" + shops[i], root.transform, 0f, 0f, 0f, 0f);
                screen.anchorMin = Vector2.zero;
                screen.anchorMax = Vector2.one;
                Paint(screen, new Color(0.16f, 0.11f, 0.08f));
                Text("Title", screen, 0f, 480f, 700f, 70f, 48);
                RectTransform bar = Box("RatingBar", screen, 0f, 420f, 600f, 22f);
                Paint(bar, new Color(0f, 0f, 0f, 0.6f));
                RectTransform fill = Box("Fill", bar, 0f, 0f, 0f, 0f);
                fill.anchorMin = Vector2.zero;
                fill.anchorMax = new Vector2(0f, 1f);
                Paint(fill, new Color(0.9f, 0.7f, 0.2f));
                Text("RatingText", screen, 0f, 385f, 600f, 34f, 22);
                Text("Money", screen, 700f, 480f, 400f, 50f, 34);
                RectTransform goods = Box("Goods", screen, 80f, -50f, 1500f, 760f);
                var grid = goods.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(140f, 140f);
                grid.spacing = new Vector2(12f, 12f);
                Text("Info", screen, 0f, -470f, 1100f, 50f, 24);
                RectTransform back = Box("Back", screen, -780f, -480f, 280f, 70f);
                Paint(back, new Color(0.45f, 0.3f, 0.15f));
                Text("BackText", back, 0f, 0f, 260f, 60f, 26).text = "← До прилавка";

                for (int tab = 1; i < 2 && tab <= 3; tab++)
                {
                    RectTransform flag = Box("Tab" + tab, screen, -800f, 300f - tab * 90f, 220f, 74f);
                    Paint(flag, new Color(0.35f, 0.1f, 0.08f));
                    Text("TabText", flag, 0f, 0f, 200f, 60f, 22);
                }

                screen.gameObject.SetActive(false);
            }

            Undo.RegisterCreatedObjectUndo(root, "Masters");
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        static RectTransform Box(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        static void Paint(RectTransform rect, Color color)
        {
            rect.gameObject.AddComponent<Image>().color = color;
        }

        static TextMeshProUGUI Text(string name, Transform parent, float x, float y, float width, float height, int size)
        {
            var text = Box(name, parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.97f, 0.91f, 0.78f);
            text.raycastTarget = false;
            text.text = name;
            return text;
        }
    }
}
