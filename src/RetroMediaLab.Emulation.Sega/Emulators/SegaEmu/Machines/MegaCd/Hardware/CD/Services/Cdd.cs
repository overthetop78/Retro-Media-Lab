using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
public sealed partial class Cdd : IDisposable
{
    private readonly ICddBus _bus;
    private readonly BandLimitedBuffer _output;
    private readonly CancellationToken _cancellation;
    private readonly short[] _audioScratch = new short[4096];
    private ICdDriveMedia? _media;
    private long _audioSamplePosition;
    private int _subchannelLba;
    private Register16[] scd_regs => _bus.Registers;
    private byte pending { get => _bus.PendingInterrupts; set => _bus.PendingInterrupts = value; }

    private int drive_latency = 1, _audioVolume = 100;
    private bool has_subcode => _media?.HasSubchannel == true;
    public uint Cycles { get => cdd.cycles; set => cdd.cycles = value; }
    public int Loaded => cdd.loaded;
    public int Index { get => cdd.index; set => cdd.index = value; }
    public int Lba { get => cdd.lba; set => cdd.lba = value; }
    public byte Status { get => cdd.status; set => cdd.status = value; }
    public Memory<ushort> Fader => cdd.fader;
    public int TrackCount => cdd.toc.last;

    public int TrackStart(int track) => cdd.toc.tracks[track].start;
    public int TrackEnd(int track) => cdd.toc.tracks[track].end;
    public int TrackType(int track) => cdd.toc.tracks[track].type;
    public int TrackLoopEnabled(int track) => cdd.toc.tracks[track].loopEnabled;
    public int TrackLoopOffset(int track) => cdd.toc.tracks[track].loopOffset;
    public int LatencyFactor { get => drive_latency; set => drive_latency = value; }
    public int AudioVolume { get => _audioVolume; set => _audioVolume = value; }

    public Cdd(ICddBus bus, BandLimitedBuffer output, CancellationToken cancellation)
    {
        _bus = bus;
        _output = output;
        _cancellation = cancellation;
    }

    private static int abs(int value) => Math.Abs(value);
    private void cdc_decoder_update(uint header) => _bus.UpdateDecoder(header);
    private void s68k_update_irq(uint mask) => _bus.UpdateSubIrq(mask);
    public void Dispose() => Unload();
}
