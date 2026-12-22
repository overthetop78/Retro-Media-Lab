using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7DiCompilationConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiCompilationConstants;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private void CheckCapturedBlock(uint entryAddress)
        {
            StoreWord(Arm7DiCompilationConstants.FetchWord, U(entryAddress));
            StoreWord(Arm7DiCompilationConstants.PointWord,
                U((uint)Arm7DiCompilationConstants.Point.Execute));
            StoreState(Arm7DiCompilationConstants.ModeWord * sizeof(uint),
                Constant((ulong)Arm7DiCompilationConstants.Point.Execute));

            uint first = unchecked(entryAddress - (uint)_key.Pc) /
                Arm7DiCompilationConstants.InstructionBytes;
            if (first >= (uint)_opcodes.Length)
                throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);

            for (int i = (int)first; i < _opcodes.Length;)
            {
                uint address = unchecked((uint)_key.Pc + (uint)(i * sizeof(uint))) & _ramMask;
                bool pair = i + 1 < _opcodes.Length && address <= _ramMask - 7u;
                int bytes = pair ? sizeof(ulong) : sizeof(uint);
                Dynarec.Value expected = pair
                    ? Constant(_opcodes[i] | ((ulong)_opcodes[i + 1] << 32))
                    : U(_opcodes[i]);
                Dynarec.Value actual = _b.Emit(
                    Dynarec.IrOp.LoadMemory,
                    pair ? Dynarec.DataType.I64 : Dynarec.DataType.I32,
                    Constant((ulong)address),
                    immediate: (ulong)Snapshot(false),
                    high: (ulong)Snapshot(true),
                    auxiliary: _b.AddMemoryAccess(new(
                        Arm7DiCompilationConstants.DataReadSpace,
                        bytes, 1, false, false,
                        (int)(pair
                            ? Arm7DiCompilationConstants.Helper.FetchOpcodePair
                            : Arm7DiCompilationConstants.Helper.FetchOpcode))));

                int valid = _b.CreateBlock();
                int changed = _b.CreateBlock();
                _b.Branch(Binary(Dynarec.IrOp.Equal, actual, expected), valid, changed);
                _b.SelectBlock(changed);
                _b.Exit(Dynarec.ExitReason.Invalidated, Snapshot(false));
                _b.SelectBlock(valid);
                i += pair ? 2 : 1;
            }
        }

        internal Dynarec.IrRegion Compile()
        {
            CheckCapturedBlock(checked((uint)_key.Pc));
            for (int index = 0; index < _opcodes.Length; index++)
            {
                uint address = unchecked((uint)_key.Pc +
                    (uint)(index * Arm7DiCompilationConstants.InstructionBytes));
                if (index != 0)
                {
                    int body = _b.CreateBlock();
                    _b.Jump(body);
                    int entry = _b.CreateBlock();
                    _b.AddEntry(new(address, _key.Mode, _key.Variant, 0), entry);
                    _b.SelectBlock(entry);
                    CheckCapturedBlock(address);
                    _b.Jump(body);
                    _b.SelectBlock(body);
                }

                _opcode = _opcodes[index];
                _b.AddDependency(new(
                    Arm7DiCompilationConstants.GuestMemorySpace,
                    address & _ramMask,
                    Arm7DiCompilationConstants.InstructionBytes,
                    _opcode));
                StoreWord(Arm7DiCompilationConstants.FetchWord, U(address));
                StoreWord(Arm7DiCompilationConstants.PointWord,
                    U((uint)Arm7DiCompilationConstants.Point.Execute));
                StoreState(Arm7DiCompilationConstants.ModeWord * sizeof(uint),
                    Constant((ulong)Arm7DiCompilationConstants.Point.Execute));
                Register(15, U(unchecked(address + Arm7DiCompilationConstants.PcOperandAdvance)));
                Register(Arm7Register.R15_ARM_NEXT,
                    U(unchecked(address + Arm7DiCompilationConstants.InstructionBytes)));
                StoreWord(Arm7DiCompilationConstants.OpcodeWord, U(_opcode));

                _instructionExit = _b.CreateBlock();
                Charge(Arm7DiCompilationConstants.BaseCycles);
                BeginIf(Condition());
                if (!(TryEmitStatus() || TryEmitSwap() || TryEmitMultiply() ||
                      TryEmitSignedTransfer() || TryEmitSingleTransfer() ||
                      TryEmitMultipleTransfer() || TryEmitControl() || TryEmitData()))
                {
                    Call(Arm7DiCompilationConstants.Helper.Undefined, U(_opcode));
                    Complete();
                }
                EndIf();
                Complete();
                _b.SelectBlock(_instructionExit);
                _ended = false;

                if (index + 1 < _opcodes.Length && IsStraightArithmetic(_opcode))
                    continue;

                Dynarec.Value running = Binary(Dynarec.IrOp.And,
                    Binary(Dynarec.IrOp.LessSigned,
                        U(0), Register(Arm7Register.CYCL_CNT)),
                    Equal(Register(Arm7Register.INTR_PEND), 0));
                int continueBlock = _b.CreateBlock(), stop = _b.CreateBlock();
                _b.Branch(running, continueBlock, stop);
                _b.SelectBlock(stop);
                int audioBoundary = _b.CreateBlock(), returnToOwner = _b.CreateBlock();
                _b.Branch(Binary(Dynarec.IrOp.LessSigned,
                    U(0), Register(Arm7Register.CYCL_CNT)),
                    returnToOwner, audioBoundary);
                _b.SelectBlock(audioBoundary);
                StoreWord(Arm7DiCompilationConstants.FetchWord, Register(Arm7Register.R15_ARM_NEXT));
                StoreWord(Arm7DiCompilationConstants.PointWord,
                    U((uint)Arm7DiCompilationConstants.Point.Execute));
                StoreState(Arm7DiCompilationConstants.ModeWord * sizeof(uint),
                    Constant((ulong)Arm7DiCompilationConstants.Point.Execute));
                Dynarec.Value nextSample = CallValue(
                    Arm7DiCompilationConstants.Helper.AdvanceSample);
                int chain = _b.CreateBlock();
                _b.Branch(Binary(Dynarec.IrOp.And, nextSample,
                    Equal(Register(Arm7Register.INTR_PEND), 0)), chain, returnToOwner);
                _b.SelectBlock(chain);
                ChainNext();
                _b.SelectBlock(returnToOwner);
                StoreWord(Arm7DiCompilationConstants.PointWord,
                    U((uint)Arm7DiCompilationConstants.Point.Complete));
                StoreState(Arm7DiCompilationConstants.ModeWord * sizeof(uint),
                    Constant((ulong)Arm7DiCompilationConstants.Point.Complete |
                        ((ulong)_opcode << Arm7DiCompilationConstants.PointBits)));
                _b.Exit(Dynarec.ExitReason.Stop, Snapshot(true));
                _b.SelectBlock(continueBlock);
                if (index + 1 < _opcodes.Length)
                {
                    int sequential = _b.CreateBlock(), branch = _b.CreateBlock();
                    _b.Branch(Equal(Register(Arm7Register.R15_ARM_NEXT),
                        unchecked(address + Arm7DiCompilationConstants.InstructionBytes)),
                        sequential, branch);
                    _b.SelectBlock(branch);
                    ChainNext();
                    _b.SelectBlock(sequential);
                }
                else ChainNext();
            }
            return _b.Finish(_entry);
        }

        private static bool IsStraightArithmetic(uint opcode)
        {
            if ((opcode >> 28) == 15 || (opcode & 0x0C000000u) != 0 ||
                (opcode & 0x0F900000u) == 0x01000000u)
                return false;

            bool immediate = (opcode & (1u << 25)) != 0;
            if (!immediate && (opcode & 0x90u) == 0x90u)
            {
                uint form = opcode & 0x0F8000F0u;
                bool extended = form == 0x00800090u;
                if (!extended && form != 0x00000090u)
                    return false;
                if (((opcode >> 16) & 15u) == 15u)
                    return false;
                return !extended || ((opcode >> 12) & 15u) != 15u;
            }

            uint operation = (opcode >> 21) & 15u;
            bool test = operation is >= 8 and <= 11;
            if (test && (opcode & (1u << 20)) == 0)
                return false;
            return ((opcode >> 12) & 15u) != 15u;
        }

        private void ChainNext()
        {
            StoreWord(Arm7DiCompilationConstants.FetchWord, Register(Arm7Register.R15_ARM_NEXT));
            StoreWord(Arm7DiCompilationConstants.PointWord, U((uint)Arm7DiCompilationConstants.Point.Execute));
            StoreState(Arm7DiCompilationConstants.ModeWord * sizeof(uint),
                Constant((ulong)Arm7DiCompilationConstants.Point.Execute));
            _b.Exit(Dynarec.ExitReason.None, Snapshot(true));
            _ended = true;
        }
    }
}
