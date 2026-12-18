namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal readonly record struct CallbackEffect(
        CallbackResult Result,
        uint ExtraCycles = 0,
        uint AdvancedBaseCycles = 0,
        bool ExtraCyclesCommitted = false)
    {
        internal void Validate(uint position, uint limit)
        {
            if (!Enum.IsDefined(Result) || position > limit || AdvancedBaseCycles > limit - position)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
        }
    }
}
