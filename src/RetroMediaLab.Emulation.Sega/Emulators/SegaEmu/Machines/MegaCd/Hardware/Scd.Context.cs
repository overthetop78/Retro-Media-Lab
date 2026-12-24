using RetroMediaLab.Chips.Common.Registers;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
using RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Media;
using Pcm = RetroMediaLab.Chips.Audio.Ricoh.RF5C164.Rf5c164;
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal sealed partial class Scd
{
    private static int FixedContextSize => 512 + 14 + Mce.ContextSize + Lc8951.ContextSize + CdDrive.ContextSize + Pcm.ContextSize + 0x80000 + 0x40000 + 24 + 2 + Cpu68000<MegaCdCpuBus>.ContextSize;
    public int ContextSize => FixedContextSize + (cd_boot == 0 ? 0 : _host.MdCartridgeContextSize);
    private static void Put32(Span<byte> state, ref int offset, uint value)
    { BinaryPrimitives.WriteUInt32LittleEndian(state[offset..], value); offset += 4; }
    private static uint Get32(ReadOnlySpan<byte> state, ref int offset)
    { uint value = BinaryPrimitives.ReadUInt32LittleEndian(state[offset..]); offset += 4; return value; }
    private static void Put16(Span<byte> state, ref int offset, ushort value)
    { BinaryPrimitives.WriteUInt16LittleEndian(state[offset..], value); offset += 2; }
    private static ushort Get16(ReadOnlySpan<byte> state, ref int offset)
    { ushort value = BinaryPrimitives.ReadUInt16LittleEndian(state[offset..]); offset += 2; return value; }
    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException(null, nameof(state));
        CloseSubCpuWorker();
        int offset = 0;
        foreach (Register16 register in _mce.Registers) Put16(state, ref offset, register.Word);
        Put32(state, ref offset, cd_cycles); Put32(state, ref offset, unchecked((uint)_mce.Stopwatch)); Put32(state, ref offset, unchecked((uint)_mce.Timer));
        state[offset++] = _mce.PendingInterrupts; state[offset++] = _mce.PendingDmna;
        offset += _mce.SaveContext(state[offset..]); offset += _cdc.SaveContext(state[offset..]);
        offset += _cdd.SaveContext(state[offset..]); offset += _pcm.SaveContext(state[offset..]);
        prg_ram.CopyTo(state[offset..]); offset += prg_ram.Length;
        byte[] wordRam = (_mce.Registers[0x03 >> 1].Low & 4) != 0 ? _wordRam1M : word_ram_2M;
        wordRam.CopyTo(state[offset..]); offset += wordRam.Length;
        Put32(state, ref offset, MainPollingProgramCounter);
        Put32(state, ref offset, MainPollingDeadline);
        Put32(state, ref offset, MainPollingFlags);
        Put32(state, ref offset, SubPollingProgramCounter);
        Put32(state, ref offset, SubPollingDeadline);
        Put32(state, ref offset, SubPollingFlags);
        Put16(state, ref offset, BinaryPrimitives.ReadUInt16LittleEndian(memory_map[cd_boot].Data.Span[0x72..]));
        offset += _cpu.SaveContext(state[offset..]);
        if (cd_boot != 0) offset += _host.SaveMdCartridgeContext(state[offset..]);
        return offset;
    }
    internal bool CanLoadContext(ReadOnlySpan<byte> state) => state.Length >= ContextSize
        && _cdc.CanLoadContext(state[(MegaCdCdcConstants.CdcContextPrefixSize + Mce.ContextSize)..])
        && _cdd.CanLoadContext(state[(MegaCdCdcConstants.CdcContextPrefixSize + Mce.ContextSize + Lc8951.ContextSize)..])
        && _pcm.CanLoadContext(state[(MegaCdCdcConstants.CdcContextPrefixSize + Mce.ContextSize + Lc8951.ContextSize + CdDrive.ContextSize)..]);

    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state)) throw new ArgumentException(null, nameof(state));
        CloseSubCpuWorker();
        int offset = 0;
        for (int i = 0; i < _mce.Registers.Length; i++) _mce.Registers[i].Word = Get16(state, ref offset);
        cd_cycles = Get32(state, ref offset); _mce.Stopwatch = unchecked((int)Get32(state, ref offset)); _mce.Timer = unchecked((int)Get32(state, ref offset));
        _mce.PendingInterrupts = state[offset++]; _mce.PendingDmna = state[offset++];
        offset += _mce.LoadContext(state[offset..]); offset += _cdc.LoadContext(state[offset..]);
        offset += _cdd.LoadContext(state[offset..]); offset += _pcm.LoadContext(state[offset..]);
        state.Slice(offset, prg_ram.Length).CopyTo(prg_ram); offset += prg_ram.Length;
        byte[] wordRam = (_mce.Registers[0x03 >> 1].Low & 4) != 0 ? _wordRam1M : word_ram_2M;
        state.Slice(offset, wordRam.Length).CopyTo(wordRam); offset += wordRam.Length;
        RestoreMemoryMap();
        MainPollingProgramCounter = Get32(state, ref offset);
        MainPollingDeadline = Get32(state, ref offset);
        MainPollingFlags = Get32(state, ref offset);
        SubPollingProgramCounter = Get32(state, ref offset);
        SubPollingDeadline = Get32(state, ref offset);
        SubPollingFlags = Get32(state, ref offset);
        BinaryPrimitives.WriteUInt16LittleEndian(memory_map[cd_boot].Data.Span[0x72..], Get16(state, ref offset));
        offset += _cpu.LoadContext(state[offset..]);
        if (cd_boot != 0) offset += _host.LoadMdCartridgeContext(state[offset..]);
        return offset;
    }
}
