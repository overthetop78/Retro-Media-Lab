# BBC Micro Model A — corrections

Campagne `MultiThread` ; commit `f933fe0268`. La compilation Debug du 21 décembre 2026 échoue avant le lancement de la machine. Les corrections ci-dessous sont maintenant appliquées sur instruction utilisateur ; la nouvelle compilation suit le commit demandé.

## 1. Pourquoi le helper arithmétique 6502 ne compile-t-il pas ?

Douze erreurs CS0426 : ses signatures utilisent encore `Dynarec.Builder`, absent de l’API actuelle. Le constructeur de régions existant est `Dynarec.RegionBuilder`. Adapter les signatures du helper dans la puce ; ne pas créer un alias ou une classe de compatibilité dans le moteur commun.

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Arithmetic.cs`.

### Code actuel

```csharp
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private static class NativeArithmetic
    {
        internal readonly record struct Result(Dynarec.Value Value, Dynarec.Value Status);

        private static Dynarec.Value Op(Dynarec.Builder b, Dynarec.IrOp op, Dynarec.Value left, Dynarec.Value right)
            => b.Binary(op, left, right, Dynarec.DataType.I32);
        private static Dynarec.Value Add(Dynarec.Builder b, Dynarec.Value left, Dynarec.Value right)
            => Op(b, Dynarec.IrOp.Add, left, right);
        private static Dynarec.Value Sub(Dynarec.Builder b, Dynarec.Value left, Dynarec.Value right)
            => Op(b, Dynarec.IrOp.Subtract, left, right);
        private static Dynarec.Value And(Dynarec.Builder b, Dynarec.Value value, uint mask)
            => Op(b, Dynarec.IrOp.And, value, b.Constant(mask));
        private static Dynarec.Value InvertBool(Dynarec.Builder b, Dynarec.Value value)
            => Op(b, Dynarec.IrOp.Xor, value, b.Constant(1u));
        private static Dynarec.Value NonZero(Dynarec.Builder b, Dynarec.Value value)
            => InvertBool(b, Op(b, Dynarec.IrOp.Equal, value, b.Constant(0u)));
        private static Dynarec.Value NegativeValue(Dynarec.Builder b, Dynarec.Value value)
            => Op(b, Dynarec.IrOp.LessSigned, value, b.Constant(0u));

        internal static Dynarec.Value Nz(Dynarec.Builder b, Dynarec.Value status, Dynarec.Value value)
        {
            Dynarec.Value octet = And(b, value, Cpu6502CompilationConstants.ByteMask);
            Dynarec.Value zero = b.Choose(Op(b, Dynarec.IrOp.Equal, octet, b.Constant(0u)),
                b.Constant((uint)Zero), b.Constant(0u));
            return Op(b, Dynarec.IrOp.Or,
                Op(b, Dynarec.IrOp.Or, And(b, status, unchecked((uint)~(Zero | Negative))),
                    And(b, octet, Negative)), zero);
        }

        private static Dynarec.Value Flags(Dynarec.Builder b, Dynarec.Value status,
            Dynarec.Value nzValue, Dynarec.Value carry, Dynarec.Value overflow)
        {
            Dynarec.Value clean = And(b, status, unchecked((uint)~(Carry | Overflow)));
            clean = Op(b, Dynarec.IrOp.Or, clean,
                b.Choose(carry, b.Constant((uint)Carry), b.Constant(0u)));
            clean = Op(b, Dynarec.IrOp.Or, clean,
                b.Choose(overflow, b.Constant((uint)Overflow), b.Constant(0u)));
            return Nz(b, clean, nzValue);
        }

        internal static Result Adc(Dynarec.Builder b, Dynarec.Value accumulator,
            Dynarec.Value operand, Dynarec.Value status, bool decimalMode, bool cmos)
        {
            Dynarec.Value carryIn = And(b, status, Carry);
            Dynarec.Value binary = Add(b, Add(b, accumulator, operand), carryIn);
            Dynarec.Value intermediate = binary;
            if (decimalMode)
            {
                Dynarec.Value low = Add(b, Add(b, And(b, accumulator, Cpu6502CompilationConstants.NibbleMask),
                    And(b, operand, Cpu6502CompilationConstants.NibbleMask)), carryIn);
                low = b.Choose(Op(b, Dynarec.IrOp.LessUnsigned,
                    b.Constant(Cpu6502CompilationConstants.DecimalDigitMaximum), low),
                    Add(b, low, b.Constant(Cpu6502CompilationConstants.DecimalLowCorrection)), low);
                Dynarec.Value lowCarry = b.Choose(Op(b, Dynarec.IrOp.LessUnsigned,
                    b.Constant(Cpu6502CompilationConstants.NibbleMask), low), b.Constant(Cpu6502CompilationConstants.DecimalLowCarry), b.Constant(0u));
                intermediate = Add(b, Add(b, And(b, accumulator, Cpu6502CompilationConstants.UpperNibbleMask),
                    And(b, operand, Cpu6502CompilationConstants.UpperNibbleMask)), Add(b, And(b, low, Cpu6502CompilationConstants.NibbleMask), lowCarry));
            }
            Dynarec.Value signs = b.Unary(Dynarec.IrOp.Not,
                Op(b, Dynarec.IrOp.Xor, accumulator, operand), Dynarec.DataType.I32);
            Dynarec.Value overflow = NonZero(b, And(b, Op(b, Dynarec.IrOp.And, signs,
                Op(b, Dynarec.IrOp.Xor, accumulator, intermediate)), Negative));
            Dynarec.Value corrected = intermediate;
            if (decimalMode)
                corrected = b.Choose(InvertBool(b, Op(b, Dynarec.IrOp.LessUnsigned,
                    intermediate, b.Constant(Cpu6502CompilationConstants.DecimalHighThreshold))),
                    Add(b, intermediate, b.Constant(Cpu6502CompilationConstants.DecimalHighCorrection)), intermediate);
            Dynarec.Value carryOut = Op(b, Dynarec.IrOp.LessUnsigned, b.Constant(Cpu6502CompilationConstants.ByteMask), corrected);
            Dynarec.Value nz = decimalMode && !cmos ? intermediate : corrected;
            Dynarec.Value resultStatus = Flags(b, status, nz, carryOut, overflow);
            if (decimalMode && !cmos)
            {
                // NMOS : Z suit le résultat binaire, N le résultat avant correction haute.
                Dynarec.Value binaryZero = b.Choose(Op(b, Dynarec.IrOp.Equal,
                    And(b, binary, Cpu6502CompilationConstants.ByteMask), b.Constant(0u)),
                    b.Constant((uint)Zero), b.Constant(0u));
                resultStatus = Op(b, Dynarec.IrOp.Or,
                    And(b, resultStatus, unchecked((uint)~Zero)), binaryZero);
            }
            return new(And(b, corrected, Cpu6502CompilationConstants.ByteMask), resultStatus);
        }

        internal static Result Sbc(Dynarec.Builder b, Dynarec.Value accumulator,
            Dynarec.Value operand, Dynarec.Value status, bool decimalMode, bool cmos)
        {
            Dynarec.Value borrow = InvertBool(b, And(b, status, Carry));
            Dynarec.Value binary = Sub(b, Sub(b, accumulator, operand), borrow);
            Dynarec.Value overflow = NonZero(b, And(b,
                Op(b, Dynarec.IrOp.And, Op(b, Dynarec.IrOp.Xor, accumulator, operand),
                    Op(b, Dynarec.IrOp.Xor, accumulator, binary)), Negative));
            Dynarec.Value carry = InvertBool(b, NegativeValue(b, binary));
            Dynarec.Value corrected = binary;
            if (decimalMode)
            {
                Dynarec.Value low = Sub(b, Sub(b, And(b, accumulator, Cpu6502CompilationConstants.NibbleMask),
                    And(b, operand, Cpu6502CompilationConstants.NibbleMask)), borrow);
                Dynarec.Value lowBorrow = NegativeValue(b, low);
                if (cmos)
                {
                    corrected = b.Choose(NegativeValue(b, corrected),
                        Sub(b, corrected, b.Constant(Cpu6502CompilationConstants.DecimalHighCorrection)), corrected);
                    corrected = b.Choose(lowBorrow,
                        Sub(b, corrected, b.Constant(Cpu6502CompilationConstants.DecimalLowCorrection)), corrected);
                }
                else
                {
                    Dynarec.Value high = Sub(b,
                        Op(b, Dynarec.IrOp.ShiftRight, accumulator, b.Constant((uint)Cpu6502CompilationConstants.NibbleBits)),
                        Op(b, Dynarec.IrOp.ShiftRight, operand, b.Constant((uint)Cpu6502CompilationConstants.NibbleBits)));
                    low = b.Choose(lowBorrow,
                        Sub(b, low, b.Constant(Cpu6502CompilationConstants.DecimalLowCorrection)), low);
                    high = Sub(b, high, lowBorrow);
                    high = b.Choose(NegativeValue(b, high),
                        Sub(b, high, b.Constant(Cpu6502CompilationConstants.DecimalLowCorrection)), high);
                    corrected = Op(b, Dynarec.IrOp.Or,
                        Op(b, Dynarec.IrOp.ShiftLeft, high, b.Constant((uint)Cpu6502CompilationConstants.NibbleBits)),
                        And(b, low, Cpu6502CompilationConstants.NibbleMask));
                }
            }
            Dynarec.Value nz = decimalMode && cmos ? corrected : binary;
            return new(And(b, corrected, Cpu6502CompilationConstants.ByteMask), Flags(b, status, nz, carry, overflow));
        }

        internal static Dynarec.Value Compare(Dynarec.Builder b, Dynarec.Value left,
            Dynarec.Value right, Dynarec.Value status)
        {
            Dynarec.Value carry = InvertBool(b, Op(b, Dynarec.IrOp.LessUnsigned, left, right));
            Dynarec.Value next = Op(b, Dynarec.IrOp.Or,
                And(b, status, unchecked((uint)~Carry)),
                b.Choose(carry, b.Constant((uint)Carry), b.Constant(0u)));
            return Nz(b, next, Sub(b, left, right));
        }
    }
}
```

### Nouveau code proposé — fichier complet

```csharp
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private static class NativeArithmetic
    {
        internal readonly record struct Result(Dynarec.Value Value, Dynarec.Value Status);

        private static Dynarec.Value Op(Dynarec.RegionBuilder b, Dynarec.IrOp op, Dynarec.Value left, Dynarec.Value right)
            => b.Binary(op, left, right, Dynarec.DataType.I32);
        private static Dynarec.Value Add(Dynarec.RegionBuilder b, Dynarec.Value left, Dynarec.Value right)
            => Op(b, Dynarec.IrOp.Add, left, right);
        private static Dynarec.Value Sub(Dynarec.RegionBuilder b, Dynarec.Value left, Dynarec.Value right)
            => Op(b, Dynarec.IrOp.Subtract, left, right);
        private static Dynarec.Value And(Dynarec.RegionBuilder b, Dynarec.Value value, uint mask)
            => Op(b, Dynarec.IrOp.And, value, b.Constant(mask));
        private static Dynarec.Value InvertBool(Dynarec.RegionBuilder b, Dynarec.Value value)
            => Op(b, Dynarec.IrOp.Xor, value, b.Constant(1u));
        private static Dynarec.Value NonZero(Dynarec.RegionBuilder b, Dynarec.Value value)
            => InvertBool(b, Op(b, Dynarec.IrOp.Equal, value, b.Constant(0u)));
        private static Dynarec.Value NegativeValue(Dynarec.RegionBuilder b, Dynarec.Value value)
            => Op(b, Dynarec.IrOp.LessSigned, value, b.Constant(0u));

        internal static Dynarec.Value Nz(Dynarec.RegionBuilder b, Dynarec.Value status, Dynarec.Value value)
        {
            Dynarec.Value octet = And(b, value, Cpu6502CompilationConstants.ByteMask);
            Dynarec.Value zero = b.Choose(Op(b, Dynarec.IrOp.Equal, octet, b.Constant(0u)),
                b.Constant((uint)Zero), b.Constant(0u));
            return Op(b, Dynarec.IrOp.Or,
                Op(b, Dynarec.IrOp.Or, And(b, status, unchecked((uint)~(Zero | Negative))),
                    And(b, octet, Negative)), zero);
        }

        private static Dynarec.Value Flags(Dynarec.RegionBuilder b, Dynarec.Value status,
            Dynarec.Value nzValue, Dynarec.Value carry, Dynarec.Value overflow)
        {
            Dynarec.Value clean = And(b, status, unchecked((uint)~(Carry | Overflow)));
            clean = Op(b, Dynarec.IrOp.Or, clean,
                b.Choose(carry, b.Constant((uint)Carry), b.Constant(0u)));
            clean = Op(b, Dynarec.IrOp.Or, clean,
                b.Choose(overflow, b.Constant((uint)Overflow), b.Constant(0u)));
            return Nz(b, clean, nzValue);
        }

        internal static Result Adc(Dynarec.RegionBuilder b, Dynarec.Value accumulator,
            Dynarec.Value operand, Dynarec.Value status, bool decimalMode, bool cmos)
        {
            Dynarec.Value carryIn = And(b, status, Carry);
            Dynarec.Value binary = Add(b, Add(b, accumulator, operand), carryIn);
            Dynarec.Value intermediate = binary;
            if (decimalMode)
            {
                Dynarec.Value low = Add(b, Add(b, And(b, accumulator, Cpu6502CompilationConstants.NibbleMask),
                    And(b, operand, Cpu6502CompilationConstants.NibbleMask)), carryIn);
                low = b.Choose(Op(b, Dynarec.IrOp.LessUnsigned,
                    b.Constant(Cpu6502CompilationConstants.DecimalDigitMaximum), low),
                    Add(b, low, b.Constant(Cpu6502CompilationConstants.DecimalLowCorrection)), low);
                Dynarec.Value lowCarry = b.Choose(Op(b, Dynarec.IrOp.LessUnsigned,
                    b.Constant(Cpu6502CompilationConstants.NibbleMask), low), b.Constant(Cpu6502CompilationConstants.DecimalLowCarry), b.Constant(0u));
                intermediate = Add(b, Add(b, And(b, accumulator, Cpu6502CompilationConstants.UpperNibbleMask),
                    And(b, operand, Cpu6502CompilationConstants.UpperNibbleMask)), Add(b, And(b, low, Cpu6502CompilationConstants.NibbleMask), lowCarry));
            }
            Dynarec.Value signs = b.Unary(Dynarec.IrOp.Not,
                Op(b, Dynarec.IrOp.Xor, accumulator, operand), Dynarec.DataType.I32);
            Dynarec.Value overflow = NonZero(b, And(b, Op(b, Dynarec.IrOp.And, signs,
                Op(b, Dynarec.IrOp.Xor, accumulator, intermediate)), Negative));
            Dynarec.Value corrected = intermediate;
            if (decimalMode)
                corrected = b.Choose(InvertBool(b, Op(b, Dynarec.IrOp.LessUnsigned,
                    intermediate, b.Constant(Cpu6502CompilationConstants.DecimalHighThreshold))),
                    Add(b, intermediate, b.Constant(Cpu6502CompilationConstants.DecimalHighCorrection)), intermediate);
            Dynarec.Value carryOut = Op(b, Dynarec.IrOp.LessUnsigned, b.Constant(Cpu6502CompilationConstants.ByteMask), corrected);
            Dynarec.Value nz = decimalMode && !cmos ? intermediate : corrected;
            Dynarec.Value resultStatus = Flags(b, status, nz, carryOut, overflow);
            if (decimalMode && !cmos)
            {
                // NMOS : Z suit le résultat binaire, N le résultat avant correction haute.
                Dynarec.Value binaryZero = b.Choose(Op(b, Dynarec.IrOp.Equal,
                    And(b, binary, Cpu6502CompilationConstants.ByteMask), b.Constant(0u)),
                    b.Constant((uint)Zero), b.Constant(0u));
                resultStatus = Op(b, Dynarec.IrOp.Or,
                    And(b, resultStatus, unchecked((uint)~Zero)), binaryZero);
            }
            return new(And(b, corrected, Cpu6502CompilationConstants.ByteMask), resultStatus);
        }

        internal static Result Sbc(Dynarec.RegionBuilder b, Dynarec.Value accumulator,
            Dynarec.Value operand, Dynarec.Value status, bool decimalMode, bool cmos)
        {
            Dynarec.Value borrow = InvertBool(b, And(b, status, Carry));
            Dynarec.Value binary = Sub(b, Sub(b, accumulator, operand), borrow);
            Dynarec.Value overflow = NonZero(b, And(b,
                Op(b, Dynarec.IrOp.And, Op(b, Dynarec.IrOp.Xor, accumulator, operand),
                    Op(b, Dynarec.IrOp.Xor, accumulator, binary)), Negative));
            Dynarec.Value carry = InvertBool(b, NegativeValue(b, binary));
            Dynarec.Value corrected = binary;
            if (decimalMode)
            {
                Dynarec.Value low = Sub(b, Sub(b, And(b, accumulator, Cpu6502CompilationConstants.NibbleMask),
                    And(b, operand, Cpu6502CompilationConstants.NibbleMask)), borrow);
                Dynarec.Value lowBorrow = NegativeValue(b, low);
                if (cmos)
                {
                    corrected = b.Choose(NegativeValue(b, corrected),
                        Sub(b, corrected, b.Constant(Cpu6502CompilationConstants.DecimalHighCorrection)), corrected);
                    corrected = b.Choose(lowBorrow,
                        Sub(b, corrected, b.Constant(Cpu6502CompilationConstants.DecimalLowCorrection)), corrected);
                }
                else
                {
                    Dynarec.Value high = Sub(b,
                        Op(b, Dynarec.IrOp.ShiftRight, accumulator, b.Constant((uint)Cpu6502CompilationConstants.NibbleBits)),
                        Op(b, Dynarec.IrOp.ShiftRight, operand, b.Constant((uint)Cpu6502CompilationConstants.NibbleBits)));
                    low = b.Choose(lowBorrow,
                        Sub(b, low, b.Constant(Cpu6502CompilationConstants.DecimalLowCorrection)), low);
                    high = Sub(b, high, lowBorrow);
                    high = b.Choose(NegativeValue(b, high),
                        Sub(b, high, b.Constant(Cpu6502CompilationConstants.DecimalLowCorrection)), high);
                    corrected = Op(b, Dynarec.IrOp.Or,
                        Op(b, Dynarec.IrOp.ShiftLeft, high, b.Constant((uint)Cpu6502CompilationConstants.NibbleBits)),
                        And(b, low, Cpu6502CompilationConstants.NibbleMask));
                }
            }
            Dynarec.Value nz = decimalMode && cmos ? corrected : binary;
            return new(And(b, corrected, Cpu6502CompilationConstants.ByteMask), Flags(b, status, nz, carry, overflow));
        }

        internal static Dynarec.Value Compare(Dynarec.RegionBuilder b, Dynarec.Value left,
            Dynarec.Value right, Dynarec.Value status)
        {
            Dynarec.Value carry = InvertBool(b, Op(b, Dynarec.IrOp.LessUnsigned, left, right));
            Dynarec.Value next = Op(b, Dynarec.IrOp.Or,
                And(b, status, unchecked((uint)~Carry)),
                b.Choose(carry, b.Constant((uint)Carry), b.Constant(0u)));
            return Nz(b, next, Sub(b, left, right));
        }
    }
}
```

Seul le type des paramètres change. Les opérations arithmétiques, flags et constantes restent identiques. Correction appliquée ; elle ne garantit pas l’absence d’autres erreurs après cette première correction.


## 2. Pourquoi le helper 6809 empêche-t-il aussi le build du BBC Model A ?

Seize erreurs CS0426 : le helper 6809 utilise le même ancien type `Dynarec.Builder`. Toutes les puces sont compilées dans le projet Chips ; ces erreurs empêchent donc sa construction même si le scénario BBC n'utilise pas le 6809.

Fichier : `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Compilation.Arithmetic.cs`.

### Code actuel

```csharp
using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using Cpu6809NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

