using A4000BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Constants.A4000BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Services;

/// <summary>Adaptation de la carte aux sorties communes, sans ajouter de périphérique absent.</summary>
internal partial class A4000Board
{
    public long? ProcessorClockHz => _cpuClockHz;
    public int? VideoWidth => Width;
    public int? VideoHeight => Height;
    public double? VideoFramesPerSecond => _integrated is null
        ? _vidc.FramesPerSecond
        : _vidc.FramesPerSecond * _integrated.VideoClockHz / A4000BoardConstants.MasterClockHz;
    public double? VideoFrameDurationSeconds => _lastFrameSeconds > 0 ? _lastFrameSeconds : null;
    public int FloppyDriveCount => _floppyDriveCount;
    public int HardDiskDriveCount => _arm250Board?.HardDiskDriveCount ?? (_hardDisk is null ? 0 : A4000BoardConstants.HardDiskDrives);
    public EmulationAudioChannelLayout AudioChannelLayout => EmulationAudioChannelLayout.Stereo;
    public string? NonvolatileMemoryFile => A4000BoardConstants.CmosFile;
    public IEmulatorTapeTransport? TapeTransport => null;
    public bool TapeHasChanges => false;
    public EmulationTapeSignal RecordedTape => throw new NotSupportedException();
    public void InsertTape(EmulationTapeSignal signal, bool writable = false) => throw new NotSupportedException();
    public void MarkTapeSaved() { }
    public void RefreshTapeIndex(EmulationTapeSignal signal) => throw new NotSupportedException();
    public void ConfigureTape(EmulationTapeSettings settings) { }
    public void EjectTape() { }
    public Action<ReadOnlyMemory<byte>>? NetworkFrameTransmitted { get; set; }
    public Action<int>? NetworkPoll { get; set; }
    public bool ReceiveNetworkFrame(ReadOnlySpan<byte> frame, bool validFcs = true) => false;
    public void SetNetworkLine(bool clockPresent, bool clearToSend = true, bool idle = true) { }
    public void SetOption(string key, string value) => throw new ArgumentOutOfRangeException(nameof(key));
}
