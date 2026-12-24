using System.Diagnostics;
using System.Numerics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaInterface
{
    public T ReadAicaRegister<T>(uint address) where T : unmanaged, IBinaryInteger<T>
    {
        address &= RegisterAddressMask;
        if (sizeof(T) == sizeof(byte))
        {
            switch (address)
            {
                case ArmResetRegisterAddress:
                    return T.CreateTruncating(_armReset);
                case VregRegisterAddress:
                    return T.CreateTruncating(_vreg);
                default:
                    break;
            }
        }
        else if (address == ArmResetRegisterAddress)
        {
            return T.CreateTruncating((_vreg << VregByteShift) | _armReset);
        }

        if (sizeof(T) == sizeof(uint))
            return T.CreateTruncating(_aica.Memory.ReadRegisterInternal<ushort>(address));
        else
            return _aica.Memory.ReadRegisterInternal<T>(address);
    }

    public void WriteAicaRegister<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>
    {
        address &= RegisterAddressMask;
        uint bits = uint.CreateTruncating(data);
        if (sizeof(T) == sizeof(byte))
        {
            switch (address)
            {
                case ArmResetRegisterAddress:
                    _armReset = bits & byte.MaxValue;
                    Trace.TraceInformation($"{ArmResetRegisterLabel} = {_armReset:X2}");
                    ApplyArmReset();
                    return;
                case VregRegisterAddress:
                    _vreg = bits & byte.MaxValue;
                    Trace.TraceInformation($"{VregRegisterLabel} = {_vreg:X2}");
                    return;
                default:
                    break;
            }
        }
        else if (address == ArmResetRegisterAddress)
        {
            _vreg = (bits >> VregByteShift) & byte.MaxValue;
            _armReset = bits & byte.MaxValue;
            Trace.TraceInformation($"{VregRegisterLabel} = {_vreg:X2} {ArmResetRegisterLabel} {_armReset:X2}");
            ApplyArmReset();
            return;
        }

        if (sizeof(T) == sizeof(uint))
            _aica.Memory.WriteRegisterInternal(address, (ushort)bits);
        else
            _aica.Memory.WriteRegisterInternal(address, data);
    }

    private void ApplyArmReset()
    {
        _armReset &= ArmResetMask;
        _aica.Arm.Enable(_armReset == 0);
    }

    internal void ResetControlRegisters()
    {
        _vreg = 0;
        _armReset = 0;
    }

    internal uint GetRtcNow() => _aica.Rtc.GetRtcNow();
    public T ReadRtcRegister<T>(uint address) where T : unmanaged, IBinaryInteger<T> => _aica.Rtc.ReadRegister<T>(address);
    public void WriteRtcRegister<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T> => _aica.Rtc.WriteRegister(address, data);
}
