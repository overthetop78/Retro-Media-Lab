using System.IO;

namespace RetroMediaLab.Chips.CPU.Sharp.SM5A.Services;
public sealed partial class Sm5A
{
    /// <summary>Capture l'état fonctionnel complet sans référence à une machine.</summary>
    public byte[] CaptureState()
    {
        using var stream = new MemoryStream(); using var writer = new BinaryWriter(stream);
        writer.Write(1);
        writer.Write(_pc);
        writer.Write(_stack);
        writer.Write(_opcode);
        writer.Write(_acc);
        writer.Write(_bl);
        writer.Write(_bm);
        writer.Write(_carry);
        writer.Write(_bp);
        writer.Write(_mx);
        writer.Write(_cb);
        writer.Write(_r);
        writer.Write(_rOutput);
        writer.Write(_divider);
        writer.Write(_gamma);
        writer.Write(_instructionTicks);
        writer.Write(_lcdTicks);
        writer.Write(_skip);
        writer.Write(_halted);
        writer.Write(_subroutine);
        writer.Write(_externalWakeup);
        writer.Write(InstructionCount);
        writer.Write(IllegalInstructionCount);
        foreach (var value in _ram) writer.Write(value);
        foreach (var value in _outputs) writer.Write(value);
        foreach (var value in _shift) writer.Write(value);
        writer.Write(System.Security.Cryptography.SHA256.HashData(_rom));
        return stream.ToArray();
    }
    public void RestoreState(ReadOnlySpan<byte> context)
    {
        using var stream = new MemoryStream(context.ToArray(), false); using var reader = new BinaryReader(stream);
        if (reader.ReadInt32() != 1) throw new InvalidDataException();
        var savedpc = reader.ReadUInt16();
        var savedstack = reader.ReadUInt16();
        var savedopcode = reader.ReadUInt16();
        var savedacc = reader.ReadInt32();
        var savedbl = reader.ReadInt32();
        var savedbm = reader.ReadInt32();
        var savedcarry = reader.ReadInt32();
        var savedbp = reader.ReadInt32();
        var savedmx = reader.ReadInt32();
        var savedcb = reader.ReadInt32();
        var savedr = reader.ReadInt32();
        var savedrOutput = reader.ReadInt32();
        var saveddivider = reader.ReadInt32();
        var savedgamma = reader.ReadInt32();
        var savedinstructionTicks = reader.ReadInt32();
        var savedlcdTicks = reader.ReadInt32();
        var savedskip = reader.ReadBoolean();
        var savedhalted = reader.ReadBoolean();
        var savedsubroutine = reader.ReadBoolean();
        var savedexternalWakeup = reader.ReadBoolean();
        var savedInstructionCount = reader.ReadUInt64();
        var savedIllegalInstructionCount = reader.ReadUInt32();
        var savedram = new byte[_ram.Length];
        for (var index = 0; index < savedram.Length; index++) savedram[index] = reader.ReadByte();
        var savedoutputs = new byte[_outputs.Length];
        for (var index = 0; index < savedoutputs.Length; index++) savedoutputs[index] = reader.ReadByte();
        var savedshift = new byte[_shift.Length];
        for (var index = 0; index < savedshift.Length; index++) savedshift[index] = reader.ReadByte();
        if (!reader.ReadBytes(32).AsSpan().SequenceEqual(System.Security.Cryptography.SHA256.HashData(_rom))) throw new InvalidDataException();
        if (stream.Position != stream.Length) throw new InvalidDataException();
        _pc = savedpc;
        _stack = savedstack;
        _opcode = savedopcode;
        _acc = savedacc;
        _bl = savedbl;
        _bm = savedbm;
        _carry = savedcarry;
        _bp = savedbp;
        _mx = savedmx;
        _cb = savedcb;
        _r = savedr;
        _rOutput = savedrOutput;
        _divider = saveddivider;
        _gamma = savedgamma;
        _instructionTicks = savedinstructionTicks;
        _lcdTicks = savedlcdTicks;
        _skip = savedskip;
        _halted = savedhalted;
        _subroutine = savedsubroutine;
        _externalWakeup = savedexternalWakeup;
        InstructionCount = savedInstructionCount;
        IllegalInstructionCount = savedIllegalInstructionCount;
        savedram.CopyTo(_ram, 0);
        savedoutputs.CopyTo(_outputs, 0);
        savedshift.CopyTo(_shift, 0);

        _pins.WriteR((byte)_rOutput); UpdateLcd();
    }
}