internal static class Cpu6809Ir
{
    internal readonly record struct Result(Dynarec.Value Value, Dynarec.Value ConditionCode);

    private static Dynarec.Value Binary(Dynarec.Builder b, Dynarec.IrOp op, Dynarec.Value left, Dynarec.Value right)
        => b.Binary(op, left, right, Dynarec.DataType.I32);
    private static Dynarec.Value And(Dynarec.Builder b, Dynarec.Value value, uint mask)
        => Binary(b, Dynarec.IrOp.And, value, b.Constant(mask));
    private static Dynarec.Value Or(Dynarec.Builder b, Dynarec.Value left, Dynarec.Value right)
        => Binary(b, Dynarec.IrOp.Or, left, right);
    private static Dynarec.Value NotBool(Dynarec.Builder b, Dynarec.Value value)
        => Binary(b, Dynarec.IrOp.Xor, value, b.Constant(1u));
    private static Dynarec.Value NonZero(Dynarec.Builder b, Dynarec.Value value)
        => NotBool(b, Binary(b, Dynarec.IrOp.Equal, value, b.Constant(0u)));

    internal static Dynarec.Value Flag(Dynarec.Builder b, Dynarec.Value cc, byte flag, Dynarec.Value asserted)
        => Or(b, And(b, cc, unchecked((uint)~flag)),
            b.Choose(asserted, b.Constant((uint)flag), b.Constant(0u)));

