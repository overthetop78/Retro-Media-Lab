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
            private readonly bool _versionedCode;
            private bool _instructionBlock, _captureAvailable, _captureIndexedBits;
            private uint _captureAddress;
            private Dynarec.TranslationLocation _effectLocation;

            private int EffectExit(bool committed)
                => _b.AddExit(_effectLocation, [], committed);
            private byte _capturedOpcode;
            private Z80InstructionCompilationConstants.Page _capturedPage;
            private bool IsRelativeCondition => _capturedOpcode == 0x10 || (_capturedOpcode & 0xE7) == 0x20;
            private bool IsBlockRepeat => (_capturedOpcode & 0xF4) == 0xB0;

            private bool EndsInstructionBlock => _capturedPage switch
            {
                Z80InstructionCompilationConstants.Page.Cb or
                    Z80InstructionCompilationConstants.Page.IndexedCb => false,
                // RETN/RETI et les transferts qui peuvent répéter l'instruction ED.
                Z80InstructionCompilationConstants.Page.Ed =>
                    (_capturedOpcode & 0xC7) == 0x45 || IsBlockRepeat,
                // HALT, JR, JP, RET, CALL, JP indirect et RST.
                _ => _capturedOpcode is 0x76 or 0x18 or 0xC3 or 0xC9 or 0xCD or 0xE9 ||
                    (_capturedOpcode & 0xC7) == 0xC7
            };

            private bool IsConditionalTransfer =>
                _capturedPage is Z80InstructionCompilationConstants.Page.Base or
                    Z80InstructionCompilationConstants.Page.Ix or Z80InstructionCompilationConstants.Page.Iy &&
                (IsRelativeCondition ||
                    _capturedOpcode >= 0xC0 && (_capturedOpcode & 7) is 0 or 2 or 4);

            private bool TryCaptureOpcode(out byte opcode) => TryCaptureByte(_captureAddress, out opcode);

            private bool TryCaptureByte(uint address, out byte opcode)
            {
                int page = (int)(address >> Z80InstructionCompilationConstants.WindowPageShift);
                int offset = (int)(address & (Z80InstructionCompilationConstants.WindowPageBytes - 1));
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
                        Load(Z80InstructionCompilationConstants.Word.Target))), Dynarec.ExitReason.Stop);

                Dynarec.Value interrupt = Bin(Dynarec.IrOp.And,
                    NonZero(Load(Z80InstructionCompilationConstants.Word.IrqState)),
                    Bin(Dynarec.IrOp.And,
                        NonZero(Load(Z80InstructionCompilationConstants.Word.Iff1)),
                        NotBool(NonZero(Load(Z80InstructionCompilationConstants.Word.AfterEi)))));
                BeginIf(interrupt);
                Dynarec.Value status = CallValue(Z80InstructionCompilationConstants.BeforeHelper, []);
                Guard(Equal(status, Const(Z80InstructionCompilationConstants.BoundaryConsumed)), Dynarec.ExitReason.Stop);
                EndIf();

                // Remap only at an instruction boundary, after any interrupt bus activity.
                // All instruction bytes are fetched before the instruction can change banks.
                if (_versionedCode)
                    Guard(NotBool(Load(Z80InstructionCompilationConstants.Word.WindowReady)), Dynarec.ExitReason.Stop);
                Guard(NotBool(Equal(Load(Z80InstructionCompilationConstants.Word.Pc), Const(address))), Dynarec.ExitReason.None);
                Dynarec.Value variant = _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64,
                    auxiliary: Field(Z80InstructionCompilationConstants.VariantOffset));
                Guard(NotBool(_b.Emit(Dynarec.IrOp.Equal, Dynarec.DataType.I32,
                        variant, _b.Constant(Dynarec.DataType.I64, _key.Variant))), Dynarec.ExitReason.None);
                Store(Z80InstructionCompilationConstants.Word.AfterEi, Const(0));
            }

            private void LinkLocalJump(List<(uint Address, int Entry)> localEntries)
            {
                uint target;
                if (_capturedPage == Z80InstructionCompilationConstants.Page.Ed)
                {
                    if (!IsBlockRepeat) return;
                    target = unchecked((ushort)(_captureAddress - 2));
                }
                else if (_capturedPage is Z80InstructionCompilationConstants.Page.Base or
                    Z80InstructionCompilationConstants.Page.Ix or Z80InstructionCompilationConstants.Page.Iy)
                {
                    if (_capturedOpcode == 0x18 || IsRelativeCondition)
                    {
                        if (!TryCaptureByte(unchecked((ushort)(_captureAddress - 1)), out byte distance)) return;
                        target = unchecked((ushort)((int)_captureAddress + (sbyte)distance));
                    }
                    else
                    {
                        if (_capturedOpcode != 0xC3 && (_capturedOpcode & 0xC7) != 0xC2) return;
                        if (!TryCaptureByte(unchecked((ushort)(_captureAddress - 2)), out byte low) ||
                            !TryCaptureByte(unchecked((ushort)(_captureAddress - 1)), out byte high)) return;
                        target = (uint)(low | (high << Z80InstructionCompilationConstants.ByteBits));
                    }
                }
                else return;

                foreach (var location in localEntries)
                {
                    if (location.Address != target) continue;
                    LinkJump(target, location.Entry);
                    break;
                }
            }

            private Dynarec.IrRegion CompileInstructionBlock(List<(uint Address, int Entry)> localEntries)
            {
                localEntries.Clear();
                localEntries.Add((_captureAddress, _entry));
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
                            // Sans nouvelle entrée locale, InstructionBoundary ne vérifiera
                            // pas le PC. Un saut pris garde sa destination effective.
                            if (!IsConditionalTransfer) tail = location;
                            break;
                        }

                        int body = _b.CreateBlock();
                        _b.Jump(body);
                        int entry = _b.CreateBlock();
                        _b.AddEntry(location, entry);
                        localEntries.Add((address, entry));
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
                    if (complete && limit > 1) LinkLocalJump(localEntries);
                    if (!complete || EndsInstructionBlock || !TryCaptureOpcode(out _)) break;
                }

                Guard(Bin(Dynarec.IrOp.And,
                        Equal(Load(Z80InstructionCompilationConstants.Word.Continuation),
                            Const((uint)Z80InstructionCompilationConstants.Stage.Boundary)),
                        NotBool(Bin(Dynarec.IrOp.LessUnsigned,
                            Load(Z80InstructionCompilationConstants.Word.Cycles),
                            Load(Z80InstructionCompilationConstants.Word.Target)))), Dynarec.ExitReason.Stop);
                // Every captured opcode belongs to this image; operands remain live reads.
                return FinishRegion(tail);
            }
        }
    }
}
