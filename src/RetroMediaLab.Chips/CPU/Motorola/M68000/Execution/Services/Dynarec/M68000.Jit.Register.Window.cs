using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private J.MemoryContext? _registerMemory;

        private void MapRegisterWindow(J.MemoryContext context)
        {
            context.Map(N.RegisterSpace, 0, new J.FastPage
            {
                Host = _cpu.JitStatePointer,
                Flags = J.PageFlags.Read | J.PageFlags.Write,
                ValidBytes = N.RegisterBytes,
                PhysicalSpace = N.RegisterSpace,
                PhysicalAddress = 0
            });
        }
        public void DetachMemory(J.MemoryContext context)
        {
            if (ReferenceEquals(_registerMemory, context)) _registerMemory = null;
        }

        private static int RegisterIndex(J.Access access, ulong address, int bytes)
        {
            if (access.Space != N.RegisterSpace || access.Bytes != sizeof(uint)
                || bytes != sizeof(uint) || address >= N.RegisterBytes
                || (address & (sizeof(uint) - 1)) != 0)
                throw new IndexOutOfRangeException();
            return checked((int)(address / sizeof(uint)));
        }
        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
        {
            if (access.Space != N.RegisterSpace) return ReadGuestMemory(access, address, bytes);
            int index = RegisterIndex(access, address, bytes.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, _cpu._registers[index]);
            return new(J.CallbackResult.Completed, 0, 0, true);
        }
        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
        {
            if (access.Space != N.RegisterSpace) return WriteGuestMemory(access, address, bytes);
            int index = RegisterIndex(access, address, bytes.Length);
            _cpu._registers[index] = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
            return new(J.CallbackResult.Completed, 0, 0, true);
        }
    }
}