    internal static Dynarec.Value Nz(Dynarec.Builder b, Dynarec.Value cc, Dynarec.Value value, bool word)
    {
        uint mask = word ? Cpu6809NativeConstants.WordMask : Cpu6809NativeConstants.ByteMask;
        uint sign = word ? (uint)Cpu6809Constants.WordSign : (uint)Cpu6809Constants.ByteSign;
        value = And(b, value, mask);
        Dynarec.Value zero = Binary(b, Dynarec.IrOp.Equal, value, b.Constant(0u));
        Dynarec.Value negative = NonZero(b, And(b, value, sign));
        Dynarec.Value kept = And(b, cc, unchecked((uint)~(Cpu6809Constants.Zero | Cpu6809Constants.Negative)));
        return Or(b, Or(b, kept,
            b.Choose(zero, b.Constant((uint)Cpu6809Constants.Zero), b.Constant(0u))),
            b.Choose(negative, b.Constant((uint)Cpu6809Constants.Negative), b.Constant(0u)));
    }

    internal static Result Load(Dynarec.Builder b, Dynarec.Value value, Dynarec.Value cc, bool word)
    {
        value = And(b, value, word ? Cpu6809NativeConstants.WordMask : Cpu6809NativeConstants.ByteMask);
        cc = And(b, cc, unchecked((uint)~Cpu6809Constants.Overflow));
        return new(value, Nz(b, cc, value, word));
    }

