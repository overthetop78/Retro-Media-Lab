using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private void CheckCapturedBlock(uint entryAddress)
        {
            StoreWord(CompilationConstants.FetchWord, U(entryAddress));
            StoreWord(CompilationConstants.PointWord,
                U((uint)PortablePoint.Execute));
            StoreState(CompilationConstants.ModeWord * sizeof(uint),
                Constant((ulong)PortablePoint.Execute));

            uint first = unchecked(entryAddress - (uint)_key.Pc) /
                CompilationConstants.InstructionBytes;
            if (first >= (uint)_opcodes.Length)
                throw new InvalidOperationException();

            for (int i = (int)first; i < _opcodes.Length;)
            {
                uint address = unchecked((uint)_key.Pc + (uint)(i * sizeof(uint))) & _ramMask;
                bool pair = i + 1 < _opcodes.Length &&
                    (ulong)address + sizeof(ulong) <= (ulong)_ramMask + 1;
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
                        CompilationConstants.DataReadSpace,
                        bytes, 1, false, false,
                        (int)(pair
                            ? PortableHelper.FetchOpcodePair
                            : PortableHelper.FetchOpcode))));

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
                    (uint)(index * CompilationConstants.InstructionBytes));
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
                    CompilationConstants.GuestMemorySpace,
                    address & _ramMask,
                    CompilationConstants.InstructionBytes,
                    _opcode));
                StoreWord(CompilationConstants.FetchWord, U(address));
                StoreWord(CompilationConstants.PointWord,
                    U((uint)PortablePoint.Execute));
                StoreState(CompilationConstants.ModeWord * sizeof(uint),
                    Constant((ulong)PortablePoint.Execute));
                Register(15, U(unchecked(address + CompilationConstants.PcOperandAdvance)));
                Register(Arm7Register.R15_ARM_NEXT,
                    U(unchecked(address + CompilationConstants.InstructionBytes)));
                StoreWord(CompilationConstants.OpcodeWord, U(_opcode));

                _instructionExit = _b.CreateBlock();
                Charge(CompilationConstants.BaseCycles);
                BeginIf(Condition());
                if (!(TryEmitStatus() || TryEmitSwap() || TryEmitMultiply() ||
                      TryEmitSignedTransfer() || TryEmitSingleTransfer() ||
                      TryEmitMultipleTransfer() || TryEmitControl() || TryEmitData()))
                {
                    Call(PortableHelper.Undefined);
                    Complete();
                }
                EndIf();
                Complete();
                _b.SelectBlock(_instructionExit);
                _ended = false;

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
                StoreWord(CompilationConstants.FetchWord, Register(Arm7Register.R15_ARM_NEXT));
                StoreWord(CompilationConstants.PointWord,
                    U((uint)PortablePoint.Execute));
                StoreState(CompilationConstants.ModeWord * sizeof(uint),
                    Constant((ulong)PortablePoint.Execute));
                Dynarec.Value nextSample = CallValue(
                    PortableHelper.AdvanceSample);
                int chain = _b.CreateBlock();
                _b.Branch(Binary(Dynarec.IrOp.And, nextSample,
                    Equal(Register(Arm7Register.INTR_PEND), 0)), chain, returnToOwner);
                _b.SelectBlock(chain);
                ChainNext();
                _b.SelectBlock(returnToOwner);
                StoreWord(CompilationConstants.PointWord,
                    U((uint)PortablePoint.Complete));
                StoreState(CompilationConstants.ModeWord * sizeof(uint),
                    Constant((ulong)PortablePoint.Complete |
                        ((ulong)_opcode << CompilationConstants.PointBits)));
                _b.Exit(Dynarec.ExitReason.Stop, Snapshot(true));
                _b.SelectBlock(continueBlock);
                if (index + 1 < _opcodes.Length)
                {
                    // Sequential arithmetic can omit the PC check, never the sample boundary.
                    if (IsStraightArithmetic(_opcode))
                        continue;
                    int sequential = _b.CreateBlock(), branch = _b.CreateBlock();
                    _b.Branch(Equal(Register(Arm7Register.R15_ARM_NEXT),
                        unchecked(address + CompilationConstants.InstructionBytes)),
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
            StoreWord(CompilationConstants.FetchWord, Register(Arm7Register.R15_ARM_NEXT));
            StoreWord(CompilationConstants.PointWord, U((uint)PortablePoint.Execute));
            StoreState(CompilationConstants.ModeWord * sizeof(uint),
                Constant((ulong)PortablePoint.Execute));
            _b.Exit(Dynarec.ExitReason.None, Snapshot(true));
            _ended = true;
        }
    }
}
