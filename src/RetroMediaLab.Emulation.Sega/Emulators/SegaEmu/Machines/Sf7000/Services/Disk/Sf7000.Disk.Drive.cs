using RetroMediaLab.Emulation.Interfaces;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Constants.Sf7000DiskConstants;
using System.IO;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.UPD765A.Services;
using TrackEncodingAttributeKeys = RetroMediaLab.Emulation.Constants.EmulationDiskEncoding;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Disk;

internal sealed partial class Sf7000DiskDrive : IDisposable
{
    private static readonly Dictionary<string, int> s_encoding = new()
    {
        [TrackEncodingAttributeKeys.MfmPhysicalLayout] = 1,
        [TrackEncodingAttributeKeys.RequireCompletePhysicalTrack] = 1
    };

    private readonly IReadOnlyList<bool>?[] _tracks = new IReadOnlyList<bool>?[Cylinders];
    private IEmulationDiskImage? _image;
    private string? _imagePath;
    private readonly uint[]?[] _contextFlux = new uint[]?[Cylinders];
    private ulong _timeTicks;
    private ulong _serialHalfClocks;
    private ulong _eventBaseHalfClocks;
    private ulong _eventBaseTimeTicks;
    private bool _resetAsserted;
    private IEmulationDiskImage? _writingImage;
    private int _writingCylinder;
    private ulong _writeStarted;
    private uint _writePhase;
    private readonly List<uint> _writtenPulses = [];
    private int _cylinder;
    private int _cell;
    private int _cellRemainder;
    private bool _motor;
    private bool _window;
    private ulong _lastMasterTick;
    private ulong _clockRemainder;

    internal Sf7000DiskDrive()
    {
        Controller = new Upd765A(DriveStatus, Step) { DataRate = Upd765DataRate.Kbps250 };
        Controller.WriteEnableChanged = CaptureWriteEnable;
        Controller.WriteDataChanged = CaptureWriteData;
    }

    internal Upd765A Controller { get; }
    internal bool IsReadOnly => _image is null || _image.IsReadOnly;
    internal bool Index => _motor && _image is not null && _cell < IndexCells;

}
