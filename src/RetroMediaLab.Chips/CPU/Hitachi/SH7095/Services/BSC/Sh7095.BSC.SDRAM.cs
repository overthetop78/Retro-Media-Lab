using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private readonly uint[] _sdramRows = new uint[4];
    private readonly ulong[] _sdramReady = new ulong[4], _sdramPrechargeAfter = new ulong[4];
    private byte _sdramOpen;

    private static int SdramBankBit(ushort mcr)
    {
        int mode = (mcr >> 5 & 4) | (mcr >> 4 & 3);
        bool wide = (mcr & 0x40) != 0;
        return mode switch
        {
            0 => wide ? 21 : 20, 1 when wide => 22, 2 when wide => 23,
            3 => wide ? 19 : 18, 7 => wide ? 18 : 17,
            _ => throw new InvalidOperationException("Reserved SDRAM address multiplex configuration.")
        };
    }

    private static int SdramBank(uint address, int area, ushort mcr) =>
        (area - 2) * 2 + (int)(address >> SdramBankBit(mcr) & 1);

    private static uint SdramRow(uint address, int width, ushort mcr)
    {
        int shift = SdramColumnBits(mcr) + (width == 4 ? 2 : 1);
        int bits = SdramBankBit(mcr) - shift;
        return address >> shift & ((1u << bits) - 1);
    }

    private void StartSdramAccess()
    {
        ref var t = ref _busTransaction;
        uint address = CurrentPhysicalAddress;
        int bank = SdramBank(address, t.Area, t.Mcr); t.Bank = (byte)bank;
        uint row = SdramRow(address, t.Width, t.Mcr);
        if (_sdramReady[bank] > Ticks)
        {
            t.Phase = Sh7095BscPhase.Precharge; t.NextEvent = _sdramReady[bank]; return;
        }
        if ((_sdramOpen & (1 << bank)) != 0)
        {
            if (_sdramRows[bank] == row)
            {
                if (!StartDackAddress()) return;
                if (!t.Write && t.Completed == 0 && SdramCasLatency(t.Area, t.Wcr) == 1)
                { t.Phase = Sh7095BscPhase.Activating; t.NextEvent = Ticks + 1; }
                else StartPhysicalBeat();
                return;
            }
            ulong precharge = Math.Max(Ticks, _sdramPrechargeAfter[bank]);
            if (precharge > Ticks)
            { t.Phase = Sh7095BscPhase.Precharge; t.NextEvent = precharge; return; }
            if (!StartDackAddress()) return;
            _sdramOpen &= (byte)~(1 << bank);
            _sdramReady[bank] = precharge + (uint)MemoryPrechargeClocks(t.Mcr);
            t.Phase = Sh7095BscPhase.Precharge; t.NextEvent = _sdramReady[bank]; return;
        }
        if (!StartDackAddress()) return;
        _sdramRows[bank] = row; _sdramOpen |= (byte)(1 << bank);
        t.Phase = Sh7095BscPhase.Activating; t.NextEvent = Ticks + (uint)MemoryActivateClocks(t.Mcr);
    }

    private void CompleteSdramWriteBeat()
    {
        ref var t = ref _busTransaction;
        int bank = t.Bank;
        _sdramPrechargeAfter[bank] = t.BeatStartedAt + (uint)SdramWriteRecoveryClocks(t.Mcr);
        if (t.Area == 3 && (t.Mcr & 0x200) != 0) return;
        _sdramOpen &= (byte)~(1 << bank);
        _sdramReady[bank] = Ticks + (uint)(SdramWriteRecoveryClocks(t.Mcr) + MemoryPrechargeClocks(t.Mcr));
    }

    private void CompleteSdramReadOperand()
    {
        ref var t = ref _busTransaction;
        int bytes = t.Aborted ? t.Completed : t.Length;
        int beats = (bytes + t.Width - 1) / t.Width;
        int discarded = 16 / t.Width - beats;
        ulong burstEnd = Ticks + (uint)discarded;
        if (t.Area != 3 || (t.Mcr & 0x200) == 0)
        {
            _sdramOpen &= (byte)~(1 << t.Bank);
            _sdramReady[t.Bank] = burstEnd + (uint)SdramReadRecoveryClocks(SdramCasLatency(t.Area, t.Wcr), t.Mcr);
        }
        if (discarded != 0)
        {
            t.Phase = Sh7095BscPhase.Discarding; t.NextEvent = burstEnd;
            StartDackSdramTail();
        }
        else FinishPhysicalBusTransfer();
    }

    private static int SdramColumnBits(ushort mcr)
    {
        int mode = (mcr >> 5 & 4) | (mcr >> 4 & 3);
        bool wide = (mcr & 0x40) != 0;
        return mode switch
        {
            0 => 8, 1 when wide => 9, 2 when wide => 10, 3 or 7 => 8,
            _ => throw new InvalidOperationException("Reserved SDRAM address multiplex configuration.")
        };
    }

    private static int SdramCasLatency(int area, ushort wcr) => 1 + (wcr >> (area * 2) & 3);
    private static int SdramWriteRecoveryClocks(ushort mcr) => 1 + (mcr >> 13 & 1);
    private static int SdramReadRecoveryClocks(int latency, ushort mcr) =>
        latency == 1 ? MemoryPrechargeClocks(mcr) : MemoryPrechargeClocks(mcr) - 1;
}
