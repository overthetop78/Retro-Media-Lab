using RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Contracts;
using AtomVideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Hardware.Video.Constants.AtomVideoConstants;
using RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Hardware.Video.Services;

/// <summary>Connexions vidéo Atom et récepteur RGB du MC6847 ; aucun second décodeur de pixels.</summary>
internal sealed partial class AtomVideo : Interfaces.IAtomVideo
{
    private readonly Func<int, byte> _read;
    private readonly Mc6847 _chip;
    private byte[] _drawing = new byte[AtomVideoConstants.FrameBytes];
    private byte[] _completed = new byte[AtomVideoConstants.FrameBytes];
    private Mc6847Mode _controls;
    private static readonly int[] Colours =
    [
        AtomVideoConstants.Black, AtomVideoConstants.Green, AtomVideoConstants.Yellow, AtomVideoConstants.Blue, AtomVideoConstants.Red, AtomVideoConstants.Buff, AtomVideoConstants.Cyan, AtomVideoConstants.Magenta, AtomVideoConstants.Orange,
        AtomVideoConstants.TextDarkGreen, AtomVideoConstants.TextDarkOrange, AtomVideoConstants.TextBrightOrange
    ];

    public AtomVideo(Func<int, byte> read, ReadOnlySpan<byte> characters)
    {
        ArgumentNullException.ThrowIfNull(read);
        _read = read;
        _chip = new(characters);
        _chip.DataRequested = ReadData;
    }

    public byte[] CompletedFrame => _completed;
    public long Frame => _chip.Field;
    public bool FrameSync => _chip.FieldSync;
    /// <summary>Raccordement direct de FS ; Tick ne compare pas les niveaux de synchronisation.</summary>
    public Action<bool>? FrameSyncChanged
    {
        get => _chip.FieldSyncChanged;
        set => _chip.FieldSyncChanged = value;
    }

    public void SetMode(byte value)
    {
        var graphics = (value & AtomVideoConstants.GraphicsSelect) != 0 ? Mc6847Mode.Graphics : Mc6847Mode.None;
        var modes = (Mc6847Mode)(((value >> AtomVideoConstants.GraphicsModeShift) & AtomVideoConstants.GraphicsModeMask) << Mc6847.SignalLayout.GraphicsModeShift);
        _controls = (_controls & Mc6847Mode.ColourSet) | graphics | modes;
        ApplyControls();
    }

    public void SetColorSet(bool value)
    {
        _controls = value ? _controls | Mc6847Mode.ColourSet : _controls & ~Mc6847Mode.ColourSet;
        ApplyControls();
    }

    private void ApplyControls() => _chip.Mode = (_chip.Mode & AtomVideoConstants.DataModeMask) | _controls;

    private void ReadData()
    {
        var address = _chip.Address;
        if (address is null) return;
        var data = _read(address.Value);
        _chip.Data = data;
        var alpha = (data & AtomVideoConstants.SemiGraphicsSelect) != 0 ? Mc6847Mode.Semigraphics | Mc6847Mode.External : Mc6847Mode.None;
        if ((data & AtomVideoConstants.InverseSelect) != 0) alpha |= Mc6847Mode.Inverse;
        _chip.Mode = _controls | alpha;
    }

    public void Reset()
    {
        _controls = Mc6847Mode.None;
        _chip.Reset();
        Array.Clear(_drawing);
        Array.Clear(_completed);
    }

    /// <summary>Une période CLK du VDG, soit deux points ; les demi-cellules ne sont pas dessinées à l’avance.</summary>
    public bool Tick()
    {
        var frame = Frame;
        for (var half = 0; half < Mc6847.SignalLayout.HalfClocksPerClock; half++)
        {
            _chip.SetClock(!_chip.Clock);
            if (_chip.Active)
            {
                var x = _chip.HalfClock - Mc6847.SignalLayout.ActiveHalfClockStart;
                var y = _chip.Scanline - Mc6847.SignalLayout.ActiveLineStart;
                WritePixel(x, y, Colours[(int)_chip.Colour]);
            }
            if (Frame != frame) (_drawing, _completed) = (_completed, _drawing);
        }
        return Frame != frame;
    }

    /// <inheritdoc />
    public void AdvanceClocks(int clocks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(clocks);
        var remaining = (long)clocks * Mc6847.SignalLayout.HalfClocksPerClock;
        while (remaining != 0)
        {
            var start = _chip.HalfClock;
            var count = _chip.TryAdvanceStableHalfClocks((int)Math.Min(remaining, int.MaxValue));
            if (count != 0)
            {
                if (_chip.Active)
                {
                    var offset = ((_chip.Scanline - Mc6847.SignalLayout.ActiveLineStart) * AtomVideoConstants.Width
                        + start + 1 - Mc6847.SignalLayout.ActiveHalfClockStart) * AtomVideoConstants.PixelBytes;
                    System.Runtime.InteropServices.MemoryMarshal.Cast<byte, int>(
                        _drawing.AsSpan(offset, count * AtomVideoConstants.PixelBytes)).Fill(Colours[(int)_chip.Colour]);
                }
                remaining -= count;
                continue;
            }
            var field = Frame;
            _chip.SetClock(!_chip.Clock);
            if (_chip.Active)
                WritePixel(_chip.HalfClock - Mc6847.SignalLayout.ActiveHalfClockStart,
                    _chip.Scanline - Mc6847.SignalLayout.ActiveLineStart, Colours[(int)_chip.Colour]);
            if (Frame != field) (_drawing, _completed) = (_completed, _drawing);
            remaining--;
        }
    }

    private void WritePixel(int x, int y, int colour)
    {
        var offset = (y * AtomVideoConstants.Width + x) * AtomVideoConstants.PixelBytes;
        _drawing[offset] = (byte)(colour & AtomVideoConstants.ColorChannelMask);
        _drawing[offset + 1] = (byte)((colour >> AtomVideoConstants.ColorChannelShift) & AtomVideoConstants.ColorChannelMask);
        _drawing[offset + 2] = (byte)((colour >> AtomVideoConstants.RedChannelShift) & AtomVideoConstants.ColorChannelMask);
    }
}
