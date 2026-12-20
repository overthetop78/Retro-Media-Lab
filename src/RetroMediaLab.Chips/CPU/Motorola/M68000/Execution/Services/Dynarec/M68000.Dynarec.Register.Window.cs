using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;
namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private WindowMemory? _registerView;
        private void MapRegisterWindow(Dynarec.GuestMemory context)
        {
            _registerView = new(_stateHandle!.DangerousGetHandle(), M68000NativeConstants.RegisterBytes);
            context.MapRam(M68000NativeConstants.RegisterSpace, 0, _registerView.Memory);
        }
        private static int RegisterIndex(ulong address)
        {
            if (address >= M68000NativeConstants.RegisterBytes || (address & (sizeof(uint) - 1)) != 0)
                throw new IndexOutOfRangeException();
            return checked((int)(address / sizeof(uint)));
        }
        private uint ReadRegisterMemory(ulong address) => _cpu._registers[RegisterIndex(address)];
        private void WriteRegisterMemory(ulong address, uint value) => _cpu._registers[RegisterIndex(address)] = value;

        private static void CheckGuestAccess(ulong space, ulong address, int bytes, bool write)
        {
            bool validSpace = write ? space == M68000NativeConstants.DataWriteSpace
                : space is M68000NativeConstants.DataReadSpace or M68000NativeConstants.MappedReadSpace;
            if (!validSpace || bytes is not (sizeof(byte) or sizeof(ushort)) ||
                address > M68000NativeConstants.GuestAddressMask ||
                (bytes == sizeof(ushort) && (address & 1) != 0) ||
                (space == M68000NativeConstants.MappedReadSpace && bytes != sizeof(ushort)))
                throw new InvalidOperationException(M68000NativeConstants.MemoryError);
        }
        private uint ReadGuestMemory(ulong space, ulong address, int bytes)
        {
            CheckGuestAccess(space, address, bytes, false);
            uint logical = checked((uint)address);
            uint value = space == M68000NativeConstants.MappedReadSpace
                ? _cpu.m68ki_read_pcrel_16(logical)
                : bytes == sizeof(byte) ? _cpu.m68ki_read_8(logical ^ 1)
                : _cpu.m68ki_read_16(logical);
            return bytes == sizeof(byte) ? unchecked((byte)value) : unchecked((ushort)value);
        }
        private void WriteGuestMemory(ulong address, uint value, int bytes)
        {
            CheckGuestAccess(M68000NativeConstants.DataWriteSpace, address, bytes, true);
            uint logical = checked((uint)address);
            if (bytes == sizeof(byte)) _cpu.m68ki_write_8(logical ^ 1, unchecked((byte)value));
            else _cpu.m68ki_write_16(logical, unchecked((ushort)value));
        }
    }
}