    internal static Result AddByte(Dynarec.Builder b, Dynarec.Value value,
        Dynarec.Value operand, Dynarec.Value carry, Dynarec.Value cc)
        => Add(b, value, operand, carry, cc, false);
    internal static Result AddWord(Dynarec.Builder b, Dynarec.Value value, Dynarec.Value operand, Dynarec.Value cc)
        => Add(b, value, operand, b.Constant(0u), cc, true);

    private static Result Add(Dynarec.Builder b, Dynarec.Value value,
        Dynarec.Value operand, Dynarec.Value carry, Dynarec.Value cc, bool word)
    {
        Dynarec.Value sum = Binary(b, Dynarec.IrOp.Add,
            Binary(b, Dynarec.IrOp.Add, value, operand), carry);
        uint mask = word ? Cpu6809NativeConstants.WordMask : Cpu6809NativeConstants.ByteMask;
        uint sign = word ? (uint)Cpu6809Constants.WordSign : (uint)Cpu6809Constants.ByteSign;
        Dynarec.Value carryOut = Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(mask), sum);
        Dynarec.Value equalSigns = b.Unary(Dynarec.IrOp.Not,
            Binary(b, Dynarec.IrOp.Xor, value, operand), Dynarec.DataType.I32);
        Dynarec.Value overflow = NonZero(b, And(b,
            Binary(b, Dynarec.IrOp.And, equalSigns, Binary(b, Dynarec.IrOp.Xor, value, sum)), sign));
        cc = Flag(b, cc, Cpu6809Constants.Carry, carryOut);
        cc = Flag(b, cc, Cpu6809Constants.Overflow, overflow);
        if (!word)
        {
            Dynarec.Value low = Binary(b, Dynarec.IrOp.Add,
                Binary(b, Dynarec.IrOp.Add, And(b, value, Cpu6809Constants.NibbleMask),
                    And(b, operand, Cpu6809Constants.NibbleMask)), carry);
            cc = Flag(b, cc, Cpu6809Constants.HalfCarry,
                Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant((uint)Cpu6809Constants.NibbleMask), low));
        }
        Dynarec.Value result = And(b, sum, mask);
        return new(result, Nz(b, cc, result, word));
    }

    internal static Result SubtractByte(Dynarec.Builder b, Dynarec.Value value,
        Dynarec.Value operand, Dynarec.Value borrow, Dynarec.Value cc)
        => Subtract(b, value, operand, borrow, cc, false);
    internal static Result SubtractWord(Dynarec.Builder b, Dynarec.Value value, Dynarec.Value operand, Dynarec.Value cc)
        => Subtract(b, value, operand, b.Constant(0u), cc, true);

    private static Result Subtract(Dynarec.Builder b, Dynarec.Value value,
        Dynarec.Value operand, Dynarec.Value borrow, Dynarec.Value cc, bool word)
    {
        Dynarec.Value difference = Binary(b, Dynarec.IrOp.Subtract,
            Binary(b, Dynarec.IrOp.Subtract, value, operand), borrow);
        uint sign = word ? (uint)Cpu6809Constants.WordSign : (uint)Cpu6809Constants.ByteSign;
        Dynarec.Value carry = Binary(b, Dynarec.IrOp.LessSigned, difference, b.Constant(0u));
        Dynarec.Value overflow = NonZero(b, And(b,
            Binary(b, Dynarec.IrOp.And, Binary(b, Dynarec.IrOp.Xor, value, operand),
                Binary(b, Dynarec.IrOp.Xor, value, difference)), sign));
        cc = Flag(b, cc, Cpu6809Constants.Carry, carry);
        cc = Flag(b, cc, Cpu6809Constants.Overflow, overflow);
        Dynarec.Value result = And(b, difference, word ? Cpu6809NativeConstants.WordMask : Cpu6809NativeConstants.ByteMask);
        return new(result, Nz(b, cc, result, word));
    }

    internal static Dynarec.Value Condition(Dynarec.Builder b, int condition, Dynarec.Value cc)
    {
        if ((uint)condition > Cpu6809Constants.NibbleMask)
            throw new ArgumentOutOfRangeException(nameof(condition));
        Dynarec.Value carry = NonZero(b, And(b, cc, Cpu6809Constants.Carry));
        Dynarec.Value zero = NonZero(b, And(b, cc, Cpu6809Constants.Zero));
        Dynarec.Value overflow = NonZero(b, And(b, cc, Cpu6809Constants.Overflow));
        Dynarec.Value negative = NonZero(b, And(b, cc, Cpu6809Constants.Negative));
        Dynarec.Value signed = Binary(b, Dynarec.IrOp.Xor, negative, overflow);
        return condition switch
        {
            0 => b.Constant(1u),
            1 => b.Constant(0u),
            2 => NotBool(b, Or(b, carry, zero)),
            3 => Or(b, carry, zero),
            4 => NotBool(b, carry),
            5 => carry,
            6 => NotBool(b, zero),
            7 => zero,
            8 => NotBool(b, overflow),
            9 => overflow,
            10 => NotBool(b, negative),
            11 => negative,
            12 => NotBool(b, signed),
            13 => signed,
            14 => NotBool(b, Or(b, signed, zero)),
            _ => Or(b, signed, zero)
        };
    }

    internal static Result DecimalAdjust(Dynarec.Builder b, Dynarec.Value accumulator, Dynarec.Value cc)
    {
        Dynarec.Value oldCarry = NonZero(b, And(b, cc, Cpu6809Constants.Carry));
        Dynarec.Value low = Or(b,
            Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(Cpu6809NativeConstants.DecimalDigitMaximum),
                And(b, accumulator, Cpu6809Constants.NibbleMask)),
            NonZero(b, And(b, cc, Cpu6809Constants.HalfCarry)));
        Dynarec.Value high = Or(b, oldCarry,
            Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(Cpu6809NativeConstants.DecimalHighThreshold), accumulator));
        Dynarec.Value correction = Or(b,
            b.Choose(low, b.Constant(Cpu6809NativeConstants.DecimalLowCorrection), b.Constant(0u)),
            b.Choose(high, b.Constant(Cpu6809NativeConstants.DecimalHighCorrection), b.Constant(0u)));
        Dynarec.Value sum = Binary(b, Dynarec.IrOp.Add, accumulator, correction);
        Dynarec.Value carry = Or(b, oldCarry,
            Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(Cpu6809NativeConstants.ByteMask), sum));
        Dynarec.Value value = And(b, sum, Cpu6809NativeConstants.ByteMask);
        cc = Flag(b, cc, Cpu6809Constants.Carry, carry);
        cc = Nz(b, cc, value, false);
        cc = Flag(b, cc, Cpu6809Constants.Overflow,
            Binary(b, Dynarec.IrOp.Xor, carry, NonZero(b, And(b, value, Cpu6809Constants.ByteSign))));
        return new(value, cc);
    }
}
```

### Nouveau code proposé — fichier complet

```csharp
using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using Cpu6809NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

