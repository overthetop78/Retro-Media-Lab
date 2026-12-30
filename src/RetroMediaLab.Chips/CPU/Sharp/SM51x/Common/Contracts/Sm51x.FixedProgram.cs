using System.Security.Cryptography;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Enums;

namespace RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Contracts;

/// <summary>Instruction du programme fixe, décodée avant l'exécution du MCU.</summary>
public readonly record struct Sm51xInstructionWord(
    Sm51xInstruction Operation, byte Operand = 0, ushort Target = 0, bool TwoWords = false);

/// <summary>Programme fixe immuable ; aucune donnée d'exécution ou référence à une machine.</summary>
public sealed class Sm51xFixedProgram
{
    private readonly Sm51xInstructionWord[] _instructions;
    private readonly byte[] _melody;
    internal readonly byte[] Fingerprint;

    public Sm51xFixedProgram(ReadOnlySpan<Sm51xInstructionWord> instructions, ReadOnlySpan<byte> melody = default)
    {
        if (instructions.Length != 4096) throw new ArgumentException(nameof(instructions));
        if (melody.Length is not (0 or 256)) throw new ArgumentException(nameof(melody));
        _instructions = instructions.ToArray();
        _melody = melody.ToArray();
        var identity = new byte[instructions.Length * 5 + melody.Length];
        for (var index = 0; index < _instructions.Length; index++)
        {
            var word = _instructions[index];
            if (!Enum.IsDefined(word.Operation) || word.Target >= 4096)
                throw new ArgumentException(nameof(instructions));
            var position = index * 5;
            identity[position] = (byte)word.Operation;
            identity[position + 1] = word.Operand;
            identity[position + 2] = (byte)word.Target;
            identity[position + 3] = (byte)(word.Target >> 8);
            identity[position + 4] = word.TwoWords ? (byte)1 : (byte)0;
        }
        melody.CopyTo(identity.AsSpan(instructions.Length * 5));
        Fingerprint = SHA256.HashData(identity);
    }

    internal Sm51xInstructionWord At(int address) => _instructions[address];
    internal byte MelodyAt(int address) => _melody.Length == 0 ? (byte)0 : _melody[address & 255];
}
