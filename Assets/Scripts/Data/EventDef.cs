using UnityEngine;

namespace Pecunia.Data
{
    [CreateAssetMenu(fileName = "Event", menuName = "Pecunia/Event")]
    public sealed class EventDef : ScriptableObject
    {
        public string id;
        public int duration = 1;
        public float customers = 1f;
        [Tooltip("Множник ціни, яку просять продавці.")]
        public float sellerPrice = 1f;
        [Tooltip("Множник ціни, яку готові платити покупці.")]
        public float buyerPrice = 1f;
        public float vigilance = 1f;
        public int conditionShift;
        public int threat;
        [Tooltip("Якщо увімкнено, цінові множники діють лише на цю категорію.")]
        public bool onlyCategory;
        public ItemCategory category;

        public float PriceFor(float multiplier, ItemCategory item)
        {
            return onlyCategory && item != category ? 1f : multiplier;
        }
    }
}
