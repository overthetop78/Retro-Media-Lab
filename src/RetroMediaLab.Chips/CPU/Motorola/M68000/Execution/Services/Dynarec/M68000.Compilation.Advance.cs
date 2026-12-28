using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;
using Temporary = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants.Temporary;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private void AdvanceMappedInstruction()
        {
            if (_cpu._bus is not ICpu68000VersionedCodeBus) return;
            uint clocks = Cpu68000<ICpu68000Bus>.InstructionDispatch.Clocks[_group];
            if (clocks == 0) return;

            // Fall back before committing anything. The owner charges the last
            // instruction when the slice ends, including the delayed IRQ case.
            int ordinary = _b.CreateBlock();
            void Require(Dynarec.Value condition)
            {
                int next = _b.CreateBlock();
                _b.Branch(condition, next, ordinary);
                _b.SelectBlock(next);
            }

            var cycles = Add(Load(M68000NativeConstants.Cycles), Const(checked(clocks * (uint)_cpu.MUL)));
            Require(Binary(Dynarec.IrOp.LessUnsigned, cycles, Scratch(Temporary.Deadline)));
            var entries = Unary(Dynarec.IrOp.Truncate, LoadWide(M68000NativeConstants.NativeEntriesOffset), Dynarec.DataType.I32);
            var last = Binary(Dynarec.IrOp.Equal, entries, Scratch(Temporary.FinalEntry));
            var request = Or(Scratch(Temporary.ExitRequested), Scratch(Temporary.ScaledClock));
            var pc = Pc;
            Require(Equal(Or(Or(last, request), Or(And(pc, 1), Equal(Scratch(Temporary.WindowReady), 0))), 0));

            Store(M68000NativeConstants.Cycles, cycles);
            if (_cpu.Configuration.TrackInstructionAddress) Store(M68000NativeConstants.PreviousPc, pc);
            Dynarec.Value word;
            if (_cpu._prefetch)
            {
                // A taken branch refills the queue. Its first read can switch banks
                // before the second read, so only the first has a known live mapping.
                BeginIf(NonZero(Xor(pc, Load(M68000NativeConstants.PrefetchAddress))));
                Store(M68000NativeConstants.PrefetchAddress, pc);
                Store(M68000NativeConstants.PrefetchData, ReadMappedWord(pc));
                EndIf();
                word = Load(M68000NativeConstants.PrefetchData);
                var nextPc = Add(Pc, Const(sizeof(ushort)));
                SetPc(nextPc);
                Store(M68000NativeConstants.PrefetchAddress, nextPc);
                Store(M68000NativeConstants.PrefetchData, ReadEvenWord(nextPc, mapped: true));
            }
            else
            {
                SetPc(Add(pc, Const(sizeof(ushort))));
                word = ReadMappedWord(pc);
            }
            Store(M68000NativeConstants.Ir, word);

            if (_cpu.Configuration.RefreshPeriod > 0)
            {
                // A device fetch can have charged additional cycles.
                var now = Load(M68000NativeConstants.Cycles);
                var refresh = Load(M68000NativeConstants.Refresh);
                BeginIf(Equal(Binary(Dynarec.IrOp.LessSigned, now, refresh), 0));
                Store(M68000NativeConstants.Refresh, Add(now, Const((uint)_cpu.Configuration.RefreshPeriod)));
                Store(M68000NativeConstants.Cycles, Add(now, Const((uint)_cpu.Configuration.RefreshStall)));
                EndIf();
            }

            var index = Unary(Dynarec.IrOp.ZeroExtend, ShiftLeft(word, M68000NativeConstants.InstructionAlignmentShift),
                Dynarec.DataType.I64);
            var group = ReadNativeMemoryRaw(index, Dynarec.DataType.I32,
                new(M68000NativeConstants.DecodeSpace, sizeof(ushort), sizeof(ushort), false, false,
                    (int)M68000NativeConstants.Helper.DecodeInstruction));
            Scratch(Temporary.InstructionGroup, group);
            _b.Exit(Dynarec.ExitReason.None, ChargeAndDispatch(group));
            _b.SelectBlock(ordinary);
        }

        private Dynarec.Value ReadMappedWord(Dynarec.Value address)
            => ReadNativeMemoryRaw(GuestPointer(address, octet: false), Dynarec.DataType.I32,
                GuestAccess(M68000NativeConstants.MappedReadSpace, sizeof(ushort)));

        private int ChargeAndDispatch(Dynarec.Value group)
        {
            _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: M68000NativeConstants.BodyBudget);
            var next = Unary(Dynarec.IrOp.ZeroExtend,
                ShiftLeft(group, M68000NativeConstants.InstructionAlignmentShift), Dynarec.DataType.I64);
            return _b.AddExit(_key, [], true, [new(Dynarec.LocationField.Pc, next)]);
        }
    }
}
