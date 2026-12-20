using Z80Flags = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80Flags;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Enums;
using Z80DecodeTable = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Z80DecodeTable;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;

public sealed partial class CpuZ80
{
    // UM008011-0816, rotations/décalages et SET/RES ; SLL : Young §3.1,
    // confirmé sur le motif 06 -> 0D par le relevé matériel Devic CB36.
    // Le second octet CB est un véritable M1 ; aucun retrait d'instruction
    // et aucune nouvelle acceptation d'interruption entre les deux octets.
    private void DecodeCb(byte opcode)
    {
        ref readonly var decoded = ref Z80DecodeTable.Decode(opcode);
        byte register = decoded.Source;
        int group = decoded.Group;
        if (group == 1)
        {
            if (register == 6) ReadMemory(_registers.HL, CpuZ80Flow.ReadBit);
            else { TestBit(GetRegister(register), GetRegister(register)); RetireInstruction(); }
            return;
        }
        if (register == 6)
        {
            _address = _registers.HL;
            _operation = CpuZ80Operation.CbMemory;
            ReadMemory(_address, CpuZ80Flow.ReadModifyWrite);
            return;
        }
        SetRegister(register, ModifyCb(GetRegister(register)));
        RetireInstruction();
    }

    private byte ModifyCb(byte value)
    {
        int group = OpcodeFields.Group, bit = OpcodeFields.Register;
        if (group == 0)
        {
            value = Z80Arithmetic.RotateShift(value, bit, _registers.F, out byte flags);
            WriteFlags((byte)(flags | (value & Z80Flags.ResultBits)));
        }
        else if (group == 2) value = (byte)(value & ~(1 << bit));
        else value = (byte)(value | (1 << bit));
        return value;
    }
}
