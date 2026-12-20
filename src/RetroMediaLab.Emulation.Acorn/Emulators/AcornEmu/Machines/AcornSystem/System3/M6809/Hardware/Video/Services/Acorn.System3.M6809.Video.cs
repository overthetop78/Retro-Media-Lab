using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Contracts;
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services;
using RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using AcornSystem3M6809VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3.M6809.Hardware.Video.Constants.AcornSystem3M6809VideoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3.M6809.Hardware.Video.Services;

/// <summary>Carte VDU 40 colonnes de cette board Acorn System.</summary>
/// <remarks>L’assemblage fournit l’horloge des caractères. Les adresses proviennent
/// du CRTC existant ; aucune position de curseur n’est inventée à partir du texte.</remarks>
internal sealed partial class AcornSystem3M6809Video
{
    private readonly Crtc6845 _crtc = new(Crtc6845Model.Hd6845S);
    private readonly byte[] _ram;
    private readonly TeletextSaa5050? _teletext;
    private readonly int _ramStart;
    private readonly int _crtcStart;
    private byte[] _drawing = new byte[AcornSystem3M6809VideoConstants.FrameBytes];
    private byte[] _completed = new byte[AcornSystem3M6809VideoConstants.FrameBytes];
    private long _characterClocks;
    private long _fieldStartClock;
    private bool _drawingInterlaced;
    private int _drawingParity;
    private EmulationVideoScanMode _scanMode;

    internal AcornSystem3M6809Video(ReadOnlySpan<byte> characters)
    {
        _ram = new byte[AcornSystem3M6809VideoConstants.TeletextRamBytes];
        _ramStart = AcornSystem3M6809VideoConstants.TeletextRamStart;
        _crtcStart = AcornSystem3M6809VideoConstants.TeletextCrtcStart;
        _teletext = new TeletextSaa5050(characters);
        _crtc.VSyncChanged = _teletext.SetDataEntryWindow;
        _crtc.HSyncChanged = level => _teletext.SetGeneralLineReset(!level);
        _crtc.RasterAddressChanged = SetTeletextRasterAddress;
        ResetTeletextWiring();
    }

    internal long Frame => _crtc.Frame;
    internal bool IsProgrammed => _crtc.IsProgrammed;
    internal int ClocksToLineBoundary => _crtc.ClocksToLineBoundary;
    internal long CompletedFieldClocks { get; private set; }
    internal EmulationVideoScanMode ScanMode => _scanMode;
    internal byte[] CompletedFrame => _completed;

    internal bool Handles(int address) => InRam(address) || CrtcPort(address) >= 0;

    internal byte Read(int address)
    {
        if (InRam(address)) return _ram[address - _ramStart];
        return CrtcPort(address) switch
        {
            0 => _crtc.VSync ? AcornSystem3M6809VideoConstants.VerticalBlankStatus : (byte)0,
            1 => _crtc.Read(),
            _ => byte.MaxValue
        };
    }

    internal void Write(int address, byte value)
    {
        if (InRam(address))
        {
            var index = address - _ramStart;
            _ram[index] = value;
        }
        else if (CrtcPort(address) == 0) _crtc.Select(value);
        else if (CrtcPort(address) == 1) _crtc.Write(value);
    }

    internal void Reset()
    {
        _crtc.Reset();
        _teletext?.Reset();
        ResetTeletextWiring();
        _characterClocks = _fieldStartClock = CompletedFieldClocks = 0;
        _drawingInterlaced = false;
        _drawingParity = 0;
        _scanMode = EmulationVideoScanMode.Progressive;
        Array.Clear(_drawing);
        Array.Clear(_completed);
    }

    internal bool TickCharacter()
    {
        _characterClocks++;
        ClockTeletext();
        var frameStarted = _crtc.Tick();
        if (_crtc.Column == 0) _teletextLineHalfDot = 0;
        if (!frameStarted) return false;
        (_drawing, _completed) = (_completed, _drawing);
        CompletedFieldClocks = _characterClocks - _fieldStartClock;
        _fieldStartClock = _characterClocks;
        _scanMode = !_drawingInterlaced ? EmulationVideoScanMode.Progressive
            : _drawingParity == 0 ? EmulationVideoScanMode.InterlacedEvenField : EmulationVideoScanMode.InterlacedOddField;
        _drawingInterlaced = _crtc.InterlaceVideo;
        _drawingParity = _crtc.RasterAddress & 1;
        Array.Clear(_drawing);
        return true;
    }

    private bool InRam(int address) => address >= _ramStart && address < _ramStart + _ram.Length;

    private int CrtcPort(int address)
    {
        var decoded = address & ~(AcornSystem3M6809VideoConstants.TeletextCrtcMirror);
        return decoded == _crtcStart ? 0 : decoded == _crtcStart + 1 ? 1 : -1;
    }

}
