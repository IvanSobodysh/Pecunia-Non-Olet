using UnityEngine;

namespace Pecunia.Data
{
    [CreateAssetMenu(fileName = "HeroType", menuName = "Pecunia/Hero Type")]
    public sealed class HeroTypeDef : ScriptableObject
    {
        public string id;
        public string displayName;
        public int budgetMin;
        public int budgetMax;
        [Range(0f, 1f)] public float priceKnowledge = 0.5f;
        public float patience = 1f;
        [Range(0f, 1f)] public float vigilance;
        public float spawnWeight = 1f;
        public float sellPriceMultiplier = 1f;
        public float buyPriceMultiplier = 1f;
        [Tooltip("0 означає, що стелі немає. Сільський герой не бере дорожче за це.")]
        public int maxBuyPrice;
        public ItemRarity minRarityWanted;
        public bool prefersJunk;
        public bool plantsFakes;
        [Tooltip("Скільки нервів додається за кожну секунду огляду. У пройдохи найбільше.")]
        public float inspectionNervePerSecond = 10f;
        public int deathThreat;
        [Tooltip("Власна сила героя в поході, без урахування речей.")]
        public float basePower = 10f;
        [Tooltip("Скільки секунд герой чекає, поки ти думаєш.")]
        public float waitSeconds = 30f;
        [Tooltip("Рівень речей, які цей герой купує.")]
        public int levelMin = 1;
        public int levelMax = 10;
        public int minCondition;
        [Tooltip("Шанс попросити щось інше, якщо першого товару немає.")]
        [Range(0f, 1f)] public float secondWishChance = 0.5f;
        public string[] namePool = System.Array.Empty<string>();
    }
}
