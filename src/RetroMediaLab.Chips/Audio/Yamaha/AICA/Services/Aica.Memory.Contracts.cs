using System.Numerics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class AicaMemory
{
    internal const int RegisterSize = 0x8000;

    internal partial T ReadRegisterInternal<T>(uint address) where T : unmanaged, IBinaryInteger<T>;
    internal partial void WriteRegisterInternal<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>;
    internal partial void InitMem();
    internal partial void TermMem();
}
