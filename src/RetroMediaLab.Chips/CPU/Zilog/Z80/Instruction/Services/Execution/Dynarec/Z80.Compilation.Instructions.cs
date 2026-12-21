using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private readonly CpuZ80<TBus> _translationCpu;
            private bool _instructionBlock, _captureAvailable, _captureIndexedBits;
            private uint _captureAddress;
            private Dynarec.TranslationLocation _effectLocation;

            private int EffectExit(bool committed)
                => _b.AddExit(_effectLocation, [], committed);
            private byte _capturedOpcode;
            private Z80InstructionCompilationConstants.Page _capturedPage;
            private static readonly bool[] BlockEndOpcodes = CreateBlockEndOpcodes();

            private static bool[] CreateBlockEndOpcodes()
            {
                var table = new bool[byte.MaxValue + 1];
                for (int opcode = 0; opcode < table.Length; opcode++)
                {
                    // Same control-flow boundaries as the original Z80NativeInstruction.EndsBlock.
                    table[opcode] = opcode == 0x76 || (opcode & 0xE7) == 0x20 ||
                        opcode is 0x10 or 0x18 ||
                        opcode >= 0xC0 && ((opcode & 7) is 0 or 2 or 4 or 7 ||
                            opcode is 0xC3 or 0xC9 or 0xCD or 0xE9);
                }
                return table;
            }

            private bool EndsInstructionBlock
                => _capturedPage == Z80InstructionCompilationConstants.Page.Ed ||
                    _capturedPage is not (Z80InstructionCompilationConstants.Page.Cb or
                        Z80InstructionCompilationConstants.Page.IndexedCb) &&
                    BlockEndOpcodes[_capturedOpcode];

            private bool TryCaptureOpcode(out byte opcode)
            {
                int page = (int)(_captureAddress >> Z80InstructionCompilationConstants.WindowPageShift);
                int offset = (int)(_captureAddress & (Z80InstructionCompilationConstants.WindowPageBytes - 1));
                if ((uint)page < (uint)_translationCpu._readMap.Length)
                {
                    ReadOnlySpan<byte> view = _translationCpu._readMap[page].Span;
                    if ((uint)offset < (uint)view.Length)
                    {
                        opcode = view[offset];
                        return true;
                    }
                }
                opcode = 0;
                return false;
            }

            private void InstructionBoundary(uint address)
            {
                _effectLocation = new(address,
                    (ulong)Z80InstructionCompilationConstants.Stage.Boundary, _key.Variant, 0);
                Guard(NotBool(Bin(Dynarec.IrOp.LessUnsigned,
                        Load(Z80InstructionCompilationConstants.Word.Cycles),
                        Load(Z80InstructionCompilationConstants.Word.Target))),
                    Destination(), Dynarec.ExitReason.Stop);

                Dynarec.Value interrupt = Bin(Dynarec.IrOp.And,
                    NonZero(Load(Z80InstructionCompilationConstants.Word.IrqState)),
                    Bin(Dynarec.IrOp.And,
                        NonZero(Load(Z80InstructionCompilationConstants.Word.Iff1)),
                        NotBool(NonZero(Load(Z80InstructionCompilationConstants.Word.AfterEi)))));
                BeginIf(interrupt);
                Dynarec.Value status = CallValue(Z80InstructionCompilationConstants.BeforeHelper, []);
                Guard(Equal(status, Const(Z80InstructionCompilationConstants.BoundaryConsumed)),
                    Destination(), Dynarec.ExitReason.Stop);
                EndIf();

                Guard(NotBool(Equal(PairWord(Z80InstructionCompilationConstants.Word.Pc), Const(address))),
                    Destination(), Dynarec.ExitReason.None);
                Dynarec.Value variant = _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64,
                    auxiliary: Field(Z80InstructionCompilationConstants.VariantOffset));
                Guard(NotBool(_b.Emit(Dynarec.IrOp.Equal, Dynarec.DataType.I32,
                        variant, _b.Constant(Dynarec.DataType.I64, _key.Variant))),
                    Destination(), Dynarec.ExitReason.None);
                Store(Z80InstructionCompilationConstants.Word.AfterEi, Const(0));
            }

            private Dynarec.IrRegion CompileInstructionBlock()
            {
                _instructionBlock = true;
                int limit = Math.Max(1, _translationCpu._nativeBlockInstructionLimit);
                Dynarec.TranslationLocation? tail = null;
                for (int instruction = 0; instruction < limit; instruction++)
                {
                    uint address = _captureAddress;
                    if (instruction != 0)
                    {
                        var location = new Dynarec.TranslationLocation(address,
                            (ulong)Z80InstructionCompilationConstants.Stage.Boundary,
                            _key.Variant, _key.MemoryView, _key.Continuation);
                        if (_nativeRuntime.HasEntry(location))
                        {
                            tail = location;
                            break;
                        }

                        int body = _b.CreateBlock();
                        _b.Jump(body);
                        int entry = _b.CreateBlock();
                        _b.AddEntry(location, entry);
                        _b.SelectBlock(entry);
                        EmitEntry(location);
                        _b.Jump(body);
                        _b.SelectBlock(body);
                    }
                    InstructionBoundary(address);
                    Acquire(Z80InstructionCompilationConstants.Page.Base, true);

                    bool complete = false;
                    // Bound long prefix streams without discarding the acquired continuation.
                    for (int part = 0; _captureAvailable && part < limit; part++)
                    {
                        _b.AddDependency(new(Z80InstructionCompilationConstants.CodeSpace,
                            (_captureAddress - 1) & Z80InstructionCompilationConstants.WordMask, 1, _key.Mode));
                        complete = EmitPage();
                        if (complete) break;
                        if (_captureIndexedBits)
                            Acquire(Z80InstructionCompilationConstants.Page.IndexedCb, false, opcodeFetch: false);
                    }
                    if (!complete || EndsInstructionBlock || !TryCaptureOpcode(out _)) break;
                }

                Guard(Bin(Dynarec.IrOp.And,
                        Equal(Load(Z80InstructionCompilationConstants.Word.Continuation),
                            Const((uint)Z80InstructionCompilationConstants.Stage.Boundary)),
                        NotBool(Bin(Dynarec.IrOp.LessUnsigned,
                            Load(Z80InstructionCompilationConstants.Word.Cycles),
                            Load(Z80InstructionCompilationConstants.Word.Target)))),
                    Destination(), Dynarec.ExitReason.Stop);
                ChargeContinuation();
                _b.Exit(Dynarec.ExitReason.None,
                    tail is { } tailLocation ? _b.AddExit(tailLocation, [], true) : Destination());
                // Every captured opcode belongs to this image; operands remain live reads.
                return _b.Finish(_entry);
            }
        }
    }
}