internal static class Cpu6809Ir
{
    internal readonly record struct Result(Dynarec.Value Value, Dynarec.Value ConditionCode);

    private static Dynarec.Value Binary(Dynarec.RegionBuilder b, Dynarec.IrOp op, Dynarec.Value left, Dynarec.Value right)
        => b.Binary(op, left, right, Dynarec.DataType.I32);
    private static Dynarec.Value And(Dynarec.RegionBuilder b, Dynarec.Value value, uint mask)
        => Binary(b, Dynarec.IrOp.And, value, b.Constant(mask));
    private static Dynarec.Value Or(Dynarec.RegionBuilder b, Dynarec.Value left, Dynarec.Value right)
        => Binary(b, Dynarec.IrOp.Or, left, right);
    private static Dynarec.Value NotBool(Dynarec.RegionBuilder b, Dynarec.Value value)
        => Binary(b, Dynarec.IrOp.Xor, value, b.Constant(1u));
    private static Dynarec.Value NonZero(Dynarec.RegionBuilder b, Dynarec.Value value)
        => NotBool(b, Binary(b, Dynarec.IrOp.Equal, value, b.Constant(0u)));

    internal static Dynarec.Value Flag(Dynarec.RegionBuilder b, Dynarec.Value cc, byte flag, Dynarec.Value asserted)
        => Or(b, And(b, cc, unchecked((uint)~flag)),
            b.Choose(asserted, b.Constant((uint)flag), b.Constant(0u)));

