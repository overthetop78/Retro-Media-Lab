using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private ulong PortableSwapBus(uint address, uint source, bool user, bool octet)
    {
        _nextFetchSequential = false;
        CompleteCacheFill();
        uint value;
        bool success;
        _busLocked = true;
        try
        {
            bus.SetBusLock(true);
            if (octet)
            {
                bool read = ReadByte(address, user, out byte data);
                value = data;
                success = read && WriteByte(address, (byte)source, user);
            }
            else
            {
                bool read = ReadWord(address, false, user, false, out value);
                success = read && WriteWord(address, source, false, user);
            }
        }
        finally
        {
            _busLocked = false;
            bus.SetBusLock(false);
        }
        return value | ((success ? 1UL : 0UL) << Arm26Constants.WordBits);
    }

    private sealed unsafe partial class PortableFrontend
    {
        private ulong ReadBus(uint address, uint sequential, uint user, uint octet)
        {
            _cpu._nextFetchSequential = false;
            uint value;
            bool success;
            if (octet != 0)
            {
                success = _cpu.ReadByte(address, user != 0, out byte data);
                value = data;
            }
            else
            {
                success = _cpu.ReadWord(address, sequential != 0, user != 0, false, out value);
            }
            _cpu.ExportPortableControl();
            return value | ((success ? 1UL : 0UL) << Arm26Constants.WordBits);
        }

        private uint WriteBus(uint address, uint value, uint sequential, uint user, uint octet)
        {
            _cpu._nextFetchSequential = false;
            bool success = octet != 0
                ? _cpu.WriteByte(address, (byte)value, user != 0)
                : _cpu.WriteWord(address, value, sequential != 0, user != 0);
            _cpu.ExportPortableControl();
            return success ? 1u : 0u;
        }

        private ulong SwapBus(uint address, uint source, uint user, uint octet)
        {
            ulong result = _cpu.PortableSwapBus(address, source, user != 0, octet != 0);
            _cpu.ExportPortableControl();
            return result;
        }
    }
}