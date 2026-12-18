using System.Buffers.Binary;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private static J.IrBlock CompileContinuation(J.Key key) => new InstructionEmitter(key).Compile();

        private sealed partial class InstructionEmitter
        {
            private void EmitPage()
            {
                int table = Page switch
                {
                    N.Page.Base => 0,
                    N.Page.Cb => 1,
                    N.Page.Ed => 2,
                    N.Page.Ix or N.Page.Iy => 3,
                    N.Page.IndexedCb => 4,
                    _ => throw new InvalidOperationException(N.StateError)
                };
                Charge(table, Opcode);
                bool complete;
                switch (Page)
                {
                    case N.Page.Base: complete = EmitBase(Opcode); break;
                    case N.Page.Cb: EmitBits(Opcode, false); complete = true; break;
                    case N.Page.Ed: EmitExtended(Opcode); complete = true; break;
                    case N.Page.Ix: complete = EmitIndexed(Opcode, N.Word.Ix); break;
                    case N.Page.Iy: complete = EmitIndexed(Opcode, N.Word.Iy); break;
                    case N.Page.IndexedCb: EmitBits(Opcode, true); complete = true; break;
                    default: throw new InvalidOperationException(N.StateError);
                }
                if (complete) Finish();
            }

            internal J.IrBlock Compile()
            {
                _b.Checkpoint(_key.Pc, 0);
                switch ((N.Stage)(byte)_key.Mode)
                {
                    case N.Stage.Boundary:
                    {
                        J.Value status = CallValue(N.BeforeHelper, []);
                        _b.Guard(Equal(status, Const(N.BoundaryConsumed)), Destination(), J.Exit.Stopped, 0);
                        Store(N.Word.AfterEi, Const(0));
                        Acquire(N.Page.Base, true);
                        break;
                    }
                    case N.Stage.Execute: EmitPage(); break;
                    case N.Stage.Conditional: EmitConditionalTaken(); Finish(); break;
                    case N.Stage.IndexedBits: Acquire(N.Page.IndexedCb, false, opcodeFetch: false); break;
                    default: throw new InvalidOperationException(N.StateError);
                }
                J.Destination destination = Destination();
                Span<byte> identity = stackalloc byte[3 * sizeof(ulong)];
                BinaryPrimitives.WriteUInt64LittleEndian(identity, _key.Pc);
                BinaryPrimitives.WriteUInt64LittleEndian(identity[sizeof(ulong)..], _key.Mode);
                BinaryPrimitives.WriteUInt64LittleEndian(identity[(2 * sizeof(ulong))..], _key.Variant);
                return _b.Finish(new J.Terminal(J.Value.None, destination, destination, 0, _exit), identity, []);
            }
        }
    }
}