    internal static Dynarec.Value Nz(Dynarec.RegionBuilder b, Dynarec.Value cc, Dynarec.Value value, bool word)
    {
        uint mask = word ? Cpu6809NativeConstants.WordMask : Cpu6809NativeConstants.ByteMask;
        uint sign = word ? (uint)Cpu6809Constants.WordSign : (uint)Cpu6809Constants.ByteSign;
        value = And(b, value, mask);
        Dynarec.Value zero = Binary(b, Dynarec.IrOp.Equal, value, b.Constant(0u));
        Dynarec.Value negative = NonZero(b, And(b, value, sign));
        Dynarec.Value kept = And(b, cc, unchecked((uint)~(Cpu6809Constants.Zero | Cpu6809Constants.Negative)));
        return Or(b, Or(b, kept,
            b.Choose(zero, b.Constant((uint)Cpu6809Constants.Zero), b.Constant(0u))),
            b.Choose(negative, b.Constant((uint)Cpu6809Constants.Negative), b.Constant(0u)));
    }

    internal static Result Load(Dynarec.RegionBuilder b, Dynarec.Value value, Dynarec.Value cc, bool word)
    {
        value = And(b, value, word ? Cpu6809NativeConstants.WordMask : Cpu6809NativeConstants.ByteMask);
        cc = And(b, cc, unchecked((uint)~Cpu6809Constants.Overflow));
        return new(value, Nz(b, cc, value, word));
    }

