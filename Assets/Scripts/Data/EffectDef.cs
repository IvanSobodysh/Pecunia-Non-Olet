using UnityEngine;

namespace Pecunia.Data
{
    public enum EffectTarget
    {
        Expedition = 0
    }

    [CreateAssetMenu(fileName = "Effect", menuName = "Pecunia/Effect")]
    public sealed class EffectDef : ScriptableObject
    {
        public string id;
        public EffectTarget target;
        [Tooltip("Наприклад hp або mana. Торгівля це поле не читає.")]
        public string stat;
        public float magnitude;
        public bool consumedOnUse;
    }
}
