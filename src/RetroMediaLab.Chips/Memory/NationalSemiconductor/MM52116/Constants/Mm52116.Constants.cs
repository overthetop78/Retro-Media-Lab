namespace RetroMediaLab.Chips.Memory.NationalSemiconductor.MM52116.Constants;

internal static class Mm52116Constants
{
    internal const int StateVersion = 1;
    internal const int Words = 2048;
    internal const int AddressMask = Words - 1;
    internal const byte SelectMask = 7;
    internal const long MaximumAddressAccessNanoseconds = 450;
    internal const long MaximumSelectAccessNanoseconds = 120;
    internal const long MaximumOutputDisableNanoseconds = 100;
}
