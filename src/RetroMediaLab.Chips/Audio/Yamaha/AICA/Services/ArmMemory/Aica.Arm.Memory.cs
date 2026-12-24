using System.Numerics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class AicaArmMemory
{
    internal AicaArmMemory(Aica aica) => _aica = aica;

    internal T ReadRegister<T>(uint address) where T : unmanaged, IBinaryInteger<T>
    {
        address &= RegisterAddressMask;
        if (address == RegisterL)
            return T.CreateTruncating(ArmInterruptLevel);
        else if (address == RegisterM)
            return T.CreateTruncating(ArmAcknowledgeRegister);
        else if (System.Runtime.CompilerServices.Unsafe.SizeOf<T>() == sizeof(uint))
            return T.CreateTruncating(_aica.Memory.ReadRegisterInternal<ushort>(address));
        else
            return _aica.Memory.ReadRegisterInternal<T>(address);
    }

    internal void WriteRegister<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>
    {
        address &= RegisterAddressMask;
        if (address == RegisterL)
        {
            return;
        }
        else if (address == RegisterM)
        {
            if ((data & T.One) != T.Zero)
                AcknowledgeInterrupt();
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
