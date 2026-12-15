using System.IO;
using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    public void CaptureContext(BinaryWriter writer)
    {
        writer.Write(ContextVersion);
        writer.Write(_useDmaTiming);
        writer.Write(_registers.D0R);
        writer.Write(_registers.D0W);
        writer.Write(_registers.D0C);
        writer.Write(_registers.D0AD);
        writer.Write(_registers.D0EN);
        writer.Write(_registers.D0MD);
        writer.Write(_registers.D1R);
        writer.Write(_registers.D1W);
        writer.Write(_registers.D1C);
        writer.Write(_registers.D1AD);
        writer.Write(_registers.D1EN);
        writer.Write(_registers.D1MD);
        writer.Write(_registers.D2R);
        writer.Write(_registers.D2W);
        writer.Write(_registers.D2C);
        writer.Write(_registers.D2AD);
        writer.Write(_registers.D2EN);
        writer.Write(_registers.D2MD);
        writer.Write(_registers.DSTP);
        writer.Write(_registers.DSTA);
        writer.Write(_registers.PPAF);
        writer.Write(_registers.PPD);
        writer.Write(_registers.PDA);
        writer.Write(_registers.PDD);
        writer.Write(_registers.T0C);
        writer.Write(_registers.T1S);
        writer.Write(_registers.T1MD);
        writer.Write(_registers.IMS);
        writer.Write(_registers.IST);
        writer.Write(_registers.AIACK);
        writer.Write(_registers.ASR0);
        writer.Write(_registers.ASR1);
        writer.Write(_registers.AREF);
        writer.Write(_registers.RSEL);
        writer.Write(_registers.VER);
        writer.Write(_registers.Timer0);
        writer.Write(_registers.Timer1);
        foreach (uint value in _dsp.ProgramRam)
            writer.Write(value);
        foreach (uint value in _dsp.MD)
            writer.Write(value);
        writer.Write(_dspHardware.ProgControlPort.All);
        writer.Write(_dspHardware.PC);
        writer.Write(_dspHardware.TOP);
        writer.Write(_dspHardware.LOP);
        writer.Write(_dspHardware.JumpAddress);
        writer.Write(_dspHardware.JumpDelayed != 0);
        writer.Write(_dspHardware.Multiply);
        writer.Write(_dspHardware.DataRamPage);
        writer.Write(_dspHardware.DataRamReadAddress);
        for (int i = 0; i < DspDataBankCount; i++) writer.Write(System.Runtime.CompilerServices.Unsafe.Add(ref _dspHardware.CT0, i));
        writer.Write(_dspHardware.RX);
        writer.Write(_dspHardware.RY);
        writer.Write(_dspHardware.RA0);
        writer.Write(_dspHardware.WA0);
        writer.Write(_dspHardware.AC.All);
        writer.Write(_dspHardware.P.All);
        writer.Write(_dspHardware.ALU.All);
        writer.Write(_registers.NumberOfInterrupts);
        for (int i = 0; i < _registers.NumberOfInterrupts; i++)
        {
            var pending = _registers.Interrupts[i];
            writer.Write(pending.Vector);
            writer.Write(pending.Level);
            writer.Write(pending.Mask);
            writer.Write(pending.StatusBit);
        }

        int count = 0;
        foreach (var dma in _dmaQueue)
            if (dma.Status != DmaStatusFinished)
                count++;
        writer.Write(count);
        foreach (var dma in _dmaQueue)
        {
            if (dma.Status == DmaStatusFinished)
                continue;
            writer.Write(dma.ReadAddress);
            writer.Write(dma.WriteAddress);
            writer.Write(dma.Count);
            writer.Write(dma.OriginalCount);
            writer.Write(dma.CountMod4);
            writer.Write(dma.Status);
            writer.Write(dma.SecondWord);
            writer.Write(dma.Buffer);
            writer.Write(dma.ReadAdd);
            writer.Write(dma.AddSetting);
            writer.Write(dma.WriteAdd);
            writer.Write(dma.BusType);
            writer.Write(dma.IsIndirect);
            writer.Write(dma.ReadAddrUpdate);
            writer.Write(dma.WriteAddrUpdate);
            writer.Write(dma.StartingFactor);
            writer.Write(dma.Level);
            writer.Write(dma.IndirectAddress);
            writer.Write(dma.IsLastIndirect);
            writer.Write(dma.IsDsp);
            writer.Write(dma.DspDmaType);
            writer.Write(dma.DspBank);
            writer.Write(dma.DspAdd);
            writer.Write(dma.DspAddress);
            writer.Write(dma.ProgramRamCounter);
            writer.Write(dma.DspAddSetting);
            writer.Write(dma.DspOrigCount);
            writer.Write(dma.Ct);
            writer.Write(dma.NumWritten);
            writer.Write(dma.DspBus);
        }

        writer.Write(_cdInterruptAsserted);
        writer.Write(_cdInterruptProhibited);
        writer.Write(_timer1Running);
        writer.Write(_timer1CycleRemainder);
        writer.Write(_dspClockRemainder);
    }

    public void RestoreContext(BinaryReader reader)
    {
        InvalidateDspProgram();
        if (reader.ReadInt32() != ContextVersion || reader.ReadBoolean() != _useDmaTiming)
            throw new ChipException(ChipError.InvalidContext, nameof(Scu));
        _registers.D0R = reader.ReadUInt32();
        _registers.D0W = reader.ReadUInt32();
        _registers.D0C = reader.ReadUInt32();
        _registers.D0AD = reader.ReadUInt32();
        _registers.D0EN = reader.ReadUInt32();
        _registers.D0MD = reader.ReadUInt32();
        _registers.D1R = reader.ReadUInt32();
        _registers.D1W = reader.ReadUInt32();
        _registers.D1C = reader.ReadUInt32();
        _registers.D1AD = reader.ReadUInt32();
        _registers.D1EN = reader.ReadUInt32();
        _registers.D1MD = reader.ReadUInt32();
        _registers.D2R = reader.ReadUInt32();
        _registers.D2W = reader.ReadUInt32();
        _registers.D2C = reader.ReadUInt32();
        _registers.D2AD = reader.ReadUInt32();
        _registers.D2EN = reader.ReadUInt32();
        _registers.D2MD = reader.ReadUInt32();
        _registers.DSTP = reader.ReadUInt32();
        _registers.DSTA = reader.ReadUInt32();
        _registers.PPAF = reader.ReadUInt32();
        _registers.PPD = reader.ReadUInt32();
        _registers.PDA = reader.ReadUInt32();
        _registers.PDD = reader.ReadUInt32();
        _registers.T0C = reader.ReadUInt32();
        _registers.T1S = reader.ReadUInt32();
        _registers.T1MD = reader.ReadUInt32();
        _registers.IMS = reader.ReadUInt32();
        _registers.IST = reader.ReadUInt32();
        _registers.AIACK = reader.ReadUInt32();
        _registers.ASR0 = reader.ReadUInt32();
        _registers.ASR1 = reader.ReadUInt32();
        _registers.AREF = reader.ReadUInt32();
        _registers.RSEL = reader.ReadUInt32();
        _registers.VER = reader.ReadUInt32();
        _registers.Timer0 = reader.ReadUInt32();
        _registers.Timer1 = reader.ReadUInt32();
        for (int i = 0; i < _dsp.ProgramRam.Length; i++)
            _dsp.ProgramRam[i] = reader.ReadUInt32();
        for (int bank = 0; bank < 4; bank++)
            for (int word = 0; word < 64; word++)
                _dsp.MD[bank, word] = reader.ReadUInt32();
        _dspHardware.ProgControlPort.All = reader.ReadUInt32();
        _dspHardware.PC = reader.ReadByte();
        _dspHardware.TOP = reader.ReadByte();
        _dspHardware.LOP = reader.ReadUInt16();
        _dspHardware.JumpAddress = reader.ReadUInt32();
        _dspHardware.JumpDelayed = reader.ReadBoolean() ? (byte)1 : (byte)0;
        _dspHardware.Multiply = reader.ReadInt64();
        _dspHardware.DataRamPage = reader.ReadByte();
        _dspHardware.DataRamReadAddress = reader.ReadByte();
        reader.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref _dspHardware.CT0, DspDataBankCount));
        _dspHardware.RX = reader.ReadInt32();
        _dspHardware.RY = reader.ReadInt32();
        _dspHardware.RA0 = reader.ReadUInt32();
        _dspHardware.WA0 = reader.ReadUInt32();
        _dspHardware.AC.All = reader.ReadInt64();
        _dspHardware.P.All = reader.ReadInt64();
        _dspHardware.ALU.All = reader.ReadInt64();
        _registers.NumberOfInterrupts = reader.ReadUInt32();
        if (_registers.NumberOfInterrupts > _registers.Interrupts.Length)
            throw new ChipException(ChipError.InvalidContext, nameof(Scu));
        Array.Clear(_registers.Interrupts);
        for (int i = 0; i < _registers.NumberOfInterrupts; i++)
            _registers.Interrupts[i] = new(reader.ReadByte(), reader.ReadByte(), reader.ReadUInt16(), reader.ReadUInt32());
        int count = reader.ReadInt32();
        if ((uint)count > _dmaQueue.Length)
            throw new ChipException(ChipError.InvalidContext, nameof(Scu));
        Array.Clear(_dmaQueue);
        for (int i = 0; i < count; i++)
        {
            ref var dma = ref _dmaQueue[i];
            dma.ReadAddress = reader.ReadUInt32();
            dma.WriteAddress = reader.ReadUInt32();
            dma.Count = reader.ReadUInt32();
            dma.OriginalCount = reader.ReadUInt32();
            dma.CountMod4 = reader.ReadInt32();
            dma.Status = reader.ReadInt32();
            dma.SecondWord = reader.ReadInt32();
            dma.Buffer = reader.ReadUInt32();
            dma.ReadAdd = reader.ReadUInt32();
            dma.AddSetting = reader.ReadInt32();
            dma.WriteAdd = reader.ReadUInt32();
            dma.BusType = reader.ReadInt32();
            dma.IsIndirect = reader.ReadInt32();
            dma.ReadAddrUpdate = reader.ReadInt32();
            dma.WriteAddrUpdate = reader.ReadInt32();
            dma.StartingFactor = reader.ReadInt32();
            dma.Level = reader.ReadInt32();
            dma.IndirectAddress = reader.ReadUInt32();
            dma.IsLastIndirect = reader.ReadInt32();
            dma.IsDsp = reader.ReadInt32();
            dma.DspDmaType = reader.ReadInt32();
            dma.DspBank = reader.ReadInt32();
            dma.DspAdd = reader.ReadInt32();
            dma.DspAddress = reader.ReadUInt32();
            dma.ProgramRamCounter = reader.ReadByte();
            dma.DspAddSetting = reader.ReadByte();
            dma.DspOrigCount = reader.ReadUInt32();
            dma.Ct = reader.ReadByte();
            dma.NumWritten = reader.ReadInt32();
            dma.DspBus = reader.ReadInt32();
        }

        _cdInterruptAsserted = reader.ReadBoolean();
        _cdInterruptProhibited = reader.ReadBoolean();
        _timer1Running = reader.ReadBoolean();
        _timer1CycleRemainder = reader.ReadUInt32();
        _dspClockRemainder = reader.ReadUInt32();
        if (_dspClockRemainder >= DspClockDivider)
            throw new ChipException(ChipError.InvalidContext, nameof(Scu));
        if (_timer1CycleRemainder >= TimerClockDivider || _registers.Timer1 > Timer1ZeroCount || (_timer1Running && _registers.Timer1 == 0))
            throw new ChipException(ChipError.InvalidContext, nameof(Scu));
        Array.Clear(_incrementFlags);
    }
}
