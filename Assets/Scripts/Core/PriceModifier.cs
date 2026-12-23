namespace Pecunia.Core
{
    public enum ModifierOp
    {
        Add = 0,
        Mul = 1
    }

    public readonly struct PriceModifier
    {
        public readonly string SourceId;
        public readonly ModifierOp Op;
        public readonly float Value;

        public PriceModifier(string sourceId, ModifierOp op, float value)
        {
            SourceId = sourceId;
            Op = op;
            Value = value;
        }
    }
}