    internal static Result AddByte(Dynarec.RegionBuilder b, Dynarec.Value value,
        Dynarec.Value operand, Dynarec.Value carry, Dynarec.Value cc)
        => Add(b, value, operand, carry, cc, false);
    internal static Result AddWord(Dynarec.RegionBuilder b, Dynarec.Value value, Dynarec.Value operand, Dynarec.Value cc)
        => Add(b, value, operand, b.Constant(0u), cc, true);

    private static Result Add(Dynarec.RegionBuilder b, Dynarec.Value value,
        Dynarec.Value operand, Dynarec.Value carry, Dynarec.Value cc, bool word)
    {
        Dynarec.Value sum = Binary(b, Dynarec.IrOp.Add,
            Binary(b, Dynarec.IrOp.Add, value, operand), carry);
        uint mask = word ? Cpu6809NativeConstants.WordMask : Cpu6809NativeConstants.ByteMask;
        uint sign = word ? (uint)Cpu6809Constants.WordSign : (uint)Cpu6809Constants.ByteSign;
        Dynarec.Value carryOut = Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(mask), sum);
        Dynarec.Value equalSigns = b.Unary(Dynarec.IrOp.Not,
            Binary(b, Dynarec.IrOp.Xor, value, operand), Dynarec.DataType.I32);
        Dynarec.Value overflow = NonZero(b, And(b,
            Binary(b, Dynarec.IrOp.And, equalSigns, Binary(b, Dynarec.IrOp.Xor, value, sum)), sign));
        cc = Flag(b, cc, Cpu6809Constants.Carry, carryOut);
        cc = Flag(b, cc, Cpu6809Constants.Overflow, overflow);
        if (!word)
        {
            Dynarec.Value low = Binary(b, Dynarec.IrOp.Add,
                Binary(b, Dynarec.IrOp.Add, And(b, value, Cpu6809Constants.NibbleMask),
                    And(b, operand, Cpu6809Constants.NibbleMask)), carry);
            cc = Flag(b, cc, Cpu6809Constants.HalfCarry,
                Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant((uint)Cpu6809Constants.NibbleMask), low));
        }
        Dynarec.Value result = And(b, sum, mask);
        return new(result, Nz(b, cc, result, word));
    }

    internal static Result SubtractByte(Dynarec.RegionBuilder b, Dynarec.Value value,
        Dynarec.Value operand, Dynarec.Value borrow, Dynarec.Value cc)
        => Subtract(b, value, operand, borrow, cc, false);
    internal static Result SubtractWord(Dynarec.RegionBuilder b, Dynarec.Value value, Dynarec.Value operand, Dynarec.Value cc)
        => Subtract(b, value, operand, b.Constant(0u), cc, true);

    private static Result Subtract(Dynarec.RegionBuilder b, Dynarec.Value value,
        Dynarec.Value operand, Dynarec.Value borrow, Dynarec.Value cc, bool word)
    {
        Dynarec.Value difference = Binary(b, Dynarec.IrOp.Subtract,
            Binary(b, Dynarec.IrOp.Subtract, value, operand), borrow);
        uint sign = word ? (uint)Cpu6809Constants.WordSign : (uint)Cpu6809Constants.ByteSign;
        Dynarec.Value carry = Binary(b, Dynarec.IrOp.LessSigned, difference, b.Constant(0u));
        Dynarec.Value overflow = NonZero(b, And(b,
            Binary(b, Dynarec.IrOp.And, Binary(b, Dynarec.IrOp.Xor, value, operand),
                Binary(b, Dynarec.IrOp.Xor, value, difference)), sign));
        cc = Flag(b, cc, Cpu6809Constants.Carry, carry);
        cc = Flag(b, cc, Cpu6809Constants.Overflow, overflow);
        Dynarec.Value result = And(b, difference, word ? Cpu6809NativeConstants.WordMask : Cpu6809NativeConstants.ByteMask);
        return new(result, Nz(b, cc, result, word));
    }

    internal static Dynarec.Value Condition(Dynarec.RegionBuilder b, int condition, Dynarec.Value cc)
    {
        if ((uint)condition > Cpu6809Constants.NibbleMask)
            throw new ArgumentOutOfRangeException(nameof(condition));
        Dynarec.Value carry = NonZero(b, And(b, cc, Cpu6809Constants.Carry));
        Dynarec.Value zero = NonZero(b, And(b, cc, Cpu6809Constants.Zero));
        Dynarec.Value overflow = NonZero(b, And(b, cc, Cpu6809Constants.Overflow));
        Dynarec.Value negative = NonZero(b, And(b, cc, Cpu6809Constants.Negative));
        Dynarec.Value signed = Binary(b, Dynarec.IrOp.Xor, negative, overflow);
        return condition switch
        {
            0 => b.Constant(1u),
            1 => b.Constant(0u),
            2 => NotBool(b, Or(b, carry, zero)),
            3 => Or(b, carry, zero),
            4 => NotBool(b, carry),
            5 => carry,
            6 => NotBool(b, zero),
            7 => zero,
            8 => NotBool(b, overflow),
            9 => overflow,
            10 => NotBool(b, negative),
            11 => negative,
            12 => NotBool(b, signed),
            13 => signed,
            14 => NotBool(b, Or(b, signed, zero)),
            _ => Or(b, signed, zero)
        };
    }

    internal static Result DecimalAdjust(Dynarec.RegionBuilder b, Dynarec.Value accumulator, Dynarec.Value cc)
    {
        Dynarec.Value oldCarry = NonZero(b, And(b, cc, Cpu6809Constants.Carry));
        Dynarec.Value low = Or(b,
            Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(Cpu6809NativeConstants.DecimalDigitMaximum),
                And(b, accumulator, Cpu6809Constants.NibbleMask)),
            NonZero(b, And(b, cc, Cpu6809Constants.HalfCarry)));
        Dynarec.Value high = Or(b, oldCarry,
            Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(Cpu6809NativeConstants.DecimalHighThreshold), accumulator));
        Dynarec.Value correction = Or(b,
            b.Choose(low, b.Constant(Cpu6809NativeConstants.DecimalLowCorrection), b.Constant(0u)),
            b.Choose(high, b.Constant(Cpu6809NativeConstants.DecimalHighCorrection), b.Constant(0u)));
        Dynarec.Value sum = Binary(b, Dynarec.IrOp.Add, accumulator, correction);
        Dynarec.Value carry = Or(b, oldCarry,
            Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(Cpu6809NativeConstants.ByteMask), sum));
        Dynarec.Value value = And(b, sum, Cpu6809NativeConstants.ByteMask);
        cc = Flag(b, cc, Cpu6809Constants.Carry, carry);
        cc = Nz(b, cc, value, false);
        cc = Flag(b, cc, Cpu6809Constants.Overflow,
            Binary(b, Dynarec.IrOp.Xor, carry, NonZero(b, And(b, value, Cpu6809Constants.ByteSign))));
        return new(value, cc);
    }
}
```

Les signatures utilisent RegionBuilder ; les calculs, flags et masques du 6809 sont conservés. Correction appliquée ; la nouvelle compilation doit encore la vérifier.


## 3. Pourquoi les 39 méthodes du frontend 68000 sont-elles rejetées ?

Trente-neuf erreurs CS0540 proviennent de la même omission : `PortableFrontend` fournit les implémentations explicites de `IM68000NativeServices`, mais ne déclare pas implémenter cette interface.

Fichier à modifier : `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Dynarec.Frontend.cs`.

### Déclaration à remplacer

```csharp
    private sealed unsafe partial class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
