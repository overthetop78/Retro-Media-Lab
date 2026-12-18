using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed partial class PortableEmitter
        {
            private void ReadIo(int? kind)
            {
                J.Value address = State(nameof(PortableContext.IoAddr));
                J.Value inside = B(J.IrOp.LessUnsigned, address, State(nameof(PortableContext.RamWords)));
                J.Value pending = State(nameof(PortableContext.NeedRead));
                _b.BeginIf(inside);
                J.Value data = Read(PortableSpace.Ram, address, word: true);
                J.Value value = kind switch
                {
                    2 => Shl(data, 8),
                    1 => UnpackSample(data),
                    _ => _b.Choose(Eq(pending, U(2)), Shl(data, 8), UnpackSample(data))
                };
                State(nameof(PortableContext.MrdValue), value);
                _b.EndIf();
                _b.BeginIf(Eq(inside, U(0)));
                State(nameof(PortableContext.MrdValue), U(0));
                _b.EndIf();
                State(nameof(PortableContext.NeedRead), U(0));
            }

            private void WriteIo(int? pending)
            {
                if (pending == 0) return;
                bool conditional = !pending.HasValue;
                if (conditional) _b.BeginIf(NotZero(State(nameof(PortableContext.NeedWrite))));
                J.Value address = State(nameof(PortableContext.IoAddr));
                J.Value inside = B(J.IrOp.LessUnsigned, address, State(nameof(PortableContext.RamWords)));
                _b.BeginIf(inside);
                Write(PortableSpace.Ram, address, State(nameof(PortableContext.WriteData)), word: true);
                _b.EndIf();
                State(nameof(PortableContext.NeedWrite), U(0));
                if (conditional) _b.EndIf();
            }

            private void PendingIo(int? read, int? write)
            {
                if (read.HasValue)
                {
                    if (read.Value != 0) ReadIo(read);
                    else WriteIo(write);
                    return;
                }
                J.Value pending = NotZero(State(nameof(PortableContext.NeedRead)));
                _b.BeginIf(pending);
                ReadIo(null);
                _b.EndIf();
                _b.BeginIf(Eq(pending, U(0)));
                WriteIo(write);
                _b.EndIf();
            }

            private void Emit(in Instruction op, int? readPending, int? writePending)
            {
                J.Value mdec = State(nameof(PortableContext.MdecCt));
                if (op.Ira < 0x20)
                    State(nameof(PortableContext.Inputs), Read(PortableSpace.Mems, U(op.Ira)));
                else if (op.Ira < 0x30)
                    State(nameof(PortableContext.Inputs), Shl(Read(PortableSpace.Mixs, U((uint)op.Ira & 15)), 4));
                else if (op.Ira < 0x32)
                    State(nameof(PortableContext.Inputs), Shl(Read(PortableSpace.Exts, U((uint)op.Ira & 1), word: true, signed: true), 8));
                J.Value inputs = Sign(State(nameof(PortableContext.Inputs)), 24);
                J.Value y = op.Ysel switch
                {
                    0 => State(nameof(PortableContext.FrcReg)),
                    1 => Read(PortableSpace.Coef, U(op.Coef), word: true),
                    2 => And(Sar(State(nameof(PortableContext.YReg)), 11), 0x1FFF),
                    _ => And(Sar(State(nameof(PortableContext.YReg)), 4), 0xFFF)
                };
                if (op.Yrl != 0) State(nameof(PortableContext.YReg), And(inputs, 0xFFFFFF));
                J.Value oldShift = State(nameof(PortableContext.Shifted));
                J.Value shifter = Sign(oldShift, 26);
                if (((op.Shift & 1) ^ (op.Shift >> 1)) != 0) shifter = Shl(shifter, 1);
                if (op.Shift < 2) shifter = Clamp24(shifter);
                shifter = And(shifter, 0xFFFFFF);
                if (op.Frcl != 0)
                    State(nameof(PortableContext.FrcReg), Word(op.Shift == 3 ? And(shifter, 0xFFF) : Shr(shifter, 11)));
                J.Value tempAddress = And(Add(U(op.Tra), mdec), 0x7F);
                bool needsTemp = op.Xsel == 0 || op.Zero == 0 && op.Bsel == 0;
                J.Value temp = needsTemp ? Sign(Read(PortableSpace.Temp, tempAddress), 24) : U(0);
                J.Value x = op.Xsel != 0 ? inputs : temp;
                J.Value wideX = _b.Unary(J.IrOp.SignExtend, x, J.IrType.I64);
                J.Value wideY = _b.Unary(J.IrOp.SignExtend, Sign(y, 13), J.IrType.I64);
                J.Value product = _b.Binary(J.IrOp.Multiply, wideX, wideY, J.IrType.I64);
                product = _b.Binary(J.IrOp.ShiftArithmetic, product, _b.Constant(12UL), J.IrType.I64);
                J.Value lowProduct = _b.Unary(J.IrOp.Truncate, product, J.IrType.I32);
                J.Value addend = op.Bsel != 0 ? oldShift : temp;
                if (op.Negb != 0) addend = _b.Unary(J.IrOp.Negate, addend, J.IrType.I32);
                if (op.Zero != 0) addend = U(0);
                State(nameof(PortableContext.Shifted), And(Add(lowProduct, addend), 0x3FFFFFF));
                if (op.Ewt != 0)
                    Write(PortableSpace.Effects, U(op.Ewa), Shr(shifter, 8), word: true);
                if (op.Twt != 0)
                    Write(PortableSpace.Temp, And(Add(U(op.Twa), mdec), 0x7F), shifter);
                if (op.Iwt != 0)
                    Write(PortableSpace.Mems, U(op.Iwa), State(nameof(PortableContext.MrdValue)));
                PendingIo(readPending, writePending);
                J.Value address = Word(Add(Read(PortableSpace.Madrs, U(op.Masa), word: true), U(op.Nxadr)));
                if (op.Adreb != 0)
                    address = Word(Add(address, Sign(State(nameof(PortableContext.AdrsReg)), 12)));
                if (op.Table == 0)
                {
                    address = Word(Add(address, mdec));
                    address = B(J.IrOp.And, address, Word(State(nameof(PortableContext.RingMask))));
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

            internal J.IrBlock Compile(ReadOnlySpan<Instruction> program, ReadOnlySpan<byte> snapshot)
            {
                if (program.Length != PortableProgramSteps || snapshot.Length != PortableProgramSteps * sizeof(ulong))
                    throw new InvalidOperationException(PortableStateError);
                int? pendingRead = null;
                int? pendingWrite = null;
                for (int step = 0; step < program.Length; step++)
                {
                    _b.Checkpoint((ulong)step, (uint)step);
                    ref readonly Instruction instruction = ref program[step];
                    Emit(in instruction, pendingRead, pendingWrite);
                    if (pendingRead == 0) pendingWrite = 0;
                    pendingRead = instruction.Mrd != 0 ? 1 + instruction.Nofl : 0;
                    if (instruction.Mwt != 0) pendingWrite = 1;
                }
                var destination = new J.Destination(_b.Constant((ulong)PortableProgramSteps), _b.Constant(0UL), _b.Constant(0UL));
                var terminal = new J.Terminal(U(1), destination, destination, PortableProgramSteps, J.Exit.Stopped);
                J.Dependency[] dependencies = [new((ulong)PortableSpace.Program, 0, (ulong)snapshot.Length)];
                return _b.Finish(terminal, snapshot, dependencies);
            }
        }
    }
}
