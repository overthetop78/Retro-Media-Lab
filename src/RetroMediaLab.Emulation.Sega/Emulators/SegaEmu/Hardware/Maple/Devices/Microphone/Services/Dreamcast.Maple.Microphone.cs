using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using System.Buffers.Binary;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal interface IDreamcastMicrophoneCapture
{
    void Start(int sampleRate);
    void Stop();
    int ReadPcm16(Span<byte> destination);
}

internal sealed class DreamcastMapleMicrophone(IDreamcastMicrophoneCapture? capture) : IMapleStatefulPeripheral, IDisposable
{
    private const int StatusSize = 112;
    private const int MaximumSamples = 240;
    private const uint DefaultGain = 0x0f;
    private const byte SamplingEnabled = 0x80;
    private const byte ReadSamples = 1;
    private const byte BasicControl = 2;
    private const byte SetGain = 3;
    private const byte ExtensionControl = 4;
    private const byte VolumeMode = 5;
    private uint _gain = DefaultGain;
    private bool _sampling;
    private bool _eightKhz;

    public void Dispose()
    {
        if (_sampling)
            capture?.Stop();
    }

    public void Serialize(BinaryWriter writer)
    {
        writer.Write(_gain);
        writer.Write(_sampling);
        writer.Write(_eightKhz);
    }

    public void Deserialize(BinaryReader reader, int version)
    {
        if (_sampling)
            capture?.Stop();

        _gain = reader.ReadUInt32();
        _sampling = reader.ReadBoolean();
        _eightKhz = reader.ReadBoolean();
        if (version < 818)
        {
            Span<byte> obsolete = stackalloc byte[480 - sizeof(uint) - 2 * sizeof(bool)];
            reader.BaseStream.ReadExactly(obsolete);
        }
        if (_sampling)
            capture?.Start(_eightKhz ? 8000 : 11025);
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
                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_4_Mic);
                BinaryPrimitives.WriteUInt32LittleEndian(response[4..], 0xf0000000);
                response[16] = byte.MaxValue;
                response.Slice(18, 90).Fill((byte)' ');
                "MicDevice for Dreameye"u8.CopyTo(response[18..]);
                "Produced By or Under License From SEGA ENTERPRISES,LTD."u8.CopyTo(response[48..]);
                BinaryPrimitives.WriteUInt16LittleEndian(response[108..], 0x012c);
                BinaryPrimitives.WriteUInt16LittleEndian(response[110..], 0x012c);
                return command == MDC_DeviceRequest ? MDRS_DeviceStatus : MDRS_DeviceStatusAll;

            case MDC_DeviceReset:
                if (_sampling)
                    capture?.Stop();
                _gain = DefaultGain;
                _sampling = false;
                _eightKhz = false;
                return MDRS_DeviceReply;
            case MDC_DeviceKill:
                return MDRS_DeviceReply;
            case MDCF_MICControl:
                return Control(request, response, out length);
            default:
                return MDRE_UnknownCmd;
        }
    }

    private byte Control(ReadOnlySpan<byte> request, Span<byte> response, out int length)
    {
        length = 0;
        if (request.Length < 8 || BinaryPrimitives.ReadUInt32LittleEndian(request) != MFID_4_Mic)
            return MDRE_UnknownFunction;

        byte argument = request[5];
        switch (request[4])
        {
            case ReadSamples:
                _gain = argument;
                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_4_Mic);
                Span<byte> pcm = response.Slice(8, MaximumSamples * sizeof(short));
                int samples = Math.Clamp(capture?.ReadPcm16(pcm) ?? 0, 0, MaximumSamples);
                if ((samples & 1) != 0)
                    pcm.Slice(samples * sizeof(short), sizeof(short)).Clear();
                response[4] = (byte)((_sampling ? 4 : 0) | (_eightKhz ? 1 : 0));
                response[5] = (byte)_gain;
                response[6] = 0;
                response[7] = (byte)samples;
                length = 8 + (((samples + 1) >> 1) << 2);
                return MDRS_DataTransfer;
            case BasicControl:
                _eightKhz = ((argument >> 2) & 3) == 1;
                bool sampling = (argument & SamplingEnabled) != 0;
                if (sampling != _sampling)
                {
                    if (_sampling)
                        capture?.Stop();
                    else
                        capture?.Start(_eightKhz ? 8000 : 11025);
                    _sampling = sampling;
                }
                return MDRS_DeviceReply;
            case SetGain:
                _gain = argument;
                return MDRS_DeviceReply;
            case ExtensionControl:
            case VolumeMode:
            case MDRE_TransmitAgain:
                return MDRS_DeviceReply;
            default:
                return MDRE_UnknownFunction;
        }
    }
}