```

### Nouvelle déclaration complète

```csharp
    private sealed unsafe partial class PortableFrontend : Dynarec.IRegionFrontend, IM68000NativeServices, IDisposable
```

Les 39 implémentations existantes restent dans `M68000.Dynarec.Services.cs`. Ne pas les dupliquer et ne pas modifier le Dynarec commun pour cette omission propre au frontend 68000. Comme pour le 6809, la compilation du projet Chips inclut cette puce même lorsque le banc utilise seulement le 6502.

Correction appliquée ; la nouvelle compilation doit encore la vérifier.


## 4. Quelle erreur appartient au moteur commun ?

Cinq messages de compilation viennent du doublon de `Dynarec.NativeCallArgument` entre les sources x86 et x64. La correction complète est consignée dans [Dynarec commun — corrections](../../../../chips/Common/Dynarec.Common.Problemes.Corrections.md). Elle est maintenant appliquée sur instruction utilisateur.

## Regroupement des 72 messages

| Cause | Messages |
|---|---:|
| Ancien type Builder dans le helper arithmétique 6502 | 12 |
| Ancien type Builder dans le helper arithmétique 6809 | 16 |
| Interface IM68000NativeServices absente de la déclaration du frontend 68000 | 39 |
| Double déclaration de NativeCallArgument | 5 |
| Total | 72 |

Il y a trois familles de causes : ancien type de builder dans deux helpers, interface non déclarée et type dupliqué. Aucun passage FPS n'a démarré ; la ligne MultiThread reste vide. Les autres configurations ne sont pas reconstruites tant que ces erreurs de sources communes persistent.


## Corrections faites avant reprise du build

Les remplacements de signatures Builder par RegionBuilder dans le 6502 et le 6809, la déclaration IM68000NativeServices dans le frontend 68000 et le retrait du doublon x86 NativeCallArgument sont appliqués. La déclaration partagée existante reste inchangée. Aucun autre algorithme ni opération du moteur n’est modifié dans ce lot. La compilation et les mesures suivent le commit demandé.
