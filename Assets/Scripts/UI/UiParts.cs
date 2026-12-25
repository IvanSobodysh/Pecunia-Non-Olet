using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pecunia.UI
{
    // Комірка та підказка. Якщо є префаби в Resources/UI, беруться вони.
    public static class UiParts
    {
        public static GameObject CreateSlot()
        {
            var slot = new GameObject("Slot", typeof(RectTransform), typeof(Image));
            ((RectTransform)slot.transform).sizeDelta = new Vector2(90f, 90f);
            var icon = Child(slot.transform, "Icon", typeof(Image));
            icon.GetComponent<Image>().preserveAspect = true;
            icon.GetComponent<Image>().raycastTarget = false;
            var label = Child(slot.transform, "Label", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.fontSize = 13;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return slot;
        }

        public static GameObject CreateTooltip()
        {
            var box = new GameObject("Tooltip", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var rect = (RectTransform)box.transform;
            rect.sizeDelta = new Vector2(340f, 100f);
            rect.pivot = new Vector2(0f, 1f);
            var image = box.GetComponent<Image>();
            image.color = new Color(0.05f, 0.04f, 0.03f, 0.96f);
            image.raycastTarget = false;
            var layout = box.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            box.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            text.transform.SetParent(box.transform, false);
            var label = text.GetComponent<TextMeshProUGUI>();
            label.fontSize = 20;
            label.raycastTarget = false;
            return box;
        }

        public static GameObject CreateBust()
        {
            var bust = new GameObject("Bust", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)bust.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-24f, -14f);
            rect.sizeDelta = new Vector2(130f, 130f);
            bust.GetComponent<Image>().color = new Color(0.85f, 0.66f, 0.2f, 1f);
            var mask = Child(bust.transform, "Mask", typeof(Image));
            mask.GetComponent<Image>().color = new Color(0.2f, 0.16f, 0.12f, 1f);
            mask.AddComponent<Mask>();
            Child(mask.transform, "Head", typeof(RectTransform));
            var letter = Child(mask.transform, "Letter", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            letter.fontSize = 56;
            letter.alignment = TextAlignmentOptions.Center;
            return bust;
        }

        static Sprite circle;

        // Кружок малюється кодом, доки немає власної рамки.
        public static Sprite Circle()
        {
            if (circle != null)
                return circle;

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float radius = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - distance)));
                }
            }

            texture.Apply();
            circle = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            return circle;
        }

        static GameObject Child(Transform parent, string name, Type component)
        {
            var child = component == typeof(RectTransform)
                ? new GameObject(name, typeof(RectTransform))
                : new GameObject(name, typeof(RectTransform), component);
            child.transform.SetParent(parent, false);
            var rect = (RectTransform)child.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(5f, 5f);
            rect.offsetMax = new Vector2(-5f, -5f);
            return child;
        }
    }

    public sealed class SlotHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<Vector2> enter;
        public Action exit;

        public void OnPointerEnter(PointerEventData data) => enter?.Invoke(data.position);
        public void OnPointerExit(PointerEventData data) => exit?.Invoke();
    }
}
