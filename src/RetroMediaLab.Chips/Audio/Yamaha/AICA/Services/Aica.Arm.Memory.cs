using System.Numerics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class AicaArmMemory
{
    private readonly Aica _aica;

    internal AicaArmMemory(Aica aica) => _aica = aica;

    private const uint RegisterL = 0x2D00;
    private const uint RegisterM = 0x2D04;

    internal bool AicaInterrupt;
    internal uint AicaRegisterL;
    internal bool E68kOutput;
    internal uint E68kRegisterL;
    internal uint E68kRegisterM;

    internal T ReadRegister<T>(uint address) where T : unmanaged, IBinaryInteger<T>
    {
        address &= 0x7FFF;
        if (address == RegisterL)
            return T.CreateTruncating(E68kRegisterL);
        else if (address == RegisterM)
            return T.CreateTruncating(E68kRegisterM);
        else if (System.Runtime.CompilerServices.Unsafe.SizeOf<T>() == sizeof(uint))
            return T.CreateTruncating(_aica.Memory.ReadRegisterInternal<ushort>(address));
        else
            return _aica.Memory.ReadRegisterInternal<T>(address);
    }

    internal void WriteRegister<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>
    {
        address &= 0x7FFF;
        if (address == RegisterL)
        {
            return;
        }
        else if (address == RegisterM)
        {
            if ((data & T.One) != T.Zero)
                AcceptE68kInterrupt();
        }
        else
        {
            if (System.Runtime.CompilerServices.Unsafe.SizeOf<T>() == sizeof(uint))
                _aica.Memory.WriteRegisterInternal(address, ushort.CreateTruncating(data));
            else
                _aica.Memory.WriteRegisterInternal(address, data);
        }
    }
}
