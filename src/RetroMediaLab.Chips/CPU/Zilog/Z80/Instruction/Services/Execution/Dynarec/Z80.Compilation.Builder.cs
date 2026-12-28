using Z80CompilationArithmetic = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationArithmetic;
using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80CompilationFlags = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationFlags;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private readonly Dynarec.TranslationLocation _key;
            private readonly Dynarec.NativeRuntime _nativeRuntime;
            private Z80CompilationFlags.Access FlagsAccess => new(_key,
                Z80InstructionCompilationConstants.FirstFlagsSpace, Z80InstructionCompilationConstants.FirstFlagsReadHelper);
            private readonly Dynarec.RegionBuilder _b;
            private readonly int _entry;
            private int? _stopBlock, _dispatchBlock;
            private static readonly Dynarec.StateField[] Fields = CreateFields();
            private static Dynarec.StateField[] CreateFields()
            {
                var fields = new List<Dynarec.StateField>();
                for (int offset = 0; offset < Z80InstructionCompilationConstants.StateBytes; offset += sizeof(uint))
                {
                    bool wide = offset >= Z80InstructionCompilationConstants.ModeOffset;
                    fields.Add(new(fields.Count, offset, wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32));
                    if (wide) offset += sizeof(uint);
                }
                return fields.ToArray();
            }
            private static int Field(int offset)
            {
                for (int field = 0; field < Fields.Length; field++)
                    if (Fields[field].Offset == offset) return field;
                throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
            }
            private byte Opcode => _instructionBlock ? _capturedOpcode
                : (byte)(_key.Mode >> Z80InstructionCompilationConstants.OpcodeKeyShift);
            private Z80InstructionCompilationConstants.Page Page => _instructionBlock ? _capturedPage
                : (Z80InstructionCompilationConstants.Page)(byte)(_key.Mode >> Z80InstructionCompilationConstants.PageKeyShift);

            internal InstructionEmitter(Dynarec.TranslationLocation key, CpuZ80<TBus> cpu,
                Dynarec.NativeRuntime nativeRuntime, bool versionedCode)
            {
                _key = key;
                _nativeRuntime = nativeRuntime;
                _versionedCode = versionedCode;
                _translationCpu = cpu;
                _effectLocation = key;
                _b = new(new(new Guid(Z80InstructionCompilationConstants.FrontendId),
                    Z80InstructionCompilationConstants.FrontendRevision, Z80InstructionCompilationConstants.StateRevision,
                    Z80InstructionCompilationConstants.HelperRevision), key, Z80InstructionCompilationConstants.StateBytes, Fields);
                _entry = _b.CreateBlock();
                _b.SelectBlock(_entry);
                EmitEntry(key);
            }

            private void EmitEntry(Dynarec.TranslationLocation location)
            {
                _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None,
                    immediate: Z80InstructionCompilationConstants.ContinuationBudget,
                    auxiliary: _b.AddExit(location, [], false));
            }

#if RML_DYNAREC_COUNTERS
            private void IncrementCounter(int offset, Dynarec.Value? count = null)
            {
                Dynarec.Value entries = _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64,
                    auxiliary: Field(offset));
                Dynarec.Value delta = count is { } amount
                    ? Unary(Dynarec.IrOp.ZeroExtend, amount, Dynarec.DataType.I64)
                    : _b.Constant(Dynarec.DataType.I64, 1);
                _b.Effect(Dynarec.IrOp.StoreState,
                    _b.Emit(Dynarec.IrOp.Add, Dynarec.DataType.I64, entries, delta),
                    Dynarec.Value.None, Dynarec.Value.None,
                    auxiliary: Field(offset));
            }
