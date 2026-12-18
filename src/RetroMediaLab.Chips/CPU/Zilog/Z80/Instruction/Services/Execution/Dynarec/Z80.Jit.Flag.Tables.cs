using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private static class PortableFlags
    {
        internal static ulong Space(N.FlagsTable table) => N.FirstFlagsSpace + (uint)table;
        internal static int AddressBits(N.FlagsTable table)
            => table is N.FlagsTable.Add or N.FlagsTable.Subtract ? N.LargeFlagsBits : N.SmallFlagsBits;
        internal static byte[] Data(N.FlagsTable table) => table switch
        {
            N.FlagsTable.Sz => FlagTables.SZ,
            N.FlagsTable.Bit => FlagTables.SZ_BIT,
            N.FlagsTable.Parity => FlagTables.SZP,
            N.FlagsTable.Increment => FlagTables.SZHV_inc,
            N.FlagsTable.Decrement => FlagTables.SZHV_dec,
            N.FlagsTable.Add => FlagTables.SZHVC_add,
            N.FlagsTable.Subtract => FlagTables.SZHVC_sub,
            _ => throw new ArgumentOutOfRangeException(nameof(table))
        };

        internal static J.MemoryLayout[] CreateLayouts()
        {
            var layouts = new J.MemoryLayout[N.FlagsTableCount + 3];
            for (int i = 0; i < N.FlagsTableCount; i++)
            {
                N.FlagsTable table = (N.FlagsTable)i;
                int bits = AddressBits(table);
                layouts[i] = new(Space(table), bits, bits, Flat: true);
            }
            layouts[N.FlagsTableCount] = new(N.DataReadSpace, N.StateBits, N.WindowPageShift, Flat: false);
            layouts[N.FlagsTableCount + 1] = new(N.DataWriteSpace, N.StateBits, N.WindowPageShift, Flat: false);
            layouts[N.FlagsTableCount + 2] = new(N.CodeReadSpace, N.StateBits, N.WindowPageShift, Flat: false);
            return layouts;
        }

        internal static J.Value Read(J.Builder builder, N.FlagsTable table, J.Value index)
            => builder.Read(builder.Unary(J.IrOp.ZeroExtend, index, J.IrType.I64), J.IrType.I32,
                new J.Access(Space(table), sizeof(byte), sizeof(byte), J.ByteOrder.Little, false));
    }

    private sealed unsafe partial class PortableFrontend
    {
        private static readonly J.MemoryLayout[] Layouts = PortableFlags.CreateLayouts();

        public void AttachMemory(J.MemoryContext context)
        {
            if (_memory is not null) throw new InvalidOperationException(N.StateError);
            for (int i = 0; i < N.FlagsTableCount; i++)
            {
                N.FlagsTable table = (N.FlagsTable)i;
                byte[] data = PortableFlags.Data(table);
                context.Map(PortableFlags.Space(table), 0, new J.FastPage
                {
                    Host = (nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(data)),
                    Flags = J.PageFlags.Read,
                    ValidBytes = checked((uint)data.Length),
                    PhysicalSpace = PortableFlags.Space(table),
                    PhysicalAddress = 0
                });
            }
            _memory = context;
            RefreshWindows();
        }

        public void DetachMemory(J.MemoryContext context)
        {
            if (ReferenceEquals(_memory, context)) _memory = null;
        }

        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
        {
            if (access.Bytes != sizeof(byte) || bytes.Length != sizeof(byte))
                throw new InvalidOperationException(N.FlagsError);
            uint before = _cpu.Cycles;
            bool refresh = false;
            bool guestBus = access.Space == N.DataReadSpace || access.Space == N.CodeReadSpace;
            long timingStart = guestBus ? _cpu.BeginPortableBus() : 0;
            try
            {
                if (access.Space == N.DataReadSpace)
                {
                    bytes[0] = unchecked((byte)_cpu.RM(unchecked((int)address)));
                    refresh = true;
                }
                else if (access.Space == N.CodeReadSpace)
                    bytes[0] = unchecked((byte)_cpu.ReadOpcode(unchecked((int)address)));
                else
                {
                    if (access.Space < N.FirstFlagsSpace || access.Space - N.FirstFlagsSpace >= N.FlagsTableCount)
                        throw new InvalidOperationException(N.FlagsError);
                    byte[] data = PortableFlags.Data((N.FlagsTable)(access.Space - N.FirstFlagsSpace));
                    if (address >= (ulong)data.Length) throw new InvalidOperationException(N.FlagsError);
                    bytes[0] = data[checked((int)address)];
                }
                return new(J.CallbackResult.Completed, unchecked(_cpu.Cycles - before), 0, true);
            }
            finally
            {
                try
                {
                    _cpu.ExportPortable();
                    if (refresh) RefreshWindows();
                }
                finally
                {
                    if (guestBus) _cpu.EndPortableBus(timingStart);
                }
            }
        }

        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
        {
            if (access.Space != N.DataWriteSpace || access.Bytes != sizeof(byte) || bytes.Length != sizeof(byte))
                throw new InvalidOperationException(N.FlagsError);
            uint before = _cpu.Cycles;
            bool refresh = false;
            long timingStart = _cpu.BeginPortableBus();
            try
            {
                _cpu.WM(unchecked((int)address), bytes[0]);
                refresh = true;
                return new(J.CallbackResult.Completed, unchecked(_cpu.Cycles - before), 0, true);
            }
            finally
            {
                try
                {
                    _cpu.ExportPortable();
                    if (refresh) RefreshWindows();
                }
                finally { _cpu.EndPortableBus(timingStart); }
            }
        }
    }
}
