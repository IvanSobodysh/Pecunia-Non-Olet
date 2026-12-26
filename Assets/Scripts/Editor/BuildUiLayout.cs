using Pecunia.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Pecunia.EditorTools
{
    public static class BuildUiLayout
    {
        [MenuItem("Pecunia/Add layout to scene")]
        static void Create()
        {
            GameObject existing = GameObject.Find("PecuniaLayout");
            if (existing != null)
            {
                Selection.activeGameObject = existing;
                return;
            }

            var canvas = new GameObject("PecuniaLayout", typeof(Canvas), typeof(CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var half = new Vector2(0.5f, 0.5f);
            RectTransform stage = Box("Stage", canvas.transform, half, Vector2.zero, new Vector2(1920f, 1080f));

            RectTransform avatar = Box("Avatar", stage, new Vector2(0f, 1f), new Vector2(1350f, -680f), new Vector2(320f, 320f));
            avatar.gameObject.AddComponent<UiSpot>().id = "avatar";
            Preview(Fill("Body", avatar), "Avatars/Bodies");
            Preview(Fill("Head", avatar), "Avatars/Heads");

            RectTransform bust = Box("Bust", stage, Vector2.one, new Vector2(-24f, -14f), new Vector2(130f, 130f));
            bust.gameObject.AddComponent<UiSpot>().id = "bust";
            var circle = bust.gameObject.AddComponent<Image>();
            circle.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            circle.color = new Color(0.85f, 0.66f, 0.2f, 1f);
            bust.gameObject.AddComponent<Mask>();
            Preview(Fill("Head", bust), "Avatars/Heads");

            Undo.RegisterCreatedObjectUndo(canvas, "Pecunia layout");
            EditorSceneManager.MarkSceneDirty(canvas.scene);
            Selection.activeGameObject = avatar.gameObject;
        }

        static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static RectTransform Fill(string name, RectTransform parent)
        {
            RectTransform rect = Box(name, parent, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            return rect;
        }

        static void Preview(RectTransform rect, string folder)
        {
            Sprite[] sprites = Resources.LoadAll<Sprite>(folder);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprites.Length > 0 ? sprites[0] : null;
            image.preserveAspect = true;
        }
    }
}
