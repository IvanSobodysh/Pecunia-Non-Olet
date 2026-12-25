using System.IO;
using Pecunia.UI;
using UnityEditor;
using UnityEngine;

namespace Pecunia.EditorTools
{
    public static class BuildUiPrefabs
    {
        [MenuItem("Pecunia/Create UI prefabs")]
        static void Create()
        {
            Directory.CreateDirectory("Assets/Content/Resources/UI");
            Save(UiParts.CreateSlot());
            Save(UiParts.CreateTooltip());
            Save(UiParts.CreateBust());
            AssetDatabase.Refresh();
        }

        static void Save(GameObject part)
        {
            string path = "Assets/Content/Resources/UI/" + part.name + ".prefab";
            // Наявний префаб не чіпаємо, щоб не стерти твої правки.
            if (!File.Exists(path))
                PrefabUtility.SaveAsPrefabAsset(part, path);
            Object.DestroyImmediate(part);
        }
    }
}
