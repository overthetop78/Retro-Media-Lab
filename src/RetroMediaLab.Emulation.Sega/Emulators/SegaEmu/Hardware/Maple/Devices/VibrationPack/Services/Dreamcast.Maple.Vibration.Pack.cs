using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using System.Buffers.Binary;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed class DreamcastMapleVibrationPack(Action<uint, float, float, uint> vibrate) : IMapleStatefulPeripheral
{
    private const int StatusSize = 112;
    private static ReadOnlySpan<byte> Version =>
        "Version 1.000,1998/11/10,315-6211-AH   ,Vibration Motor:1,Fm:4 - 30Hz,Pow:7     "u8;
    private ushort _ast = 19;
    private ushort _astMs = 5000;
    private uint _vibset;

    public void Serialize(BinaryWriter writer)
    {
        writer.Write(_ast);
        writer.Write(_astMs);
        writer.Write(_vibset);
    }

    public void Deserialize(BinaryReader reader, int version)
    {
        _ast = reader.ReadUInt16();
        _astMs = reader.ReadUInt16();
        _vibset = reader.ReadUInt32();
    }

    public byte Reply(int player, byte command, ReadOnlySpan<byte> request, Span<byte> response, out int length, out bool relay)
    {
        length = 0;
        relay = false;
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                length = StatusSize;
                response[..length].Clear();
                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_8_Vibration);
                BinaryPrimitives.WriteUInt32LittleEndian(response[4..], 0x00000101);
                response[16] = byte.MaxValue;
                response.Slice(18, 90).Fill((byte)' ');
                "Puru Puru Pack"u8.CopyTo(response[18..]);
                "Produced By or Under License From SEGA ENTERPRISES,LTD."u8.CopyTo(response[48..]);
                BinaryPrimitives.WriteUInt16LittleEndian(response[108..], 0x00c8);
                BinaryPrimitives.WriteUInt16LittleEndian(response[110..], 0x0640);
                if (command == MDC_DeviceRequest)
                    return MDRS_DeviceStatus;

                Version.CopyTo(response[length..]);
                length += Version.Length;
                return MDRS_DeviceStatusAll;
            case MDCF_GetCondition:
            case MDCF_GetMediaInfo:
                length = 8;
                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_8_Vibration);
                BinaryPrimitives.WriteUInt32LittleEndian(response[4..], command == MDCF_GetCondition ? _vibset : 0x3b07e010);
                return MDRS_DataTransfer;
            case MDCF_BlockRead:
                length = 12;
                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_8_Vibration);
                BinaryPrimitives.WriteUInt32LittleEndian(response[4..], 0);
                BinaryPrimitives.WriteUInt16LittleEndian(response[8..], 2);
                BinaryPrimitives.WriteUInt16LittleEndian(response[10..], _ast);
                return MDRS_DataTransfer;
            case MDCF_BlockWrite when request.Length > 10:
                _ast = request[10];
                _astMs = (ushort)(_ast * 250 + 250);
                relay = true;
                return MDRS_DeviceReply;
            case MDCF_SetCondition when request.Length >= 8:
                _vibset = BinaryPrimitives.ReadUInt32LittleEndian(request[4..]);
                ApplyVibration(player);
                relay = true;
                return MDRS_DeviceReply;
            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;
            default:
                return MDRE_UnknownCmd;
        }
    }

    private void ApplyVibration(int player)
    {
        byte positive = (byte)((_vibset >> 8) & 7);
        byte negative = (byte)((_vibset >> 12) & 7);
        byte frequency = (byte)((_vibset >> 16) & 0xff);
        short increment = (short)((_vibset >> 24) & 0xff);
        if ((_vibset & 0x8000) != 0)
            increment = (short)-increment;
        else if ((_vibset & 0x0800) == 0)
            increment = 0;

        bool continuous = (_vibset & 1) != 0;
        float power = (float)Math.Min((positive + negative) / 7.0, 1.0);
        uint duration = frequency > 0 && (!continuous || increment != 0)
            ? (uint)Math.Min(1000 * (increment != 0 ? Math.Abs(increment) * Math.Max(positive, negative) : 1) / frequency, _astMs)
            : _astMs;
        float inclination = increment == 0 || power == 0
            ? 0
            : (float)(frequency / (1000.0 * increment * Math.Max(positive, negative)));
        vibrate((uint)player, power, inclination, duration);
    }
}