#endif
            private Dynarec.Value Const(uint value) => _b.Constant(Dynarec.DataType.I32, value);
            private Dynarec.Value Load(Z80InstructionCompilationConstants.Word slot)
                => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: Field(Z80InstructionCompilationConstants.Offset(slot)));
            private void Store(Z80InstructionCompilationConstants.Word slot, Dynarec.Value value)
                => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None,
                    auxiliary: Field(Z80InstructionCompilationConstants.Offset(slot)));
            private Dynarec.Value Bin(Dynarec.IrOp op, Dynarec.Value a, Dynarec.Value b) => _b.Emit(op, Dynarec.DataType.I32, a, b);
            private Dynarec.Value Unary(Dynarec.IrOp operation, Dynarec.Value value, Dynarec.DataType type)
                => _b.Emit(operation, type, value);
            private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
                => _b.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);
            private Dynarec.Value Add(Dynarec.Value a, Dynarec.Value b) => Bin(Dynarec.IrOp.Add, a, b);
            private Dynarec.Value Sub(Dynarec.Value a, Dynarec.Value b) => Bin(Dynarec.IrOp.Subtract, a, b);
            private Dynarec.Value And(Dynarec.Value value, uint mask) => Bin(Dynarec.IrOp.And, value, Const(mask));
            private Dynarec.Value Or(Dynarec.Value a, Dynarec.Value b) => Bin(Dynarec.IrOp.Or, a, b);
            private Dynarec.Value Xor(Dynarec.Value a, Dynarec.Value b) => Bin(Dynarec.IrOp.Xor, a, b);
            private Dynarec.Value Equal(Dynarec.Value a, Dynarec.Value b) => Bin(Dynarec.IrOp.Equal, a, b);
            private Dynarec.Value NonZero(Dynarec.Value value) => Bin(Dynarec.IrOp.LessUnsigned, Const(0), value);
            private Dynarec.Value NotBool(Dynarec.Value value) => Xor(value, Const(1));
            private Dynarec.Value Byte(Dynarec.Value value) => And(value, Z80InstructionCompilationConstants.ByteMask);
            private Dynarec.Value Word(Dynarec.Value value) => And(value, Z80InstructionCompilationConstants.WordMask);
            private Dynarec.Value Shl(Dynarec.Value value, int bits) => Bin(Dynarec.IrOp.ShiftLeft, value, Const(checked((uint)bits)));
            private Dynarec.Value Shr(Dynarec.Value value, int bits) => Bin(Dynarec.IrOp.ShiftRight, value, Const(checked((uint)bits)));
            private Dynarec.Value SignedByte(Dynarec.Value value)
                => Bin(Dynarec.IrOp.ShiftArithmetic, Shl(Byte(value), Z80InstructionCompilationConstants.StateBits - Z80InstructionCompilationConstants.ByteBits), Const(Z80InstructionCompilationConstants.StateBits - Z80InstructionCompilationConstants.ByteBits));
            private Dynarec.Value CallService(int helper, Dynarec.DataType? type, ReadOnlySpan<Dynarec.Value> arguments)
            {
                Dynarec.Value result = _b.Call(helper, arguments, type, EffectExit(false), out int site);
                _b.SetCallSuccessExit(site, EffectExit(true));
                return result;
            }
            private void Call(int helper, ReadOnlySpan<Dynarec.Value> arguments) => CallService(helper, null, arguments);
            private Dynarec.Value CallValue(int helper, ReadOnlySpan<Dynarec.Value> arguments) => CallService(helper, Dynarec.DataType.I32, arguments);
            private Dynarec.Value PairWord(Z80InstructionCompilationConstants.Word pair) => Word(Load(pair));
            private Dynarec.Value Low(Z80InstructionCompilationConstants.Word pair) => Byte(Load(pair));
            private Dynarec.Value High(Z80InstructionCompilationConstants.Word pair) => Byte(Shr(Load(pair), Z80InstructionCompilationConstants.ByteBits));
            private void PairWord(Z80InstructionCompilationConstants.Word pair, Dynarec.Value value)
                => Store(pair, Or(And(Load(pair), Z80InstructionCompilationConstants.PairUpperMask), Word(value)));
            private void Low(Z80InstructionCompilationConstants.Word pair, Dynarec.Value value)
                => Store(pair, Or(And(Load(pair), Z80InstructionCompilationConstants.ByteUpperMask), Byte(value)));
            private void High(Z80InstructionCompilationConstants.Word pair, Dynarec.Value value)
                => Store(pair, Or(And(Load(pair), Z80InstructionCompilationConstants.PairWithoutHighByte), Shl(Byte(value), Z80InstructionCompilationConstants.ByteBits)));
            private Dynarec.Value A() => High(Z80InstructionCompilationConstants.Word.Af);
            private void A(Dynarec.Value value) => High(Z80InstructionCompilationConstants.Word.Af, value);
            private Dynarec.Value F() => Low(Z80InstructionCompilationConstants.Word.Af);
            private void F(Dynarec.Value value) => Low(Z80InstructionCompilationConstants.Word.Af, value);
            private Dynarec.Value Has(uint mask) => NonZero(And(F(), mask));
            private readonly Stack<int> _joins = new();
            private void BeginIf(Dynarec.Value condition)
            {
                int taken = _b.CreateBlock(), next = _b.CreateBlock();
                _b.Branch(condition, taken, next);
                _joins.Push(next);
                _b.SelectBlock(taken);
            }
            private void EndIf()
            {
                int next = _joins.Pop();
                _b.Jump(next);
                _b.SelectBlock(next);
            }
            private Dynarec.Value ReadSpace(ulong space, Dynarec.Value address)
            {
                int helper = space == Z80InstructionCompilationConstants.DataReadSpace
                    ? Z80InstructionCompilationConstants.ReadDataHelper : Z80InstructionCompilationConstants.ReadCodeHelper;
                Dynarec.Value wideAddress = Unary(Dynarec.IrOp.ZeroExtend, address, Dynarec.DataType.I64);
                Dynarec.Value ReadMapped() => _b.Emit(Dynarec.IrOp.LoadMemory,
                    Dynarec.DataType.I32, wideAddress, immediate: (ulong)EffectExit(false),
                    high: (ulong)EffectExit(true), auxiliary: _b.AddMemoryAccess(
                        new(space, sizeof(byte), sizeof(byte), false, false, helper)));

                if (_instructionBlock && _versionedCode && space == Z80InstructionCompilationConstants.CodeReadSpace)
                    return ReadMapped();

                Dynarec.Value ready = Load(Z80InstructionCompilationConstants.Word.WindowReady);
                BeginIf(ready);
                Store(Z80InstructionCompilationConstants.Word.MemoryValue, ReadMapped());
                EndIf();
                BeginIf(NotBool(ready));
                Store(Z80InstructionCompilationConstants.Word.MemoryValue,
                    CallValue(helper, [wideAddress]));
                EndIf();
                return Load(Z80InstructionCompilationConstants.Word.MemoryValue);
            }
            private Dynarec.Value Read(Dynarec.Value address) => ReadSpace(Z80InstructionCompilationConstants.DataReadSpace, address);
            private void Write(Dynarec.Value address, Dynarec.Value value)
            {
                Dynarec.Value wideAddress = Unary(Dynarec.IrOp.ZeroExtend, address, Dynarec.DataType.I64);
                Dynarec.Value ready = Load(Z80InstructionCompilationConstants.Word.WindowReady);
                BeginIf(ready);
                _b.Effect(Dynarec.IrOp.StoreMemory, wideAddress, Byte(value), Dynarec.Value.None,
                    immediate: (ulong)EffectExit(false), high: (ulong)EffectExit(true),
                    auxiliary: _b.AddMemoryAccess(new(Z80InstructionCompilationConstants.DataWriteSpace,
                        sizeof(byte), sizeof(byte), false, false, -1, Z80InstructionCompilationConstants.WriteDataHelper)));
                EndIf();
                BeginIf(NotBool(ready));
                Call(Z80InstructionCompilationConstants.WriteDataHelper, [wideAddress, Byte(value)]);
                EndIf();
            }
            private Dynarec.Value Input(Dynarec.Value port) => CallValue(Z80InstructionCompilationConstants.InputHelper, [port]);
            private void Output(Dynarec.Value port, Dynarec.Value value) => Call(Z80InstructionCompilationConstants.OutputHelper, [port, Byte(value)]);
            private Dynarec.Value AdvanceCode(uint bytes)
            {
                if (_instructionBlock)
                {
                    uint current = _captureAddress;
                    _captureAddress = (current + bytes) & Z80InstructionCompilationConstants.WordMask;
                    Store(Z80InstructionCompilationConstants.Word.Pc, Const(_captureAddress));
                    return Const(current);
                }

                Dynarec.Value address = Load(Z80InstructionCompilationConstants.Word.Pc);
                PairWord(Z80InstructionCompilationConstants.Word.Pc, Add(address, Const(bytes)));
                return address;
            }

            private Dynarec.Value Argument()
                => ReadSpace(Z80InstructionCompilationConstants.CodeReadSpace, AdvanceCode(sizeof(byte)));

            private Dynarec.Value ArgumentWord()
            {
                Dynarec.Value address = AdvanceCode(sizeof(ushort));
                Dynarec.Value low = ReadSpace(Z80InstructionCompilationConstants.CodeReadSpace, address);
                Dynarec.Value high = ReadSpace(Z80InstructionCompilationConstants.CodeReadSpace, Word(Add(address, Const(1))));
                return Or(low, Shl(high, Z80InstructionCompilationConstants.ByteBits));
            }
            private Dynarec.Value FetchOpcode()
            {
                Dynarec.Value opcode = Argument();
                Store(Z80InstructionCompilationConstants.Word.LastFetch, opcode);
                return opcode;
            }
            private void Refresh() => Store(Z80InstructionCompilationConstants.Word.R, Byte(Add(Load(Z80InstructionCompilationConstants.Word.R), Const(1))));
            private uint InstructionCost(int table, int opcode)
            {
                int[] clocks = table switch
                {
                    0 => _translationCpu.cc_op,
                    1 => _translationCpu.cc_cb,
                    2 => _translationCpu.cc_ed,
                    3 => _translationCpu.cc_xy,
                    4 => _translationCpu.cc_xycb,
                    Z80InstructionCompilationConstants.ExtraTable => _translationCpu.cc_ex,
                    _ => throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError)
                };
                ulong ratio = _key.Variant >> Z80InstructionCompilationConstants.CycleRatioShift;
                int shift = (int)(_key.Variant & Z80InstructionCompilationConstants.CycleShiftMask);
                return unchecked((uint)((uint)clocks[opcode] * ratio >> shift));
            }
            private void Charge(int table, int opcode, Dynarec.Value? enabled = null)
            {
                uint cost = InstructionCost(table, opcode);
                if (cost == 0) return;
                Dynarec.Value increment = enabled is { } condition
                    ? Choose(NonZero(condition), Const(cost), Const(0)) : Const(cost);
                Store(Z80InstructionCompilationConstants.Word.Cycles,
                    Add(Load(Z80InstructionCompilationConstants.Word.Cycles), increment));
            }
            private void Extra(int opcode, Dynarec.Value? enabled = null) => Charge(Z80InstructionCompilationConstants.ExtraTable, opcode, enabled);
            private void Finish()
            {
#if RML_DYNAREC_COUNTERS
                IncrementCounter(Z80InstructionCompilationConstants.NativeInstructionsOffset);
#endif
                Store(
                    Z80InstructionCompilationConstants.Word.Continuation,
                    Const((uint)
                        Z80InstructionCompilationConstants.Stage.Boundary));

                _b.Effect(
                    Dynarec.IrOp.StoreState,
                    _b.Constant(
                        Dynarec.DataType.I64,
                        (ulong)
                            Z80InstructionCompilationConstants.Stage.Boundary),
                    Dynarec.Value.None,
                    Dynarec.Value.None,
                    auxiliary: Field(
                        Z80InstructionCompilationConstants.ModeOffset));

            }
            private void Acquire(Z80InstructionCompilationConstants.Page page, bool refresh, bool opcodeFetch = true)
            {
                byte expected = 0;
                bool captured = _instructionBlock && TryCaptureOpcode(out expected);
                if (refresh) Refresh();
                Dynarec.Value opcode = opcodeFetch ? FetchOpcode() : Argument();
                Store(Z80InstructionCompilationConstants.Word.OpcodePage, Const((uint)page));
                Store(Z80InstructionCompilationConstants.Word.Opcode, opcode);
                Store(Z80InstructionCompilationConstants.Word.Continuation, Const((uint)Z80InstructionCompilationConstants.Stage.Execute));
                if (_instructionBlock)
                {
                    _capturedOpcode = expected;
                    _capturedPage = page;
                    _captureAvailable = captured;
                    _captureIndexedBits = false;
                    if (captured)
                        _effectLocation = new(_captureAddress,
                            (uint)Z80InstructionCompilationConstants.Stage.Execute |
                            ((ulong)page << Z80InstructionCompilationConstants.PageKeyShift) |
                            ((ulong)expected << Z80InstructionCompilationConstants.OpcodeKeyShift),
                            _key.Variant, 0);
                    if (captured)
                        Guard(NotBool(Equal(opcode, Const(expected))), Dynarec.ExitReason.None);
                }
            }
            private int Destination(bool committed = true)
            {
                Dynarec.Value stage = Load(Z80InstructionCompilationConstants.Word.Continuation);
                Dynarec.Value mode = Choose(Equal(stage, Const((uint)Z80InstructionCompilationConstants.Stage.Boundary)), Const(0),
                    Or(stage, Or(Shl(Load(Z80InstructionCompilationConstants.Word.OpcodePage), Z80InstructionCompilationConstants.PageKeyShift), Shl(Load(Z80InstructionCompilationConstants.Word.Opcode), Z80InstructionCompilationConstants.OpcodeKeyShift))));
                return _b.AddExit(new(0, 0, _key.Variant, 0), [], committed,
                [
                    new(Dynarec.LocationField.Pc, Unary(Dynarec.IrOp.ZeroExtend,
                        Load(Z80InstructionCompilationConstants.Word.Pc), Dynarec.DataType.I64)),
                    new(Dynarec.LocationField.Mode, Unary(Dynarec.IrOp.ZeroExtend, mode, Dynarec.DataType.I64)),
                    new(Dynarec.LocationField.Variant,
                        _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64,
                            auxiliary: Field(Z80InstructionCompilationConstants.VariantOffset)))
                ]);
            }
            private void ChargeContinuation() => _b.Effect(Dynarec.IrOp.ChargeCycles,
                Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None,
                immediate: Z80InstructionCompilationConstants.ContinuationBudget);
            private void Guard(Dynarec.Value condition, Dynarec.ExitReason reason)
            {
                int next = _b.CreateBlock();
                int leave = reason switch
                {
                    Dynarec.ExitReason.Stop => _stopBlock ??= _b.CreateBlock(),
                    Dynarec.ExitReason.None => _dispatchBlock ??= _b.CreateBlock(),
                    _ => throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError)
                };
                _b.Branch(condition, leave, next);
                _b.SelectBlock(next);
            }

            private Dynarec.IrRegion FinishRegion(Dynarec.TranslationLocation? tail = null)
            {
                // Toutes les branches ont publié le PC et la phase courante dans
                // l’état de la puce. Les relire seulement sur la sortie empruntée.
                if (tail is { } location)
                {
                    ChargeContinuation();
                    _b.Exit(Dynarec.ExitReason.None, _b.AddExit(location, [], true));
                }
                else if (_dispatchBlock is int target) _b.Jump(target);
                else ExitTo(Dynarec.ExitReason.None);

                if (_dispatchBlock is int dispatch)
                {
                    _b.SelectBlock(dispatch);
                    ExitTo(Dynarec.ExitReason.None);
                }
                if (_stopBlock is int stop)
                {
                    _b.SelectBlock(stop);
                    ExitTo(Dynarec.ExitReason.Stop);
                }
                return _b.Finish(_entry);

                void ExitTo(Dynarec.ExitReason reason)
                {
                    ChargeContinuation();
                    _b.Exit(reason, Destination());
                }
            }

            private void LinkJump(uint target, int entry)
            {
                // Le PC effectif tient compte de la condition et des opérandes relus.
                // L'entrée locale revérifie le budget, les interruptions et le code.
                int linked = _b.CreateBlock(), other = _b.CreateBlock();
                _b.Branch(Equal(PairWord(Z80InstructionCompilationConstants.Word.Pc), Const(target)), linked, other);
                _b.SelectBlock(linked);
                ChargeContinuation();
                _b.Jump(entry);
                _b.SelectBlock(other);
            }

            private void Taken(Dynarec.Value condition)
            {
                if (_instructionBlock)
                {
                    BeginIf(condition);
                    EmitConditionalTaken();
                    EndIf();
                    return;
                }
                Store(Z80InstructionCompilationConstants.Word.Continuation, Choose(condition, Const((uint)Z80InstructionCompilationConstants.Stage.Conditional), Load(Z80InstructionCompilationConstants.Word.Continuation)));
                Guard(condition, Dynarec.ExitReason.None);
            }
            private void Exchange(Z80InstructionCompilationConstants.Word a, Z80InstructionCompilationConstants.Word b)
            {
                Dynarec.Value first = Load(a);
                Dynarec.Value second = Load(b);
                Store(a, second);
                Store(b, first);
            }
            private Dynarec.Value ReadWordValue(Dynarec.Value address)
            {
                Dynarec.Value low = Read(address);
                Dynarec.Value high = Read(Word(Add(address, Const(1))));
                return Or(low, Shl(high, Z80InstructionCompilationConstants.ByteBits));
            }
            private void ReadPair(Dynarec.Value address, Z80InstructionCompilationConstants.Word pair)
            {
                Low(pair, Read(address));
                High(pair, Read(Word(Add(address, Const(1)))));
            }
            private void WritePair(Dynarec.Value address, Z80InstructionCompilationConstants.Word pair)
            {
                Write(address, Low(pair));
                Write(Word(Add(address, Const(1))), High(pair));
            }
            private void Push(Z80InstructionCompilationConstants.Word pair)
            {
                PairWord(Z80InstructionCompilationConstants.Word.Sp, Sub(PairWord(Z80InstructionCompilationConstants.Word.Sp), Const(sizeof(ushort))));
                WritePair(Load(Z80InstructionCompilationConstants.Word.Sp), pair);
            }
            private void Pop(Z80InstructionCompilationConstants.Word pair)
            {
                ReadPair(Load(Z80InstructionCompilationConstants.Word.Sp), pair);
                PairWord(Z80InstructionCompilationConstants.Word.Sp, Add(PairWord(Z80InstructionCompilationConstants.Word.Sp), Const(sizeof(ushort))));
            }
            private void ExchangeStack(Z80InstructionCompilationConstants.Word pair)
            {
                Dynarec.Value temporary = ReadWordValue(Load(Z80InstructionCompilationConstants.Word.Sp));
                WritePair(Load(Z80InstructionCompilationConstants.Word.Sp), pair);
                Store(pair, temporary);
                PairWord(Z80InstructionCompilationConstants.Word.Wz, Load(pair));
            }
            private void IndexedAddress(Z80InstructionCompilationConstants.Word pair)
            {
                Dynarec.Value basis = PairWord(pair);
                Dynarec.Value offset = SignedByte(Argument());
                Dynarec.Value address = Word(Add(basis, offset));
                Store(Z80InstructionCompilationConstants.Word.EffectiveAddress, address);
                PairWord(Z80InstructionCompilationConstants.Word.Wz, address);
            }
            private static Z80InstructionCompilationConstants.Word BytePair(int register, Z80InstructionCompilationConstants.Word hl = Z80InstructionCompilationConstants.Word.Hl) => register switch
            {
                0 or 1 => Z80InstructionCompilationConstants.Word.Bc,
                2 or 3 => Z80InstructionCompilationConstants.Word.De,
                4 or 5 => hl,
                7 => Z80InstructionCompilationConstants.Word.Af,
                _ => throw new ArgumentOutOfRangeException(nameof(register))
            };
            private Dynarec.Value Register(int register, Z80InstructionCompilationConstants.Word hl = Z80InstructionCompilationConstants.Word.Hl)
            {
                if (register == 6) return Read(PairWord(Z80InstructionCompilationConstants.Word.Hl));
                Z80InstructionCompilationConstants.Word pair = BytePair(register, hl);
                return register == 7 || (register & 1) == 0 ? High(pair) : Low(pair);
            }
            private void Register(int register, Dynarec.Value value, Z80InstructionCompilationConstants.Word hl = Z80InstructionCompilationConstants.Word.Hl)
            {
                if (register == 6) { Write(PairWord(Z80InstructionCompilationConstants.Word.Hl), value); return; }
                Z80InstructionCompilationConstants.Word pair = BytePair(register, hl);
                if (register == 7 || (register & 1) == 0) High(pair, value);
                else Low(pair, value);
            }
            private Dynarec.Value Apply(Z80CompilationArithmetic.Result result)
            {
                F(result.Flags);
                return result.Value;
            }
            private void Alu(int operation, Dynarec.Value operand)
            {
                Dynarec.Value result;
                if (operation <= 3 || operation == 7)
                    result = Apply(Z80CompilationArithmetic.Arithmetic(_b, FlagsAccess, A(), operand, F(),
                        operation is 2 or 3 or 7, operation is 1 or 3, operation == 7));
                else result = Apply(Z80CompilationArithmetic.Logic(_b, FlagsAccess, operation, A(), operand));
                if (operation != 7) A(result);
            }
        }
    }
}
