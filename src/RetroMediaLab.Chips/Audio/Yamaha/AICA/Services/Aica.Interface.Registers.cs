using System.Diagnostics;
using System.Numerics;
using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaInterface
{
    public partial T ReadAicaRegister<T>(uint address) where T : unmanaged, IBinaryInteger<T>
    {
        address &= 0x7FFF;
        if (sizeof(T) == 1)
        {
            switch (address)
            {
                case 0x2C00:
                    return T.CreateTruncating(_armReset);
                case 0x2C01:
                    return T.CreateTruncating(_vreg);
                default:
                    break;
            }
        }
        else if (address == 0x2C00)
        {
            return T.CreateTruncating((_vreg << 8) | _armReset);
        }

        if (sizeof(T) == 4)
            return T.CreateTruncating(_aica.Memory.ReadRegisterInternal<ushort>(address));
        else
            return _aica.Memory.ReadRegisterInternal<T>(address);
    }

    public partial void WriteAicaRegister<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>
    {
        address &= 0x7FFF;
        uint bits = uint.CreateTruncating(data);
        if (sizeof(T) == 1)
        {
            switch (address)
            {
                case 0x2C00:
                    _armReset = bits;
                    Trace.TraceInformation($"ARMRST = {_armReset:X2}");
                    ArmSetReset();
                    return;
                case 0x2C01:
                    _vreg = bits;
                    Trace.TraceInformation($"VREG = {_vreg:X2}");
                    return;
                default:
                    break;
            }
        }
        else if (address == 0x2C00)
        {
            _vreg = (bits >> 8) & 0xFF;
            _armReset = bits & 0xFF;
            Trace.TraceInformation($"VREG = {_vreg:X2} ARMRST {_armReset:X2}");
            ArmSetReset();
            return;
        }

        if (sizeof(T) == 4)
            _aica.Memory.WriteRegisterInternal(address, (ushort)bits);
        else
            _aica.Memory.WriteRegisterInternal(address, data);
    }

    private void ArmSetReset()
    {
        _armReset &= 1;
        _aica.Arm.Enable(_armReset == 0);
    }
    internal void ResetControlRegisters()
    {
        _vreg = 0;
        _armReset = 0;
    }
}
