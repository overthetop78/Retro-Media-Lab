using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private readonly List<(uint Address, int Entry)> _localEntries = [];

        private Dynarec.IrRegion CompileContinuation(Dynarec.TranslationLocation key) => new InstructionEmitter(key, _cpu, _runtime!, _windowVersionKnown).Compile(_localEntries);

        private sealed partial class InstructionEmitter
        {
            private bool EmitPage()
            {
                int table = Page switch
                {
                    Z80InstructionCompilationConstants.Page.Base => 0,
                    Z80InstructionCompilationConstants.Page.Cb => 1,
                    Z80InstructionCompilationConstants.Page.Ed => 2,
                    Z80InstructionCompilationConstants.Page.Ix or Z80InstructionCompilationConstants.Page.Iy => 3,
                    Z80InstructionCompilationConstants.Page.IndexedCb => 4,
                    _ => throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError)
                };
                Charge(table, Opcode);
                bool complete;
                switch (Page)
                {
                    case Z80InstructionCompilationConstants.Page.Base: complete = EmitBase(Opcode); break;
                    case Z80InstructionCompilationConstants.Page.Cb: EmitBits(Opcode, false); complete = true; break;
                    case Z80InstructionCompilationConstants.Page.Ed: EmitExtended(Opcode); complete = true; break;
                    case Z80InstructionCompilationConstants.Page.Ix: complete = EmitIndexed(Opcode, Z80InstructionCompilationConstants.Word.Ix); break;
                    case Z80InstructionCompilationConstants.Page.Iy: complete = EmitIndexed(Opcode, Z80InstructionCompilationConstants.Word.Iy); break;
                    case Z80InstructionCompilationConstants.Page.IndexedCb: EmitBits(Opcode, true); complete = true; break;
                    default: throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
                }
                if (complete) Finish();
                return complete;
            }

            internal Dynarec.IrRegion Compile(List<(uint Address, int Entry)> localEntries)
            {
                if ((Z80InstructionCompilationConstants.Stage)(byte)_key.Mode ==
                    Z80InstructionCompilationConstants.Stage.Boundary)
                {
                    _captureAddress = (uint)_key.Pc;
                    if (TryCaptureOpcode(out _)) return CompileInstructionBlock(localEntries);
                }
                switch ((Z80InstructionCompilationConstants.Stage)(byte)_key.Mode)
                {
                    case Z80InstructionCompilationConstants.Stage.Boundary:
                    {
                        Dynarec.Value status = CallValue(Z80InstructionCompilationConstants.BeforeHelper, []);
                        Guard(Equal(status, Const(Z80InstructionCompilationConstants.BoundaryConsumed)), Dynarec.ExitReason.Stop);
                        Store(Z80InstructionCompilationConstants.Word.AfterEi, Const(0));
                        Acquire(Z80InstructionCompilationConstants.Page.Base, true);
                        break;
                    }
                    case Z80InstructionCompilationConstants.Stage.Execute: EmitPage(); break;
                    case Z80InstructionCompilationConstants.Stage.Conditional: EmitConditionalTaken(); Finish(); break;
                    case Z80InstructionCompilationConstants.Stage.IndexedBits: Acquire(Z80InstructionCompilationConstants.Page.IndexedCb, false, opcodeFetch: false); break;
                    default: throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
                }
                _b.AddDependency(new(Z80InstructionCompilationConstants.CodeSpace, _key.Pc, 1, _key.Mode));
                return FinishRegion();
            }
        }
    }
}
