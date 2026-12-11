using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using System.IO;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlockState;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;
using Block = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlockState.Block;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;

internal sealed partial class SaturnCdBlock
{

    private bool TryReadSubchannelQ(uint fad, Span<byte> q)
    {
        if (Area.CdInterface!.ReadSubchannelFad is { } readSubchannel)
        {
            Span<byte> subchannels = stackalloc byte[96];
            return readSubchannel(fad, subchannels) != 0 && DecodeSubchannelQ(subchannels, q);
        }

        Span<byte> raw = stackalloc byte[2448];
        if (Area.CdInterface!.ReadSectorFad(fad, raw) == 0)
            return false;

        return DecodeSubchannelQ(raw[2352..], q);
    }

    private static bool DecodeSubchannelQ(ReadOnlySpan<byte> subchannels, Span<byte> q)
    {
        q.Clear();
        for (int i = 0; i < subchannels.Length; i++)
            q[i >> 3] |= (byte)(((subchannels[i] >> 6) & 1) << (7 - (i & 7)));

        return (q[0] & 0x0F) == 1 &&
            BinaryPrimitives.ReadUInt16BigEndian(q[10..]) == SubchannelQChecksum(q[..10]);
    }

    private void GetSubcodeQRw()
    {
        int type = _executingCommandData[0] & 0xFF;
        if (type > 1)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok);
            return;
        }

        Area.Reg.Cr1 = (ushort)((Area.Status | StatusTransfer) << 8);
        Area.Reg.Cr3 = 0;
        Area.TransferCount = 0;
        Area.CdWordNumber = 0;
        switch (type)
        {
            case 0:
            {
                Area.Reg.Cr2 = 5;
                Area.Reg.Cr4 = 0;
                Area.InfoTransferType = 3;
                break;
            }
            case 1:
                Area.Reg.Cr2 = 12;
                uint fad = ReportedFad;
                if (fad != _lastSubcodeFad)
                {
                    _lastSubcodeFad = fad;
                    _subcodeGroup = 0;
                }
                else
                {
                    _subcodeGroup = unchecked((ushort)(_subcodeGroup + 1));
                }
                Area.Reg.Cr4 = _subcodeGroup;

                if (_subcodeGroup < 4 && Area.WorkBlock.Fad == fad)
                {
                    for (int i = 0; i < 24; i++)
                        Area.TransferSubcodeRw[i] = (byte)(Area.WorkBlock.Data[2352 + i + 24 * _subcodeGroup] & 0x3F);
                }
                else
                {
                    Array.Fill(Area.TransferSubcodeRw, (byte)0xFF);
                }
                Area.InfoTransferType = 4;
                break;
        }

        Area.CommandExecutionTiming = CdClocksToMicroseconds(128);
        Area.DelayedHirq = HirqDrdy;
        SetHirq(HirqCmok);
    }

    private void WriteSubcodeQReport(Span<byte> report)
    {
        uint fad = ReportedFad & 0xFFFFFF;
        uint relativeFad = 0xFFFFFF;
        byte track = Area.Track;
        byte index = Area.Index;
        byte controlAddress = Area.ControlAddress;
        if (_playbackPositionFad.HasValue && _subcodeRelativeFad is uint relative)
            relativeFad = relative;
        else if (track is >= 1 and <= 99 && Area.Toc[track - 1] != 0xFFFFFFFF)
        {
            relativeFad = unchecked(fad - (Area.Toc[track - 1] & 0xFFFFFF));
        }

        report[0] = controlAddress;
        report[1] = track;
        report[2] = index;
        report[3] = unchecked((byte)(relativeFad >> 16));
        report[4] = unchecked((byte)(relativeFad >> 8));
        report[5] = unchecked((byte)relativeFad);
        report[6] = 0;
        report[7] = unchecked((byte)(fad >> 16));
        report[8] = unchecked((byte)(fad >> 8));
        report[9] = unchecked((byte)fad);
    }

    private static byte FromBcd(byte value) => (byte)((value >> 4) * 10 + (value & 0x0F));

    private static uint SubcodeMsfToFad(ReadOnlySpan<byte> msf) =>
        (uint)((FromBcd(msf[0]) * 60 + FromBcd(msf[1])) * 75 + FromBcd(msf[2]));
    private static ushort SubchannelQChecksum(ReadOnlySpan<byte> data)
    {
        ushort crc = 0;
        foreach (byte value in data)
        {
            crc ^= (ushort)(value << 8);
            for (int bit = 0; bit < 8; bit++)
                crc = unchecked((ushort)((crc << 1) ^ ((crc & 0x8000) != 0 ? 0x1021 : 0)));
        }
        return unchecked((ushort)~crc);
    }

}
