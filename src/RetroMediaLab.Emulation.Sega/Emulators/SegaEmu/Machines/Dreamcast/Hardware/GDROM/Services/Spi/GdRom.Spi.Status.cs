using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    private static ushort CcittCrc(byte* data, int length)
    {
        ushort crc = 0;
        while (length-- > 0)
            crc = (ushort)(((crc & 0xff) << 8) ^ CrcTable[((crc >> 8) & 0xff) ^ *data++]);
        return (ushort)~crc;
    }

    private static int BinaryToBcd(int value) => (value % 10) | ((value / 10) << 4);
    private static void EncodeSubcode(byte* buffer, byte data)
    {
        buffer[0] = (byte)((data & 0x80) != 0 ? 0x40 : 0);
        buffer[1] = (byte)((data & 0x40) != 0 ? 0x40 : 0);
        buffer[2] = (byte)((data & 0x20) != 0 ? 0x40 : 0);
        buffer[3] = (byte)((data & 0x10) != 0 ? 0x40 : 0);
        buffer[4] = (byte)((data & 0x08) != 0 ? 0x40 : 0);
        buffer[5] = (byte)((data & 0x04) != 0 ? 0x40 : 0);
        buffer[6] = (byte)((data & 0x02) != 0 ? 0x40 : 0);
        buffer[7] = (byte)((data & 0x01) != 0 ? 0x40 : 0);
    }

    internal static uint GetSubcode(uint format, uint fad, byte* subcode)
    {
        subcode[0] = 0;
        switch (_cdda.Status)
        {
            case CddaStatus.NoInfo:
            default:
                subcode[1] = 0x15;
                break;
            case CddaStatus.Playing:
                subcode[1] = 0x11;
                break;
            case CddaStatus.Paused:
                subcode[1] = 0x12;
                break;
            case CddaStatus.Terminated:
                subcode[1] = 0x13;
                break;
        }

        switch (format)
        {
            case 0:
            {
                subcode[2] = 0;
                subcode[3] = 100;
                uint currentFad = _cdda.Status is CddaStatus.Playing or CddaStatus.Paused ? _cdda.CurrentAddress.Fad : fad;
                uint track = GdRom.Media.GetTrackNumber(currentFad, out uint elapsed);
                byte* q = stackalloc byte[12];
                GdRom.Media.GetTrackAdrAndControl(track, out byte adr, out byte control);
                q[0] = (byte)((control << 4) | adr);
                q[1] = (byte)BinaryToBcd((int)track);
                q[2] = (byte)BinaryToBcd(1);
                q[3] = (byte)BinaryToBcd((int)(elapsed / 60 / 75));
                q[4] = (byte)BinaryToBcd((int)((elapsed / 75) % 60));
                q[5] = (byte)BinaryToBcd((int)(elapsed % 75));
                q[6] = 0;
                q[7] = (byte)BinaryToBcd((int)(currentFad / 60 / 75));
                q[8] = (byte)BinaryToBcd((int)((currentFad / 75) % 60));
                q[9] = (byte)BinaryToBcd((int)(currentFad % 75));
                ushort crc = CcittCrc(q, 10);
                q[10] = (byte)(crc >> 8);
                q[11] = (byte)crc;
                byte* destination = &subcode[4];
                foreach (byte value in new ReadOnlySpan<byte>(q, 12))
                {
                    EncodeSubcode(destination, value);
                    destination += 8;
                }

                break;
            }

            case 1:
            default:
            {
                uint currentFad = _cdda.Status is CddaStatus.Playing or CddaStatus.Paused ? _cdda.CurrentAddress.Fad : fad;
                uint track = GdRom.Media.GetTrackNumber(currentFad, out uint elapsed);
                subcode[2] = 0;
                subcode[3] = 0xe;
                GdRom.Media.GetTrackAdrAndControl(track, out byte adr, out byte control);
                subcode[4] = (byte)((control << 4) | adr);
                byte* dataQ = &subcode[4];
                dataQ[1] = (byte)track;
                dataQ[2] = 1;
                dataQ[3] = (byte)(elapsed >> 16);
                dataQ[4] = (byte)(elapsed >> 8);
                dataQ[5] = (byte)elapsed;
                dataQ[6] = 0;
                dataQ[7] = (byte)(currentFad >> 16);
                dataQ[8] = (byte)(currentFad >> 8);
                dataQ[9] = (byte)currentFad;
                Debug.WriteLine(string.Format(GdRomDiagnostics.GdGetSubcode, Convert.ToHexString(new ReadOnlySpan<byte>(subcode, 14))));
                break;
            }

            case 2:
                subcode[2] = 0;
                subcode[3] = 0x18;
                subcode[4] = 2;
                subcode[5] = 0;
                subcode[6] = 0;
                subcode[7] = 0;
                subcode[8] = 0;
                GdRomDiagnostics.MediaCatalogNumber.CopyTo(new Span<byte>(&subcode[9], 13));
                subcode[22] = 0;
                subcode[23] = 0;
                Debug.WriteLine(string.Format(GdRomDiagnostics.GdGetSubcodeFormatMediaCatalogNumber, subcode[1]));
                break;
        }

        return subcode[3];
    }

    private static void ProcessSpiToc(byte* packet)
    {
        {
            Debug.WriteLine(GdRomDiagnostics.SPIGETTOC);
            uint* toc = stackalloc uint[102];
            GdRom.Media.GetToc(toc, packet[1] & 1);
            EndSpiPio((byte*)toc, Math.Min((uint)(packet[4] | (packet[3] << 8)), 102u * sizeof(uint)));
            return;
        }
    }

    private static void ProcessSpiStatus(byte* packet)
    {
        {
            uint fad = _cdda.Status is CddaStatus.Playing or CddaStatus.Paused ? _cdda.CurrentAddress.Fad : _readParameters.StartSector - 1;
            Debug.WriteLine(string.Format(GdRomDiagnostics.SPIREQSTATStatusFmtFad, _sectorNumber.Status, _sectorNumber.DiscFormat, fad));
            uint track = GdRom.Media.GetTrackNumber(fad, out _);
            byte* status = stackalloc byte[10];
            status[0] = (byte)_sectorNumber.Status;
            status[1] = (byte)((_sectorNumber.DiscFormat << 4) | _cdda.Repeats);
            GdRom.Media.GetTrackAdrAndControl(track, out byte adr, out byte control);
            status[2] = (byte)((control << 4) | adr);
            status[3] = (byte)track;
            status[4] = 1;
            status[5] = (byte)(fad >> 16);
            status[6] = (byte)(fad >> 8);
            status[7] = (byte)fad;
            status[8] = 0;
            status[9] = 0;
            EndSpiPioSlice(status, 10, packet[2], packet[4]);
            return;
        }
    }

    private static void ProcessSpiError(byte* packet)
    {
        {
            Debug.WriteLine(GdRomDiagnostics.SPIREQERROR);
            byte* response = stackalloc byte[10];
            response[0] = 0xf0;
            response[1] = 0;
            response[2] = (byte)SenseKey;
            response[3] = 0;
            response[4] = response[5] = response[6] = response[7] = 0;
            response[8] = (byte)SenseAsc;
            response[9] = (byte)SenseAscq;
            EndSpiPio(response, Math.Min((uint)packet[4], 10u));
            SenseKey = 0;
            SenseAsc = 0;
            SenseAscq = 0;
            _status.Check = 0;
            return;
        }
    }

    private static void ProcessSpiSession(byte* packet)
    {
        {
            Debug.WriteLine(string.Format(GdRomDiagnostics.SPIREQSESStatus, _sectorNumber.Status));
            byte* session = stackalloc byte[6];
            new Span<byte>(session, 6).Clear();
            GdRom.Media.GetSessionInfo(session, packet[2]);
            session[0] = (byte)_sectorNumber.Status;
            EndSpiPio(session, Math.Min((uint)packet[4], 6u));
            return;
        }
    }

    private static void ProcessSpiSubcode(byte* packet)
    {
        {
            Debug.WriteLine(GdRomDiagnostics.SPIGETSCD);
            uint format = (uint)packet[1] & 0xf;
            uint allocationLength = (uint)((packet[3] << 8) | packet[4]);
            byte* subcode = stackalloc byte[100];
            uint length = GetSubcode(format, _readParameters.StartSector - 1, subcode);
            EndSpiPio(subcode, Math.Min(Math.Min(length, allocationLength), 100u));
            return;
        }
    }
}
