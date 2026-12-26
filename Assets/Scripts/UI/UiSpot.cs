using UnityEngine;

namespace Pecunia.UI
{
    // Мітка в сцені: гра бере звідси позицію, розмір і масштаб елемента.
    public sealed class UiSpot : MonoBehaviour
    {
        public string id;

        public static RectTransform Find(string id)
        {
            foreach (UiSpot spot in FindObjectsByType<UiSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (spot.id == id)
                    return (RectTransform)spot.transform;
            }

            return null;
        }

        public static void Copy(Transform from, RectTransform to)
        {
            var source = from as RectTransform;
            if (source == null || to == null)
                return;

            to.anchorMin = source.anchorMin;
            to.anchorMax = source.anchorMax;
            to.pivot = source.pivot;
            to.anchoredPosition = source.anchoredPosition;
            to.sizeDelta = source.sizeDelta;
            to.localScale = source.localScale;
        }
    }
}
