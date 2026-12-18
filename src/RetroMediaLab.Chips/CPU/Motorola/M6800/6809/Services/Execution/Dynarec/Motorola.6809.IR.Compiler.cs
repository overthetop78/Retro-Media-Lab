using System.Buffers.Binary;
using C = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using N = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private sealed partial class PortableFrontend
    {
        private static J.IrBlock CompileContinuation(J.Key key)
            => new InstructionEmitter(key).Compile();

        private sealed partial class InstructionEmitter
        {
            private J.Exit _exit = J.Exit.Dispatch;
            private byte Opcode => (byte)(_key.Mode >> N.OpcodeKeyShift);
            private int Page => (byte)(_key.Mode >> N.PageKeyShift);
            private byte Post => (byte)(_key.Mode >> N.PostKeyShift);

            private J.Destination Destination()
                => new(_b.Unary(J.IrOp.ZeroExtend, Load(N.Word.Pc), J.IrType.I64),
                    _b.LoadState(N.Offset(N.Word.ModeLow), J.IrType.I64),
                    _b.LoadState(N.Offset(N.Word.VariantLow), J.IrType.I64));

            private void Synchronize() => Call(N.SynchronizeHelper, []);
            private void Next(N.Stage stage) => Store(N.Word.Continuation, Const((uint)stage));

            private void FinishInstruction(J.Value cycles, byte opcode, int page)
            {
                RememberStoreFlags(opcode, page);
                Call(N.PadHelper, [cycles]);
                Call(N.FinishHelper, []);
                _exit = J.Exit.Stopped;
            }

            private void FinishInstruction(int cycles, byte opcode, int page)
                => FinishInstruction(Const(checked((uint)cycles)), opcode, page);

            private void FetchOpcode()
            {
                J.Value opcode = Fetch();
                J.Value first = Equal(opcode, Const(C.FirstPrefix));
                J.Value second = Equal(opcode, Const(C.SecondPrefix));
                J.Value prefix = Or(first, second);
                J.Value oldPage = Load(N.Word.Page);
                J.Value page = _b.Choose(prefix,
                    _b.Choose(Equal(oldPage, Const(0)), opcode, oldPage), oldPage);
                J.Value count = _b.Choose(prefix,
                    Add(Load(N.Word.Prefixes), Const(1)), Load(N.Word.Prefixes));
                J.Value exhausted = Binary(J.IrOp.And, prefix, Equal(count, Const(C.AddressSpaceSize)));
                Store(N.Word.Opcode, opcode);
                Store(N.Word.Page, page);
                Store(N.Word.Prefixes, count);
                Store(N.Word.PendingPage, _b.Choose(exhausted, page, Const(0)));
                Store(N.Word.Continuation, _b.Choose(exhausted, Const((uint)N.Stage.Boundary),
                    _b.Choose(prefix, Const((uint)N.Stage.FetchOpcode), Const((uint)N.Stage.Execute))));
                Synchronize();
                _b.Guard(exhausted, Destination(), J.Exit.Stopped, _baseCycles);
            }

            private void SplitPost(N.Stage stage, bool indexed)
            {
                J.Value post = Fetch();
                Store(N.Word.Post, post);
                if (indexed)
                {
                    J.Value register = And(ShiftRight(post, C.RegisterShift), C.RegisterMask);
                    J.Value basis = _b.Choose(Equal(register, Const(0)), Load(N.Word.X),
                        _b.Choose(Equal(register, Const(1)), Load(N.Word.Y),
                            _b.Choose(Equal(register, Const(2)), Load(N.Word.U), Load(N.Word.S))));
                    Store(N.Word.Basis, basis);
                }
                Next(stage);
            }

            private int AddressMode(byte opcode)
            {
                if (opcode is >= 0x30 and <= 0x33) return 2;
                if (opcode >= 0x80) return opcode >> (C.ByteBits / 2) & C.RegisterMask;
                if (opcode <= 0x0f) return 1;
                if (opcode is >= 0x60 and <= 0x6f) return 2;
                if (opcode is >= 0x70 and <= 0x7f) return 3;
                return 0;
            }

            private void ExecuteKnownOpcode(bool indexed)
            {
                byte opcode = Opcode;
                int page = Page;
                if (opcode == C.FreeRunOpcode)
                {
                    Store(N.Word.FreeRun, Const(1));
                    FinishInstruction(page == 0 ? 1 : 2, opcode, page);
                    return;
                }
                if (opcode is 0x3e or 0x3f)
                {
                    FinishInstruction(SoftwareInterrupt(page, opcode == 0x3e), opcode, page);
                    return;
                }
                if (opcode is >= 0x20 and <= 0x2f)
                {
                    bool longBranch = page == C.FirstPrefix;
                    J.Value cycles = Branch(opcode, longBranch);
                    if (!longBranch && page != 0) cycles = Add(cycles, Const(1));
                    FinishInstruction(cycles, opcode, page);
                    return;
                }
                int pageExtra = page != 0 && opcode < 0x80 ? 1 : 0;
                int mode = AddressMode(opcode);
                if (!indexed && mode == 2)
                {
                    SplitPost(N.Stage.Indexed, true);
                    return;
                }
                J.Value address = mode switch
                {
                    1 => DirectAddress(),
                    2 => IndexedAddress(Post),
                    3 => ExtendedAddress(),
                    _ => Const(0)
                };
                if (opcode >= 0x80)
                {
                    FinishInstruction(DataInstruction(opcode, page, address), opcode, page);
                    return;
                }
                if (opcode <= 0x0f || opcode is >= 0x40 and <= 0x7f)
                {
                    FinishInstruction(UnaryInstruction(opcode, address) + pageExtra, opcode, page);
                    return;
                }
                if (opcode is >= 0x30 and <= 0x33)
                {
                    N.Word register = opcode switch
                    {
                        0x30 => N.Word.X,
                        0x31 => N.Word.Y,
                        0x32 => N.Word.S,
                        _ => N.Word.U
                    };
                    Store(register, address);
                    if (opcode <= 0x31)
                        Store(N.Word.Cc, SetFlag(Load(N.Word.Cc), C.Zero, Equal(address, Const(0))));
                    if (opcode == 0x32) Store(N.Word.StackInitialized, Const(1));
                    FinishInstruction(4 + pageExtra, opcode, page);
                    return;
                }
                if (opcode is >= 0x34 and <= 0x37)
                {
                    SplitPost(N.Stage.Stack, false);
                    return;
                }
                if (opcode is 0x1e or 0x1f)
                {
                    SplitPost(N.Stage.Transfer, false);
                    return;
                }
                if (opcode == 0x3b)
                {
                    Read(Load(N.Word.Pc));
                    PullRegisters(1, false);
                    J.Value entire = IsNonZero(And(Load(N.Word.Cc), C.EntireState));
                    Store(N.Word.Post, _b.Choose(entire, Const(N.ReturnEntireMask), Const(N.ReturnPcMask)));
                    Next(N.Stage.InterruptReturn);
                    return;
                }
                FinishInstruction(SimpleInstruction(opcode) + pageExtra, opcode, page);
            }

            internal J.IrBlock Compile()
            {
                _b.Checkpoint(_key.Pc, 0);
                N.Stage stage = (N.Stage)(byte)_key.Mode;
                switch (stage)
                {
                    case N.Stage.Boundary:
                    {
                        J.Value consumed = _b.Call(N.BeforeHelper, J.IrType.I32, [], 0);
                        _b.Guard(Equal(consumed, Const(N.BoundaryConsumed)), Destination(), J.Exit.Stopped, 0);
                        if ((_key.Mode & (1UL << N.FreeRunKeyShift)) != 0)
                        {
                            Fetch();
                            Call(N.FinishHelper, []);
                            _exit = J.Exit.Stopped;
                        }
                        else FetchOpcode();
                        break;
                    }
                    case N.Stage.FetchOpcode:
                        FetchOpcode();
                        break;
                    case N.Stage.Execute:
                        ExecuteKnownOpcode(false);
                        break;
                    case N.Stage.Indexed:
                        ExecuteKnownOpcode(true);
                        break;
                    case N.Stage.Stack:
                        FinishInstruction(StackInstruction(Post, (Opcode & 1) != 0, (Opcode & 2) != 0)
                            + (Page == 0 ? 0 : 1), Opcode, Page);
                        break;
                    case N.Stage.Transfer:
                        Transfer(Post, Opcode == 0x1e);
                        FinishInstruction((Opcode == 0x1e ? 8 : 6) + (Page == 0 ? 0 : 1), Opcode, Page);
                        break;
                    case N.Stage.InterruptReturn:
                        PullRegisters(Post, false);
                        Read(Load(N.Word.S));
                        FinishInstruction((Post == N.ReturnEntireMask ? N.ReturnEntireCycles : N.ReturnFastCycles)
                            + (Page == 0 ? 0 : 1), Opcode, Page);
                        break;
                    default:
                        throw new InvalidOperationException(N.StateError);
                }
                Synchronize();
                J.Destination destination = Destination();
                Span<byte> identity = stackalloc byte[3 * sizeof(ulong)];
                BinaryPrimitives.WriteUInt64LittleEndian(identity, _key.Pc);
                BinaryPrimitives.WriteUInt64LittleEndian(identity[sizeof(ulong)..], _key.Mode);
                BinaryPrimitives.WriteUInt64LittleEndian(identity[(2 * sizeof(ulong))..], _key.Variant);
                return _b.Finish(new J.Terminal(J.Value.None, destination, destination, _baseCycles, _exit), identity, []);
            }
        }
    }
}
