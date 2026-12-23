using UnityEngine;

namespace Pecunia.Data
{
    [CreateAssetMenu(fileName = "HeroCatalog", menuName = "Pecunia/Hero Catalog")]
    public sealed class HeroCatalog : ScriptableObject
    {
        public HeroTypeDef[] types = System.Array.Empty<HeroTypeDef>();

        public HeroTypeDef Find(string id)
        {
            if (types == null || string.IsNullOrEmpty(id))
                return null;

            for (int i = 0; i < types.Length; i++)
            {
                HeroTypeDef type = types[i];
                if (type != null && type.id == id)
                    return type;
            }

            return null;
        }
    }
}
