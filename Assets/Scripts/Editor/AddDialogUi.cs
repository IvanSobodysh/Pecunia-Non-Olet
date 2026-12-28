using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Pecunia.EditorTools
{
    public static class AddDialogUi
    {
        [MenuItem("Pecunia/Add dialog UI")]
        static void Create()
        {
            GameObject ui = GameObject.Find("Canvas");
            Transform stage = ui != null ? ui.transform.Find("Stage") : null;
            Transform hero = stage != null ? stage.Find("HeroCard") : null;
            if (hero == null)
            {
                Debug.LogError("Не знайдено Canvas/Stage/HeroCard.");
                return;
            }

            if (stage.Find("SellerCard") == null)
            {
                // Копія твоєї хмаринки: картинку, хвостик і позицію міняй як хочеш.
                var card = Object.Instantiate(hero.gameObject, stage);
                card.name = "SellerCard";
                ((RectTransform)card.transform).anchoredPosition += new Vector2(-220f, -250f);
                Transform text = card.transform.Find("HeroWant");
                if (text != null)
                    text.name = "SellerText";
                Transform info = card.transform.Find("HeroInfo");
                if (info != null)
                    Object.DestroyImmediate(info.gameObject);
                Undo.RegisterCreatedObjectUndo(card, "Seller cloud");
            }

            if (stage.Find("RequestPanel") == null)
            {
                var panel = new GameObject("RequestPanel", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)panel.transform;
                rect.SetParent(stage, false);
                rect.anchoredPosition = new Vector2(0f, 285f);
                rect.sizeDelta = new Vector2(470f, 70f);
                var image = panel.GetComponent<Image>();
                image.color = new Color(0.08f, 0.05f, 0.03f, 0.85f);
                image.raycastTarget = false;
                var label = new GameObject("RequestText", typeof(RectTransform), typeof(TextMeshProUGUI));
                var labelRect = (RectTransform)label.transform;
                labelRect.SetParent(rect, false);
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(8f, 3f);
                labelRect.offsetMax = new Vector2(-8f, -3f);
                var tmp = label.GetComponent<TextMeshProUGUI>();
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 8f;
                tmp.fontSizeMax = 17f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.97f, 0.91f, 0.78f);
                tmp.raycastTarget = false;
                tmp.text = "RequestText";
                Undo.RegisterCreatedObjectUndo(panel, "Request panel");
            }

            EditorSceneManager.MarkSceneDirty(ui.scene);
        }
    }
}
