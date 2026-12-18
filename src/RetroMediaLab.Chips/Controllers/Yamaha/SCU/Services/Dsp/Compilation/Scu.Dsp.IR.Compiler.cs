using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private sealed partial class DspPortableEmitter
    {
        private J.Destination Destination()
            => new(Get(DspSlot.PC), _b.Constant(_key.Mode & ~DspPortableFetchedMode), _b.Constant(0UL));

        internal J.IrBlock Compile(ReadOnlySpan<uint> program)
        {
            int length = checked((int)(_key.Mode >> DspPortableLengthShift));
            if (program.Length != DspProgramWords || _key.Pc > DspProgramAddressMask ||
                length is not (1 or DspBudgetGroupInstructions or DspCompiledBlockLength))
                throw new InvalidOperationException(DspPortableStateError);
            bool supplied = (_key.Mode & DspPortableFetchedMode) != 0;
            if (supplied && length != 1) throw new InvalidOperationException(DspPortableStateError);
            byte start = (byte)_key.Pc;
            uint cycles = 0;
            var snapshot = new byte[length * sizeof(uint)];
            var dependencies = new List<J.Dependency>(length);
            bool stopped = false;
            int words = 0;
            for (int index = 0; index < length; index++)
            {
                byte pc = unchecked((byte)(start + index));
                uint word = index == 0 && supplied ? (uint)_key.Variant : program[pc];
                BinaryPrimitives.WriteUInt32LittleEndian(snapshot.AsSpan(index * sizeof(uint), sizeof(uint)), word);
                dependencies.Add(new(DspPortableProgramSpace, (ulong)pc * sizeof(uint), sizeof(uint)));
                words++;
                _b.Checkpoint(pc, cycles);
                J.Value wrongPc = _b.Binary(J.IrOp.Equal, Predicate(Equal(Get(DspSlot.PC), pc)),
                    _b.Constant(0u), J.IrType.I32);
                _b.Guard(wrongPc, Destination(), J.Exit.Stopped, cycles);
                _increments = 0;
                _setsJump = false;
                if (word >> DspInstructionClassShift == 12)
                {
                    _b.Call((int)DspPortableHelper.Dma, null,
                        [_b.Constant((uint)DmaKind(word)), _b.Constant(word)]);
                    _multiplyDirty = true;
                    _setsJump = true;
                    FinishInstruction();
                    cycles++;
                    stopped = true;
                    break;
                }
                Alu(word);
                if (word >> DspInstructionClassShift == 15)
                {
                    J.Value control = And(Get(DspSlot.Control), ~(long)DspExecuteMask);
                    bool interrupt = (word & DspPortableLoopTargetMask) != 0;
                    if (interrupt) control = Or(control, K(DspEndMask));
                    Set(DspSlot.Control, control);
                    if (interrupt) _b.Call((int)DspPortableHelper.EndInterrupt, null, []);
                    J.Value next = And(Add(Get(DspSlot.PC), K(1)), byte.MaxValue);
                    Set(DspSlot.Control, Or(And(Get(DspSlot.Control), ~((long)byte.MaxValue)), next));
                    _multiplyDirty = true;
                    _setsJump = true;
                    FinishInstruction();
                    cycles++;
                    stopped = true;
                    break;
                }
                Transfer(word);
                FinishInstruction();
                cycles++;
            }
            var terminal = new J.Terminal(_b.Constant(1u), Destination(), Destination(), cycles,
                stopped || length == 1 ? J.Exit.Stopped : J.Exit.Dispatch);
            return _b.Finish(terminal, snapshot.AsSpan(0, words * sizeof(uint)), dependencies.ToArray());
        }
    }
}
