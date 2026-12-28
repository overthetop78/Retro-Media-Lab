using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using Cpu6809NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private sealed partial class PortableFrontend
    {
        private static Dynarec.IrRegion CompileContinuation(Dynarec.TranslationLocation key)
            => new InstructionEmitter(key).Compile();

        private sealed partial class InstructionEmitter
        {
            private Dynarec.ExitReason _exit = Dynarec.ExitReason.None;
            private Dynarec.Value _stopAfterInstruction = Dynarec.Value.None;
            private byte Opcode => (byte)(_key.Pc >> Cpu6809NativeConstants.OpcodeKeyShift);
            private int Page => (byte)(_key.Mode >> Cpu6809NativeConstants.PageKeyShift);
            private byte Post => (byte)(_key.Mode >> Cpu6809NativeConstants.PostKeyShift);

            private int Destination()
                => _b.AddExit(new(0, 0, 0, 0), [], true,
                [
                    new(Dynarec.LocationField.Pc, _b.Emit(Dynarec.IrOp.And, Dynarec.DataType.I64,
                        LoadWide(Cpu6809NativeConstants.Word.ModeLow),
                        _b.Constant(Dynarec.DataType.I64, Cpu6809NativeConstants.WordMask))),
                    new(Dynarec.LocationField.Mode, _b.Emit(Dynarec.IrOp.And, Dynarec.DataType.I64,
                        LoadWide(Cpu6809NativeConstants.Word.ModeLow),
                        _b.Constant(Dynarec.DataType.I64, ~(ulong)Cpu6809NativeConstants.WordMask)))
                ]);
            private void ChargeContinuation()
                => _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None,
                    Dynarec.Value.None, Dynarec.Value.None,
                    immediate: Cpu6809NativeConstants.ContinuationBudget);
            private void Guard(Dynarec.Value condition, int snapshot, Dynarec.ExitReason reason)
            {
                int leave = _b.CreateBlock();
                int next = _b.CreateBlock();
                _b.Branch(condition, leave, next);
                _b.SelectBlock(leave);
                ChargeContinuation();
                _b.Exit(reason, snapshot);
                _b.SelectBlock(next);
            }

            private void Synchronize()
            {
                Dynarec.Value stage = Load(Cpu6809NativeConstants.Word.Continuation);
                Dynarec.Value plain = Or(Equal(stage, Const((uint)Cpu6809NativeConstants.Stage.Boundary)),
                    Equal(stage, Const((uint)Cpu6809NativeConstants.Stage.FetchOpcode)));
                Dynarec.Value instruction = Or(
                    ShiftLeft(Load(Cpu6809NativeConstants.Word.Opcode), Cpu6809NativeConstants.OpcodeKeyShift),
                    ShiftLeft(Load(Cpu6809NativeConstants.Word.Page), Cpu6809NativeConstants.PageKeyShift));
                Dynarec.Value postStage = Or(
                    Or(Equal(stage, Const((uint)Cpu6809NativeConstants.Stage.Indexed)),
                        Equal(stage, Const((uint)Cpu6809NativeConstants.Stage.Stack))),
                    Or(Equal(stage, Const((uint)Cpu6809NativeConstants.Stage.Transfer)),
                        Equal(stage, Const((uint)Cpu6809NativeConstants.Stage.InterruptReturn))));
                Dynarec.Value low = Or(stage, Or(Choose(plain, Const(0), instruction),
                    Choose(postStage, ShiftLeft(Load(Cpu6809NativeConstants.Word.Post),
                        Cpu6809NativeConstants.PostKeyShift), Const(0))));
                Dynarec.Value wide = Unary(Dynarec.IrOp.ZeroExtend, low, Dynarec.DataType.I64);
                Dynarec.Value freeRun = Unary(Dynarec.IrOp.ZeroExtend,
                    Binary(Dynarec.IrOp.LessUnsigned, Const(0), Load(Cpu6809NativeConstants.Word.FreeRun)), Dynarec.DataType.I64);
                freeRun = _b.Emit(Dynarec.IrOp.ShiftLeft, Dynarec.DataType.I64, freeRun,
                    Const(Cpu6809NativeConstants.FreeRunKeyShift));
                Store(Cpu6809NativeConstants.Word.ModeLow,
                    _b.Emit(Dynarec.IrOp.Or, Dynarec.DataType.I64, wide, freeRun));
                Store(Cpu6809NativeConstants.Word.VariantLow, _b.Constant(Dynarec.DataType.I64, 0));
            }
            private void Next(Cpu6809NativeConstants.Stage stage) => Store(Cpu6809NativeConstants.Word.Continuation, Const((uint)stage));

            private void FinishInstruction(Dynarec.Value cycles, byte opcode, int page)
            {
                RememberStoreFlags(opcode, page);
                _stopAfterInstruction = CallService(Cpu6809NativeConstants.PadHelper, Dynarec.DataType.I32, [cycles]);
            }

            private void FinishInstruction(int cycles, byte opcode, int page)
                => FinishInstruction(Const(checked((uint)cycles)), opcode, page);

            private void FetchOpcode()
            {
                Dynarec.Value opcode = Fetch();
                Dynarec.Value first = Equal(opcode, Const(Cpu6809Constants.FirstPrefix));
                Dynarec.Value second = Equal(opcode, Const(Cpu6809Constants.SecondPrefix));
                Dynarec.Value prefix = Or(first, second);
                Dynarec.Value oldPage = Load(Cpu6809NativeConstants.Word.Page);
                Dynarec.Value page = Choose(prefix,
                    Choose(Equal(oldPage, Const(0)), opcode, oldPage), oldPage);
                Dynarec.Value count = Choose(prefix,
                    Add(Load(Cpu6809NativeConstants.Word.Prefixes), Const(1)), Load(Cpu6809NativeConstants.Word.Prefixes));
                Dynarec.Value exhausted = Binary(Dynarec.IrOp.And, prefix, Equal(count, Const(Cpu6809Constants.AddressSpaceSize)));
                Store(Cpu6809NativeConstants.Word.Opcode, opcode);
                Store(Cpu6809NativeConstants.Word.Page, page);
                Store(Cpu6809NativeConstants.Word.Prefixes, count);
                Store(Cpu6809NativeConstants.Word.PendingPage, Choose(exhausted, page, Const(0)));
                Store(Cpu6809NativeConstants.Word.Continuation, Choose(exhausted, Const((uint)Cpu6809NativeConstants.Stage.Boundary),
                    Choose(prefix, Const((uint)Cpu6809NativeConstants.Stage.FetchOpcode), Const((uint)Cpu6809NativeConstants.Stage.Execute))));
                Synchronize();
                Guard(exhausted, Destination(), Dynarec.ExitReason.Stop);
            }

            private void SplitPost(Cpu6809NativeConstants.Stage stage, bool indexed)
            {
                Dynarec.Value post = Fetch();
                Store(Cpu6809NativeConstants.Word.Post, post);
                if (indexed)
                {
                    Dynarec.Value register = And(ShiftRight(post, Cpu6809Constants.RegisterShift), Cpu6809Constants.RegisterMask);
                    Dynarec.Value basis = Choose(Equal(register, Const(0)), Load(Cpu6809NativeConstants.Word.X),
                        Choose(Equal(register, Const(1)), Load(Cpu6809NativeConstants.Word.Y),
                            Choose(Equal(register, Const(2)), Load(Cpu6809NativeConstants.Word.U), Load(Cpu6809NativeConstants.Word.S))));
                    Store(Cpu6809NativeConstants.Word.Basis, basis);
                }
                Next(stage);
            }

            private int AddressMode(byte opcode)
            {
                if (opcode is >= 0x30 and <= 0x33) return 2;
                if (opcode >= 0x80) return opcode >> (Cpu6809Constants.ByteBits / 2) & Cpu6809Constants.RegisterMask;
                if (opcode <= 0x0f) return 1;
                if (opcode is >= 0x60 and <= 0x6f) return 2;
                if (opcode is >= 0x70 and <= 0x7f) return 3;
                return 0;
            }

            private void ExecuteKnownOpcode(bool indexed)
            {
                byte opcode = Opcode;
                int page = Page;
                if (opcode == Cpu6809Constants.FreeRunOpcode)
                {
                    Store(Cpu6809NativeConstants.Word.FreeRun, Const(1));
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
                    bool longBranch = page == Cpu6809Constants.FirstPrefix;
                    Dynarec.Value cycles = Branch(opcode, longBranch);
                    if (!longBranch && page != 0) cycles = Add(cycles, Const(1));
                    FinishInstruction(cycles, opcode, page);
                    return;
                }
                int pageExtra = page != 0 && opcode < 0x80 ? 1 : 0;
                int mode = AddressMode(opcode);
                if (!indexed && mode == 2)
                {
                    SplitPost(Cpu6809NativeConstants.Stage.Indexed, true);
                    return;
                }
                Dynarec.Value address = mode switch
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
                    Cpu6809NativeConstants.Word register = opcode switch
                    {
                        0x30 => Cpu6809NativeConstants.Word.X,
                        0x31 => Cpu6809NativeConstants.Word.Y,
                        0x32 => Cpu6809NativeConstants.Word.S,
                        _ => Cpu6809NativeConstants.Word.U
                    };
                    Store(register, address);
                    if (opcode <= 0x31)
                        Store(Cpu6809NativeConstants.Word.Cc, SetFlag(Load(Cpu6809NativeConstants.Word.Cc), Cpu6809Constants.Zero, Equal(address, Const(0))));
                    if (opcode == 0x32) Store(Cpu6809NativeConstants.Word.StackInitialized, Const(1));
                    FinishInstruction(4 + pageExtra, opcode, page);
                    return;
                }
                if (opcode is >= 0x34 and <= 0x37)
                {
                    SplitPost(Cpu6809NativeConstants.Stage.Stack, false);
                    return;
                }
                if (opcode is 0x1e or 0x1f)
                {
                    SplitPost(Cpu6809NativeConstants.Stage.Transfer, false);
                    return;
                }
                if (opcode == 0x3b)
                {
                    Read(Load(Cpu6809NativeConstants.Word.Pc));
                    PullRegisters(1, false);
                    Dynarec.Value entire = IsNonZero(And(Load(Cpu6809NativeConstants.Word.Cc), Cpu6809Constants.EntireState));
                    Store(Cpu6809NativeConstants.Word.Post, Choose(entire, Const(Cpu6809NativeConstants.ReturnEntireMask), Const(Cpu6809NativeConstants.ReturnPcMask)));
                    Next(Cpu6809NativeConstants.Stage.InterruptReturn);
                    return;
                }
                FinishInstruction(SimpleInstruction(opcode) + pageExtra, opcode, page);
            }

            internal Dynarec.IrRegion Compile()
            {
                Cpu6809NativeConstants.Stage stage = (Cpu6809NativeConstants.Stage)(byte)_key.Pc;
                switch (stage)
                {
                    case Cpu6809NativeConstants.Stage.Boundary:
                    {
                        Dynarec.Value consumed = CallService(Cpu6809NativeConstants.BeforeHelper, Dynarec.DataType.I32, []);
                        Guard(Equal(consumed, Const(Cpu6809NativeConstants.BoundaryConsumed)), Destination(), Dynarec.ExitReason.Stop);
                        if ((_key.Mode & (1UL << Cpu6809NativeConstants.FreeRunKeyShift)) != 0)
                        {
                            Fetch();
                            Next(Cpu6809NativeConstants.Stage.Boundary);
                            _exit = Dynarec.ExitReason.Stop;
                        }
                        else FetchOpcode();
                        break;
                    }
                    case Cpu6809NativeConstants.Stage.FetchOpcode:
                        FetchOpcode();
                        break;
                    case Cpu6809NativeConstants.Stage.Execute:
                        ExecuteKnownOpcode(false);
                        break;
                    case Cpu6809NativeConstants.Stage.Indexed:
                        ExecuteKnownOpcode(true);
                        break;
                    case Cpu6809NativeConstants.Stage.Stack:
                        FinishInstruction(StackInstruction(Post, (Opcode & 1) != 0, (Opcode & 2) != 0)
                            + (Page == 0 ? 0 : 1), Opcode, Page);
                        break;
                    case Cpu6809NativeConstants.Stage.Transfer:
                        Transfer(Post, Opcode == 0x1e);
                        FinishInstruction((Opcode == 0x1e ? 8 : 6) + (Page == 0 ? 0 : 1), Opcode, Page);
                        break;
                    case Cpu6809NativeConstants.Stage.InterruptReturn:
                        PullRegisters(Post, false);
                        Read(Load(Cpu6809NativeConstants.Word.S));
                        FinishInstruction((Post == Cpu6809NativeConstants.ReturnEntireMask ? Cpu6809NativeConstants.ReturnEntireCycles : Cpu6809NativeConstants.ReturnFastCycles)
                            + (Page == 0 ? 0 : 1), Opcode, Page);
                        break;
                    default:
                        throw new InvalidOperationException(Cpu6809NativeConstants.StateError);
                }
                Synchronize();
                if (_stopAfterInstruction != Dynarec.Value.None)
                    Guard(Equal(_stopAfterInstruction, Const(Cpu6809NativeConstants.BoundaryConsumed)),
                        Destination(), Dynarec.ExitReason.Stop);
                ChargeContinuation();
                _b.Exit(_exit, Destination());
                _b.AddDependency(new(Cpu6809NativeConstants.CodeSpace, _key.Pc, 1, _key.Mode | _key.Pc));
                return _b.Finish(_entry);
            }
        }
    }
}
