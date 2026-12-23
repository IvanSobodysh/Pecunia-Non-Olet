using System.Collections.Generic;
using Pecunia.Data;
using UnityEditor;
using UnityEngine;

namespace Pecunia.EditorTools
{
    public sealed class ItemCatalogSync : AssetPostprocessor
    {
        const string CatalogPath = "Assets/Content/Tables/ItemCatalog.asset";

        static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (!TouchesItems(importedAssets) && !TouchesItems(deletedAssets) && !TouchesItems(movedAssets))
                return;

            ItemCatalog catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);
            if (catalog == null)
                return;

            string[] guids = AssetDatabase.FindAssets("t:ItemDef");
            var found = new List<ItemDef>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                ItemDef def = AssetDatabase.LoadAssetAtPath<ItemDef>(path);
                if (def != null)
                    found.Add(def);
            }

            var merged = new List<ItemDef>();
            if (catalog.items != null)
            {
                for (int i = 0; i < catalog.items.Length; i++)
                {
                    ItemDef existing = catalog.items[i];
                    if (existing != null && found.Contains(existing) && !merged.Contains(existing))
                        merged.Add(existing);
                }
            }

            for (int i = 0; i < found.Count; i++)
            {
                if (!merged.Contains(found[i]))
                    merged.Add(found[i]);
            }

            if (Same(catalog.items, merged))
                return;

            catalog.items = merged.ToArray();
            EditorUtility.SetDirty(catalog);
        }

        static bool TouchesItems(string[] paths)
        {
            if (paths == null)
                return false;

            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i];
                if (string.IsNullOrEmpty(path))
                    continue;
                if (path.StartsWith("Assets/Content/Items"))
                    return true;
                if (path.EndsWith(".asset") && AssetDatabase.LoadAssetAtPath<ItemDef>(path) != null)
                    return true;
            }

            return false;
        }

        static bool Same(ItemDef[] current, List<ItemDef> next)
        {
            int count = current != null ? current.Length : 0;
            if (count != next.Count)
                return false;

            for (int i = 0; i < count; i++)
            {
                if (current[i] != next[i])
                    return false;
            }

            return true;
        }
    }
}
