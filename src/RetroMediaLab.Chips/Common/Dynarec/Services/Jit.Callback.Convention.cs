namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static bool SaveAcrossCallback(Native.Abi abi, Location location)
    {
        if (location.Kind != LocationKind.Register)
            return false;
        if (location.IsVector)
        {
            bool preserved = ((abi.PreservedVectors >> location.Register) & 1UL) != 0;
            return !preserved || abi.PreservedVectorBits < Bytes(location.Type) * 8;
        }
        if (((abi.PreservedRegisters >> location.Register) & 1UL) == 0)
            return true;
        return location.HighRegister != AllocationConstants.NoRegister &&
            ((abi.PreservedRegisters >> location.HighRegister) & 1UL) == 0;
    }
}
