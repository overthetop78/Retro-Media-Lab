using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed partial class PortableEmitter
        {
            private void ReadIo(int? kind)
            {
                Dynarec.Value address = State(nameof(PortableContext.IoAddr));
                Dynarec.Value inside = B(Dynarec.IrOp.LessUnsigned, address, State(nameof(PortableContext.RamWords)));
                Dynarec.Value pending = State(nameof(PortableContext.NeedRead));
                BeginIf(inside);
                Dynarec.Value data = Read(PortableSpace.Ram, address, word: true);
                Dynarec.Value value = kind switch
                {
                    2 => Shl(data, 8),
                    1 => UnpackSample(data),
                    _ => Choose(Eq(pending, U(2)), Shl(data, 8), UnpackSample(data))
                };
                State(nameof(PortableContext.MrdValue), value);
                EndIf();
                BeginIf(Eq(inside, U(0)));
                Dynarec.Value missing = kind switch
                {
                    2 => U(0),
                    1 => U((uint)FloatToInt(0)),
                    _ => Choose(Eq(pending, U(2)), U(0), U((uint)FloatToInt(0)))
                };
                State(nameof(PortableContext.MrdValue), missing);
                EndIf();
                State(nameof(PortableContext.NeedRead), U(0));
            }

            private void WriteIo(int? pending)
            {
                if (pending == 0) return;
                bool conditional = !pending.HasValue;
                if (conditional) BeginIf(NotZero(State(nameof(PortableContext.NeedWrite))));
                Dynarec.Value address = State(nameof(PortableContext.IoAddr));
                Dynarec.Value inside = B(Dynarec.IrOp.LessUnsigned, address, State(nameof(PortableContext.RamWords)));
                BeginIf(inside);
                Write(PortableSpace.Ram, address, State(nameof(PortableContext.WriteData)), word: true);
                EndIf();
                State(nameof(PortableContext.NeedWrite), U(0));
                if (conditional) EndIf();
            }

            private void PendingIo(int? read, int? write)
            {
                if (read.HasValue)
                {
                    if (read.Value != 0) ReadIo(read);
                    else WriteIo(write);
                    return;
                }
                Dynarec.Value pending = NotZero(State(nameof(PortableContext.NeedRead)));
                BeginIf(pending);
                ReadIo(null);
                EndIf();
                BeginIf(Eq(pending, U(0)));
                WriteIo(write);
                EndIf();
            }

            private void Emit(in Instruction op, int? readPending, int? writePending)
            {
                Dynarec.Value mdec = State(nameof(PortableContext.MdecCt));
                if (op.Ira < 0x20)
                    State(nameof(PortableContext.Inputs), Read(PortableSpace.Mems, U(op.Ira)));
                else if (op.Ira < 0x30)
                    State(nameof(PortableContext.Inputs), Shl(Read(PortableSpace.Mixs, U((uint)op.Ira & 15)), 4));
                else if (op.Ira < 0x32)
                    State(nameof(PortableContext.Inputs), Shl(Read(PortableSpace.Exts, U((uint)op.Ira & 1), word: true, signed: true), 8));
                Dynarec.Value inputs = Sign(State(nameof(PortableContext.Inputs)), 24);
                Dynarec.Value y = op.Ysel switch
                {
                    0 => State(nameof(PortableContext.FrcReg)),
                    1 => Read(PortableSpace.Coef, U(op.Coef), word: true),
                    2 => And(Sar(State(nameof(PortableContext.YReg)), 11), 0x1FFF),
                    _ => And(Sar(State(nameof(PortableContext.YReg)), 4), 0xFFF)
                };
                if (op.Yrl != 0) State(nameof(PortableContext.YReg), And(inputs, 0xFFFFFF));
                Dynarec.Value oldShift = State(nameof(PortableContext.Shifted));
                Dynarec.Value shifter = Sign(oldShift, 26);
                if (((op.Shift & 1) ^ (op.Shift >> 1)) != 0) shifter = Shl(shifter, 1);
                if (op.Shift < 2) shifter = Clamp24(shifter);
                shifter = And(shifter, 0xFFFFFF);
                if (op.Frcl != 0)
                    State(nameof(PortableContext.FrcReg), Word(op.Shift == 3 ? And(shifter, 0xFFF) : Shr(shifter, 11)));
                Dynarec.Value tempAddress = And(Add(U(op.Tra), mdec), 0x7F);
                bool needsTemp = op.Xsel == 0 || op.Zero == 0 && op.Bsel == 0;
                Dynarec.Value temp = needsTemp ? Sign(Read(PortableSpace.Temp, tempAddress), 24) : U(0);
                Dynarec.Value x = op.Xsel != 0 ? inputs : temp;
                Dynarec.Value wideX = Unary(Dynarec.IrOp.SignExtend, x, Dynarec.DataType.I64);
                Dynarec.Value wideY = Unary(Dynarec.IrOp.SignExtend, Sign(y, 13), Dynarec.DataType.I64);
                Dynarec.Value product = Binary(Dynarec.IrOp.Multiply, wideX, wideY, Dynarec.DataType.I64);
                product = Binary(Dynarec.IrOp.ShiftArithmetic, product, Wide(12UL), Dynarec.DataType.I64);
                Dynarec.Value lowProduct = Unary(Dynarec.IrOp.Truncate, product, Dynarec.DataType.I32);
                Dynarec.Value addend = op.Bsel != 0 ? oldShift : temp;
                if (op.Negb != 0) addend = Unary(Dynarec.IrOp.Negate, addend, Dynarec.DataType.I32);
                if (op.Zero != 0) addend = U(0);
                State(nameof(PortableContext.Shifted), And(Add(lowProduct, addend), 0x3FFFFFF));
                if (op.Ewt != 0)
                    Write(PortableSpace.Effects, U(op.Ewa), Shr(shifter, 8), word: true);
                if (op.Twt != 0)
                    Write(PortableSpace.Temp, And(Add(U(op.Twa), mdec), 0x7F), shifter);
                if (op.Iwt != 0)
                    Write(PortableSpace.Mems, U(op.Iwa), State(nameof(PortableContext.MrdValue)));
                PendingIo(readPending, writePending);
                Dynarec.Value address = Word(Add(Read(PortableSpace.Madrs, U(op.Masa), word: true), U(op.Nxadr)));
                if (op.Adreb != 0)
                    address = Word(Add(address, Sign(State(nameof(PortableContext.AdrsReg)), 12)));
                if (op.Table == 0)
                {
                    address = Word(Add(address, mdec));
                    address = B(Dynarec.IrOp.And, address, Word(State(nameof(PortableContext.RingMask))));
                }
                State(nameof(PortableContext.IoAddr), And(Add(address, State(nameof(PortableContext.RingBase))), 0x7FFFF));
                if (op.Mrd != 0) State(nameof(PortableContext.NeedRead), U((uint)(1 + op.Nofl)));
                if (op.Mwt != 0)
                {
                    State(nameof(PortableContext.NeedWrite), U(1));
                    State(nameof(PortableContext.WriteData), Word(op.Nofl != 0 ? Shr(shifter, 8) : PackSample(shifter)));
                }
                if (op.Adrl != 0)
                    State(nameof(PortableContext.AdrsReg), Word(op.Shift == 3 ? Shr(shifter, 12) : And(Sar(inputs, 16), 0xFFF)));
            }

            internal Dynarec.IrRegion Compile(ReadOnlySpan<Instruction> program, ReadOnlySpan<byte> snapshot)
            {
                if (program.Length != ProgramStepCount || snapshot.Length != ProgramStepCount * sizeof(ulong))
                    throw new InvalidOperationException();
                _builder.AddDependency(new((ulong)PortableSpace.Program, 0, (ulong)snapshot.Length, _generation));
                _builder.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None,
                    Dynarec.Value.None, Dynarec.Value.None,
                    immediate: ProgramStepCount, auxiliary: Snapshot(false));
                int? pendingRead = null;
                int? pendingWrite = null;
                for (int step = 0; step < program.Length; step++)
                {
                    _step = step;
                    ref readonly Instruction instruction = ref program[step];
                    Emit(in instruction, pendingRead, pendingWrite);
                    if (pendingRead == 0) pendingWrite = 0;
                    pendingRead = instruction.Mrd != 0 ? 1 + instruction.Nofl : 0;
                    if (instruction.Mwt != 0) pendingWrite = 1;
                }
                _builder.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None,
                    Dynarec.Value.None, Dynarec.Value.None, immediate: ProgramStepCount);
                _step = ProgramStepCount;
                _builder.Exit(Dynarec.ExitReason.Stop, Snapshot(true));
                return _builder.Finish(_entry);
            }
        }
    }
}