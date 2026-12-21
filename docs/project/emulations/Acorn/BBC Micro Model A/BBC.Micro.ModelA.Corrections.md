# BBC Micro Model A — corrections et statut des essais

> **Lot courant : blocs 6502 de 16 instructions, cache conservé à 32 Mio et réutilisation des entrées Common. Code et raccordement appliqués ; build ciblé réussi. Les anciennes propositions expérimentales marquées retirées restent des archives ; elles ne font pas partie du nouveau lot. Les 53,44 FPS sont une mesure antérieure, pas le résultat de ce lot.**

## Pourquoi recalculer tous les signaux CRTC à chaque caractère sans transition ?

> **STATUT DU LOT : NON CONSERVÉ / RETIRÉ DES SOURCES. La décision et les résultats de comparaison sont conservés plus bas.**

Le raccordement appelle `Crtc6845.Tick()` et sept getters après chaque caractère, même dans une séquence MA linéaire sans changement de DE, curseur, raster, ligne ou synchronisation. L'API publique existante `AdvanceLinearCharacters()` qualifie précisément ces intervalles et ne modifie rien si son récepteur retourne false. Le raccordement peut donc mémoriser cet intervalle, continuer chaque lecture RAM et chaque pixel au cycle original, puis appliquer les clocks CRTC qualifiées en un lot. Aucun front de synchronisation n'est franchi en avance ni supprimé.

La board du Model A active explicitement cette capacité dans son service vidéo. Les autres boards conservent leur chemin actuel. Le même raccordement est disponible au Model A en interpréteur et en dynarec : son éventuel gain ne sera pas présenté comme un gain intrinsèque du compilateur natif. Les puces, leurs API et Common/Dynarec ne sont pas modifiés.

Avant une lecture/écriture CRTC ou ULA et avant la capture de l'état, les clocks en attente sont appliquées. RESET et restauration annulent l'intervalle dérivé avant de reconstruire les états canoniques. Le format de sauvegarde reste identique : aucun état différé non appliqué n'est sérialisé.

### Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/Video.cs`

#### Code avant
> **CODE AVANT — référence historique, pas une correction à appliquer.**

```csharp
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Contracts;
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services;
using RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services;
using RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Services;
using VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.VideoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

/// <summary>Carte vidéo BBC : le CRTC, VIDPROC, SAA5050 et leurs connexions restent distincts.</summary>
internal sealed partial class Video
{
    private readonly byte[] _ram;
    private readonly bool _teletextHighBankOnly;
    private readonly Crtc6845 _crtc = new(Crtc6845Model.Hd6845S);
    private readonly TeletextSaa5050 _teletext;
    private readonly BbcVideoUla _ula = new();
    private uint[] _drawing;
    private uint[] _completed;
    private bool _monochrome;
    private int _phase;
    private bool _characterPending;
    private int _scanoutX;
    private int _scanoutLine;
    private bool _scanoutVisible;
    private int _lineMasterDot;

    public int Height { get; }
    public int ScreenWrap { get; set; } = VideoConstants.DefaultScreenWrap;
    public bool Monochrome
    {
        get => _monochrome;
        set
        {
            _monochrome = value;
            _scanoutLookup = value ? MonochromeScanoutLookup : ColourScanoutLookup;
        }
    }
    public Func<int, byte>? ReadMemory { get; set; }
    public bool VSync => _crtcVSync;
    public Action<bool>? VSyncChanged { get; set; }
    public long Frame => _crtc.Frame;

    /// <summary>La carte emprunte la RAM ; ses circuits et tampons lui appartiennent.</summary>
    public Video(byte[] ram, ReadOnlySpan<byte> characters, int height = VideoConstants.Height)
        : this(ram, characters, height, false)
    {
    }

    public Video(byte[] ram, ReadOnlySpan<byte> characters, int height, bool teletextHighBankOnly)
    {
        if (height is not (VideoConstants.Height or VideoConstants.NtscHeight)) throw new ArgumentOutOfRangeException(nameof(height));
        _ram = ram;
        _teletextHighBankOnly = teletextHighBankOnly;
        _teletext = new(characters);
        _crtc.VSyncChanged = ReceiveVerticalSync;
        _crtcVSync = _crtc.VSync;
        Height = height;
        _drawing = new uint[VideoConstants.ScanoutWordsPerLine * Height];
        _completed = new uint[_drawing.Length];
        _previousField = new uint[_drawing.Length];
        Reset();
    }

    public void Reset()
    {
        _crtc.Reset();
        RefreshCrtcSignals();
        _teletext.Reset();
        _ula.Reset();
        ResetTeletextWiring();
        Array.Clear(_drawing);
        Array.Clear(_completed);
        ResetFields();
        _phase = VideoConstants.CpuPhaseMask;
        _scanoutX = _scanoutLine = _lineMasterDot = 0;
        _characterPending = _scanoutVisible = false;
        ScreenWrap = VideoConstants.DefaultScreenWrap;
    }

    public void Select(byte value) => _crtc.Select(value);
    public void WriteRegister(byte value)
    {
        _crtc.Write(value);
        RefreshCrtcSignals();
    }
    public byte ReadRegister() => _crtc.Read();
    public void WriteUla(ushort address, byte value) => _ula.Write(address, value);

    /// <summary>Un cycle CPU 2 MHz : huit périodes 16 MHz, sans dessiner à l'avance la demi-cellule suivante.</summary>
    public void Tick()
    {
        _phase ^= VideoConstants.CpuPhaseMask;
        var fast = _ula.FastCrtc;
        var fetch = fast || _phase == 0;
        var data = PrepareTeletext(fetch);
        if (fetch)
        {
            _characterPending = true;
            _ula.SetCharacterInputs(data, _crtcCursor,
                _crtcDisplayEnabled && (_crtcRaster & VideoConstants.BitmapRasterBlankBit) == 0);
            var width = fast ? VideoConstants.BitmapCellWidth : VideoConstants.WideBitmapCellWidth;
            _scanoutX = _crtcDisplayColumn * width;
            _scanoutLine = _crtcScanline;
            _scanoutVisible = _crtcProgrammed;
        }
        // Huit points 16 MHz contiennent exactement six transitions TR6 :
        // RGB initial, puis échantillons 0,1,2,2,3,4,5. Aucun front n'est supprimé.
        var initialRgb = (uint)_teletext.Rgb;
        var samples = (uint)_teletext.ClockHalfDots(VideoConstants.TeletextHalfDotsPerCpuCycle);
        var teletext = initialRgb |
            ((samples & VideoConstants.TeletextFirstSampleGroupMask) << VideoConstants.ColourBits) |
            (((samples >> VideoConstants.TeletextRepeatedSampleShift) & VideoConstants.ColourMask) << VideoConstants.TeletextRepeatedOutputShift) |
            ((samples >> VideoConstants.TeletextFirstSampleGroupBits) << VideoConstants.TeletextLastOutputGroupShift);
        var output = _ula.ClockMasterPeriods(teletext);
        var selected = _ula.TeletextSelected;
        var left = selected ? _lineMasterDot + 1 - VideoConstants.TeletextViewportMasterDots : _scanoutX;
        _lineMasterDot += VideoConstants.CpuMasterDots;
        _scanoutX += VideoConstants.CpuMasterDots;
        if (_scanoutVisible && (uint)_scanoutLine < Height) WriteScanout(left, _scanoutLine, output);
        if (!_characterPending || (!fast && _phase == 0)) return;
        _characterPending = false;
        var frameStarted = _crtc.Tick();
        RefreshCrtcSignals();
        if (_crtc.Column == 0) _lineMasterDot = 0;
        if (frameStarted && _crtcProgrammed)
        {
            CompleteField();
        }
    }

    /// <summary>Copie immuable de la dernière image terminée.</summary>
    public byte[] Render() => RenderCachedScanout();

}

```

#### Nouveau code complet
> **NON CONSERVÉ — NE PAS APPLIQUER : cette proposition a été retirée de la version à 53,44 FPS.**

```csharp
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Contracts;
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services;
using RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services;
using RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Services;
using VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.VideoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

/// <summary>Carte vidéo BBC : le CRTC, VIDPROC, SAA5050 et leurs connexions restent distincts.</summary>
internal sealed partial class Video
{
    private readonly byte[] _ram;
    private readonly bool _groupedCrtcClocks;
    private readonly bool _teletextHighBankOnly;
    private readonly Crtc6845 _crtc = new(Crtc6845Model.Hd6845S);
    private readonly TeletextSaa5050 _teletext;
    private readonly BbcVideoUla _ula = new();
    private uint[] _drawing;
    private uint[] _completed;
    private bool _monochrome;
    private int _phase;
    private bool _characterPending;
    private int _scanoutX;
    private int _scanoutLine;
    private bool _scanoutVisible;
    private int _lineMasterDot;

    public int Height { get; }
    public int ScreenWrap { get; set; } = VideoConstants.DefaultScreenWrap;
    public bool Monochrome
    {
        get => _monochrome;
        set
        {
            _monochrome = value;
            _scanoutLookup = value ? MonochromeScanoutLookup : ColourScanoutLookup;
        }
    }
    public Func<int, byte>? ReadMemory { get; set; }
    public bool VSync => _crtcVSync;
    public Action<bool>? VSyncChanged { get; set; }
    public long Frame => _crtc.Frame;

    /// <summary>La carte emprunte la RAM ; ses circuits et tampons lui appartiennent.</summary>
    public Video(byte[] ram, ReadOnlySpan<byte> characters, int height = VideoConstants.Height)
        : this(ram, characters, height, false)
    {
    }

    public Video(byte[] ram, ReadOnlySpan<byte> characters, int height, bool teletextHighBankOnly, bool groupedCrtcClocks = false)
    {
        if (height is not (VideoConstants.Height or VideoConstants.NtscHeight)) throw new ArgumentOutOfRangeException(nameof(height));
        _ram = ram;
        _groupedCrtcClocks = groupedCrtcClocks;
        _teletextHighBankOnly = teletextHighBankOnly;
        _teletext = new(characters);
        _crtc.VSyncChanged = ReceiveVerticalSync;
        _crtcVSync = _crtc.VSync;
        Height = height;
        _drawing = new uint[VideoConstants.ScanoutWordsPerLine * Height];
        _completed = new uint[_drawing.Length];
        _previousField = new uint[_drawing.Length];
        Reset();
    }

    public void Reset()
    {
        DiscardLinearCrtc();
        _crtc.Reset();
        RefreshCrtcSignals();
        _teletext.Reset();
        _ula.Reset();
        ResetTeletextWiring();
        Array.Clear(_drawing);
        Array.Clear(_completed);
        ResetFields();
        _phase = VideoConstants.CpuPhaseMask;
        _scanoutX = _scanoutLine = _lineMasterDot = 0;
        _characterPending = _scanoutVisible = false;
        ScreenWrap = VideoConstants.DefaultScreenWrap;
    }

    public void Select(byte value)
    {
        FlushLinearCrtc();
        _crtc.Select(value);
    }
    public void WriteRegister(byte value)
    {
        FlushLinearCrtc();
        _crtc.Write(value);
        RefreshCrtcSignals();
    }
    public byte ReadRegister()
    {
        FlushLinearCrtc();
        return _crtc.Read();
    }
    public void WriteUla(ushort address, byte value)
    {
        FlushLinearCrtc();
        _ula.Write(address, value);
    }

    /// <summary>Un cycle CPU 2 MHz : huit périodes 16 MHz, sans dessiner à l'avance la demi-cellule suivante.</summary>
    public void Tick()
    {
        _phase ^= VideoConstants.CpuPhaseMask;
        var fast = _ula.FastCrtc;
        var fetch = fast || _phase == 0;
        var data = PrepareTeletext(fetch);
        if (fetch)
        {
            _characterPending = true;
            _ula.SetCharacterInputs(data, _crtcCursor,
                _crtcDisplayEnabled && (_crtcRaster & VideoConstants.BitmapRasterBlankBit) == 0);
            var width = fast ? VideoConstants.BitmapCellWidth : VideoConstants.WideBitmapCellWidth;
            _scanoutX = _crtcDisplayColumn * width;
            _scanoutLine = _crtcScanline;
            _scanoutVisible = _crtcProgrammed;
        }
        // Huit points 16 MHz contiennent exactement six transitions TR6 :
        // RGB initial, puis échantillons 0,1,2,2,3,4,5. Aucun front n'est supprimé.
        var initialRgb = (uint)_teletext.Rgb;
        var samples = (uint)_teletext.ClockHalfDots(VideoConstants.TeletextHalfDotsPerCpuCycle);
        var teletext = initialRgb |
            ((samples & VideoConstants.TeletextFirstSampleGroupMask) << VideoConstants.ColourBits) |
            (((samples >> VideoConstants.TeletextRepeatedSampleShift) & VideoConstants.ColourMask) << VideoConstants.TeletextRepeatedOutputShift) |
            ((samples >> VideoConstants.TeletextFirstSampleGroupBits) << VideoConstants.TeletextLastOutputGroupShift);
        var output = _ula.ClockMasterPeriods(teletext);
        var selected = _ula.TeletextSelected;
        var left = selected ? _lineMasterDot + 1 - VideoConstants.TeletextViewportMasterDots : _scanoutX;
        _lineMasterDot += VideoConstants.CpuMasterDots;
        _scanoutX += VideoConstants.CpuMasterDots;
        if (_scanoutVisible && (uint)_scanoutLine < Height) WriteScanout(left, _scanoutLine, output);
        if (!_characterPending || (!fast && _phase == 0)) return;
        _characterPending = false;
        if (_groupedCrtcClocks && TryAdvanceLinearCrtc()) return;
        var frameStarted = _crtc.Tick();
        RefreshCrtcSignals();
        if (_crtc.Column == 0) _lineMasterDot = 0;
        if (frameStarted && _crtcProgrammed)
        {
            CompleteField();
        }
    }

    /// <summary>Copie immuable de la dernière image terminée.</summary>
    public byte[] Render() => RenderCachedScanout();

}

```


### Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/Video.State.cs`

#### Code avant
> **CODE AVANT — référence historique, pas une correction à appliquer.**

```csharp
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;
using VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.VideoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class Video
{
    internal VideoState CaptureState() => new()
    {
        FormatVersion = VideoConstants.StateFormatVersion,
        Height = Height,
        TeletextHighBankOnly = _teletextHighBankOnly,
        ScreenWrap = ScreenWrap,
        Crtc = _crtc.CaptureState(),
        Ula = _ula.CaptureState(),
        Teletext = _teletext.CaptureState(),
        Drawing = (uint[])_drawing.Clone(),
        Completed = (uint[])_completed.Clone(),
        PreviousField = (uint[])_previousField.Clone(),
        CrtcVSync = _crtcVSync,
        CrtcRaster = _crtcRaster,
        CrtcMemoryAddress = _crtcMemoryAddress,
        CrtcDisplayEnabled = _crtcDisplayEnabled,
        CrtcCursor = _crtcCursor,
        CrtcDisplayColumn = _crtcDisplayColumn,
        CrtcScanline = _crtcScanline,
        CrtcProgrammed = _crtcProgrammed,
        Monochrome = _monochrome,
        Phase = _phase,
        CharacterPending = _characterPending,
        ScanoutX = _scanoutX,
        ScanoutLine = _scanoutLine,
        ScanoutVisible = _scanoutVisible,
        LineMasterDot = _lineMasterDot,
        DrawingInterlaced = _drawingInterlaced,
        CompletedInterlaced = _completedInterlaced,
        PreviousFieldValid = _previousFieldValid,
        DrawingParity = _drawingParity,
        CompletedParity = _completedParity,
        TeletextLatchedData = _teletextLatchedData,
        TeletextWindow = _teletextWindow,
        TeletextRasterParity = _teletextRasterParity,
    };

    internal void RestoreState(VideoState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var length = VideoConstants.ScanoutWordsPerLine * Height;
        if (state.FormatVersion != VideoConstants.StateFormatVersion || state.Height != Height
            || state.TeletextHighBankOnly != _teletextHighBankOnly || state.Drawing?.Length != length
            || state.Completed?.Length != length || state.PreviousField?.Length != length)
            throw new ArgumentException(nameof(state));
        // Les contrôles propres aux circuits sont effectués avant de remplacer les tampons.
        _crtc.RestoreState(state.Crtc);
        _ula.RestoreState(state.Ula);
        _teletext.RestoreState(state.Teletext);
        _drawing = (uint[])state.Drawing.Clone();
        _completed = (uint[])state.Completed.Clone();
        _previousField = (uint[])state.PreviousField.Clone();
        ScreenWrap = state.ScreenWrap;
        _crtcVSync = state.CrtcVSync;
        _crtcRaster = state.CrtcRaster;
        _crtcMemoryAddress = state.CrtcMemoryAddress;
        _crtcDisplayEnabled = state.CrtcDisplayEnabled;
        _crtcCursor = state.CrtcCursor;
        _crtcDisplayColumn = state.CrtcDisplayColumn;
        _crtcScanline = state.CrtcScanline;
        _crtcProgrammed = state.CrtcProgrammed;
        _monochrome = state.Monochrome;
        _phase = state.Phase;
        _characterPending = state.CharacterPending;
        _scanoutX = state.ScanoutX;
        _scanoutLine = state.ScanoutLine;
        _scanoutVisible = state.ScanoutVisible;
        _lineMasterDot = state.LineMasterDot;
        _drawingInterlaced = state.DrawingInterlaced;
        _completedInterlaced = state.CompletedInterlaced;
        _previousFieldValid = state.PreviousFieldValid;
        _drawingParity = state.DrawingParity;
        _completedParity = state.CompletedParity;
        _teletextLatchedData = state.TeletextLatchedData;
        _teletextWindow = state.TeletextWindow;
        _teletextRasterParity = state.TeletextRasterParity;
        _scanoutLookup = _monochrome ? MonochromeScanoutLookup : ColourScanoutLookup;
        // Le cache de présentation est dérivé ; le prochain Render le reconstruit.
        _renderedWords = [];
        _renderedPixels = [];
    }
}
```

#### Nouveau code complet
> **NON CONSERVÉ — NE PAS APPLIQUER : cette proposition a été retirée de la version à 53,44 FPS.**

```csharp
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;
using VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.VideoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class Video
{
    internal VideoState CaptureState()
    {
        FlushLinearCrtc();
        return new()
    {
        FormatVersion = VideoConstants.StateFormatVersion,
        Height = Height,
        TeletextHighBankOnly = _teletextHighBankOnly,
        ScreenWrap = ScreenWrap,
        Crtc = _crtc.CaptureState(),
        Ula = _ula.CaptureState(),
        Teletext = _teletext.CaptureState(),
        Drawing = (uint[])_drawing.Clone(),
        Completed = (uint[])_completed.Clone(),
        PreviousField = (uint[])_previousField.Clone(),
        CrtcVSync = _crtcVSync,
        CrtcRaster = _crtcRaster,
        CrtcMemoryAddress = _crtcMemoryAddress,
        CrtcDisplayEnabled = _crtcDisplayEnabled,
        CrtcCursor = _crtcCursor,
        CrtcDisplayColumn = _crtcDisplayColumn,
        CrtcScanline = _crtcScanline,
        CrtcProgrammed = _crtcProgrammed,
        Monochrome = _monochrome,
        Phase = _phase,
        CharacterPending = _characterPending,
        ScanoutX = _scanoutX,
        ScanoutLine = _scanoutLine,
        ScanoutVisible = _scanoutVisible,
        LineMasterDot = _lineMasterDot,
        DrawingInterlaced = _drawingInterlaced,
        CompletedInterlaced = _completedInterlaced,
        PreviousFieldValid = _previousFieldValid,
        DrawingParity = _drawingParity,
        CompletedParity = _completedParity,
        TeletextLatchedData = _teletextLatchedData,
        TeletextWindow = _teletextWindow,
        TeletextRasterParity = _teletextRasterParity,
        };
    }

    internal void RestoreState(VideoState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var length = VideoConstants.ScanoutWordsPerLine * Height;
        if (state.FormatVersion != VideoConstants.StateFormatVersion || state.Height != Height
            || state.TeletextHighBankOnly != _teletextHighBankOnly || state.Drawing?.Length != length
            || state.Completed?.Length != length || state.PreviousField?.Length != length)
            throw new ArgumentException(nameof(state));
        // Les contrôles propres aux circuits sont effectués avant de remplacer les tampons.
        DiscardLinearCrtc();
        _crtc.RestoreState(state.Crtc);
        _ula.RestoreState(state.Ula);
        _teletext.RestoreState(state.Teletext);
        _drawing = (uint[])state.Drawing.Clone();
        _completed = (uint[])state.Completed.Clone();
        _previousField = (uint[])state.PreviousField.Clone();
        ScreenWrap = state.ScreenWrap;
        _crtcVSync = state.CrtcVSync;
        _crtcRaster = state.CrtcRaster;
        _crtcMemoryAddress = state.CrtcMemoryAddress;
        _crtcDisplayEnabled = state.CrtcDisplayEnabled;
        _crtcCursor = state.CrtcCursor;
        _crtcDisplayColumn = state.CrtcDisplayColumn;
        _crtcScanline = state.CrtcScanline;
        _crtcProgrammed = state.CrtcProgrammed;
        _monochrome = state.Monochrome;
        _phase = state.Phase;
        _characterPending = state.CharacterPending;
        _scanoutX = state.ScanoutX;
        _scanoutLine = state.ScanoutLine;
        _scanoutVisible = state.ScanoutVisible;
        _lineMasterDot = state.LineMasterDot;
        _drawingInterlaced = state.DrawingInterlaced;
        _completedInterlaced = state.CompletedInterlaced;
        _previousFieldValid = state.PreviousFieldValid;
        _drawingParity = state.DrawingParity;
        _completedParity = state.CompletedParity;
        _teletextLatchedData = state.TeletextLatchedData;
        _teletextWindow = state.TeletextWindow;
        _teletextRasterParity = state.TeletextRasterParity;
        _scanoutLookup = _monochrome ? MonochromeScanoutLookup : ColourScanoutLookup;
        // Le cache de présentation est dérivé ; le prochain Render le reconstruit.
        _renderedWords = [];
        _renderedPixels = [];
    }
}
```


### Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/BbcMicro.ModelA.Board.cs`

#### Code avant
> **CODE AVANT — référence historique, pas une correction à appliquer.**

```csharp
using BbcAudio = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Audio;
using BbcHardwareConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants;
using RetroMediaLab.Chips.Network.Motorola.M6800.Chip6854.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Enums;
using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Services;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;
using TapeConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.TapeConstants;
using BbcTapeFunctions = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Functions.TapeFunctions;
using DiskConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.DiskConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

/// <summary>BBC Micro Model A motherboard and its installed expansions.</summary>
internal sealed partial class BbcMicroModelABoard : ICpuBus, IAcornMachine
{
    private readonly byte[] _ram;
    private readonly MemoryExtension _memoryExtension;
    private readonly byte[] _mos;
    private readonly SidewaysRoms _roms;
    private readonly Disks _disks;
    private readonly Winchester _winchester;
    private long _winchesterWakeTick = long.MaxValue;
    private readonly Econet _econet;
    private readonly bool _econetClockEnabled;
    private readonly Via6522 _via = new();
    private readonly Via6522? _userVia;
    private readonly UserPortPointer? _pointer;
    private long _pointerWakeTick = long.MaxValue;
    private readonly Adc7002? _adc;
    private long _adcWakeTick = long.MaxValue;
    private byte _fireInputs = Io.OpenInputs;
    private readonly Keyboard _keyboard = new();
    private readonly BbcAudio _audio = new();
    private readonly Acia6850 _acia = new(TapeConstants.CpuClock, TapeConstants.ExternalAciaClock);
    private readonly Serial _serial;
    private readonly Tape _tape;
    private bool _tapeClockRequired;
    private byte _latch = 255;
    private byte _soundDataBus = byte.MaxValue;
    private int _keyboardColumn;
    private long _ticks, _nextFrame;
    private readonly int _cyclesPerFrame;
    private readonly Func<bool> _framePending;
    private bool _break;
    internal Cpu6502 Cpu { get; }
    // Ces lignes conservent les niveaux par défaut du bus BBC : RDY/DBE hauts,
    // SO/RESET inactifs ; SYNC n'a pas de récepteur sur cet assemblage.
    public CpuBusControlSignals ControlSignals =>
        CpuBusControlSignals.None;
    public long? ProcessorClockHz => BbcMicroModelConstants.CpuFrequencyHz;
    internal Video Video { get; }
    public int? VideoHeight => Video.OutputHeight;
    public EmulationVideoScanMode VideoScanMode => Video.ScanMode;
    public bool SupportsPointerCapture => _pointer is not null;
    public bool Irq => _interruptSources != BbcInterruptSources.None;
    public bool Nmi => _nmiSources != BbcNmiSources.None;
    public Action<ReadOnlyMemory<byte>>? NetworkFrameTransmitted { get => _econet.FrameTransmitted; set => _econet.FrameTransmitted = value; }
    public Action<int>? NetworkPoll { get; set; }
    public bool ReceiveNetworkFrame(ReadOnlySpan<byte> frame, bool validFcs = true) => _econet.Receive(frame, validFcs);
    public void SetNetworkLine(bool clockPresent, bool clearToSend = true, bool idle = true) => _econet.SetLine(clockPresent, clearToSend, idle);
    public int FloppyDriveCount => StorageConstants.DriveCount;
    public int HardDiskDriveCount => StorageConstants.HardDiskCount;
    public void AttachFloppy(int index, IEmulationDiskImage? image) => _disks.Attach(index, image);
    public bool FloppyActive(int index) => _disks.Active(index);
    public bool FloppyMotor(int index) => _disks.Motor(index);
    public bool FloppyReading(int index) => _disks.Reading(index);
    public bool FloppyWriting(int index) => _disks.Writing(index);
    public long FloppySeekSteps(int index) => _disks.SeekSteps(index);
    public long FloppyReadBytes(int index) => _disks.ReadBytes(index);
    public long FloppyWrittenBytes(int index) => _disks.WrittenBytes(index);
    public void ConfigureFloppySpeed(int index, int percent) => _disks.SetSpeed(index, percent);
    public void AttachHardDisk(int unit, IEmulationDiskImage? image) => _winchester.Attach(unit, image);
    public bool HardDiskActive(int unit) => _winchester.Active(unit);
    public bool HardDiskMotor(int unit) => _winchester.Motor(unit);
    public bool HardDiskWriting(int unit) => _winchester.Writing(unit);
    public long HardDiskSeekCount(int unit) => _winchester.SeekCount(unit);
    public long HardDiskReadBlocks(int unit) => _winchester.ReadBlocks(unit);
    public long HardDiskWrittenBlocks(int unit) => _winchester.WrittenBlocks(unit);
    public void ConfigureHardDisk(int unit, int latencyMilliseconds, int speedPercent, int? writeLatencyMilliseconds = null) => _winchester.Configure(unit, latencyMilliseconds, speedPercent, writeLatencyMilliseconds);
    public IEmulatorTapeTransport TapeTransport => _tape;
    public void InsertTape(EmulationTapeSignal signal, bool writable = false) => _tape.Insert(signal, writable);
    public bool TapeHasChanges => _tape.HasChanges;
    public EmulationTapeSignal RecordedTape => _tape.RecordedSignal;
    public void MarkTapeSaved() => _tape.MarkSaved();
    public void RefreshTapeIndex(EmulationTapeSignal signal) => _tape.RefreshIndex(signal);
    public void ConfigureTape(EmulationTapeSettings settings) => _tape.Configure(settings);
    public void EjectTape() => _tape.Eject();

    internal BbcMicroModelABoard(ReadOnlySpan<byte> mos, ReadOnlySpan<byte> basic, int memoryBytes = (int)BbcMicroModelConstants.SixteenKibibytes, ReadOnlySpan<byte> characters = default, bool diskInterface = false, IReadOnlyDictionary<int, byte[]>? optionRoms = null, bool wd1770 = false, bool winchesterInterface = false, bool econetInterface = false, int econetStation = 1, int econetCyclesPerByte = Mc6854.DefaultCyclesPerByte, MemoryExtensionSettings? memoryExtension = null, SidewaysExpansionSettings? sidewaysExpansion = null, bool expandedIo = false, EmulationVideoStandard videoStandard = EmulationVideoStandard.Pal, bool userPortPointer = false, bool? analogInterface = null)
    {
        if (mos.Length != BbcMicroFirmwareConstants.BankSize || basic.Length != BbcMicroFirmwareConstants.BankSize) throw new ArgumentException("MOS et BASIC doivent chacun contenir 16 384 octets.");
        if (memoryBytes != BbcMicroModelConstants.SixteenKibibytes && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        memoryExtension ??= new(MemoryExtensionConstants.None);
        if (memoryExtension.Enabled && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        _ram = new byte[memoryBytes];
        _memoryExtension = new(memoryExtension);
        _deferredReadCycles = !memoryExtension.Enabled && !econetInterface;
        _mos = mos.ToArray();
        _roms = new SidewaysRoms(basic, optionRoms, sidewaysExpansion);
        _disks = new Disks(diskInterface, wd1770);
        _winchester = new Winchester(winchesterInterface, () => _ticks)
        {
            NextClockEventChanged = next => _winchesterWakeTick = next ?? long.MaxValue
        };
        _econetClockEnabled = econetInterface;
        _econet = new Econet(econetInterface, econetStation, econetCyclesPerByte);
        if (videoStandard is not (EmulationVideoStandard.Pal or EmulationVideoStandard.Ntsc)) throw new ArgumentOutOfRangeException(nameof(videoStandard));
        _cyclesPerFrame = videoStandard == EmulationVideoStandard.Ntsc ? BbcMicroModelConstants.NtscCyclesPerFrame : BbcMicroModelConstants.CyclesPerFrame;
        _nextFrame = _cyclesPerFrame;
        _framePending = () => _ticks < _nextFrame - 1;
        Video = new Video(_ram, characters, videoStandard == EmulationVideoStandard.Ntsc ? BbcHardwareConstants.VideoConstants.NtscHeight : BbcHardwareConstants.VideoConstants.Height, teletextHighBankOnly: false);
        Video.VSyncChanged = _via.SetCa1;
        _serial = new Serial(_acia);
        _tape = new Tape(_serial)
        {
            ClockRequiredChanged = required => _tapeClockRequired = required
        };
        _via.ReadPortA = () => (_latch & 8) == 0 ? _keyboard.Read(_via.OutputA) : byte.MaxValue;
        _userVia = expandedIo ? new Via6522() : null;
        _userVia?.SetPb6(true);
        if (userPortPointer)
        {
            if (_userVia is null) throw new ArgumentException(nameof(userPortPointer));
            _pointer = new UserPortPointer(false, _userVia.SetCb1, _userVia.SetCb2)
            {
                NextSignalChanged = next => _pointerWakeTick = next ?? long.MaxValue
            };
            _userVia.ReadPortB = () => _pointer.PortB;
            _pointer.Pb6Changed = _userVia.SetPb6;
            _userVia.SetPb6((_pointer.PortB & 0x40) != 0);
        }
        _adc = (analogInterface ?? expandedIo) ? new Adc7002(_via.SetCb1) : null;
        if (_adc is not null) _adc.NextClockEventChanged = next => _adcWakeTick = next ?? long.MaxValue;
        UpdateAnalogInputs(EmulationInputSnapshot.Empty.Controllers);
        _via.ReadPortB = () => (_adc is null ? null : (byte?)_fireInputs) ?? Io.OpenInputs;
        // Les boutons analogiques occupent PB4/PB5 ; PB6 reste haut.
        _via.SetPb6(true);
        _via.WritePortB = WriteLatch;
        _via.PortAPinsChanged = value =>
        {
            _soundDataBus = value;
            _audio.SetBus(value, (_latch & Io.SoundWriteEnableMask) == 0);
        };
        Cpu = new Cpu6502(this);
        ConnectInterrupts();
        Reset(true);
    }
    public void Reset(bool cold)
    {
        CompleteViaBusCycle();
        if (cold)
        {
            Array.Clear(_ram);
            _via.Reset();
            _userVia?.Reset();
            _pointer?.SynchronizePins();
            _adc?.AdvanceTo(_ticks);
            _adc?.Reset();
            Video.Reset();
            _via.SetCa1(Video.VSync);
            _audio.Reset();
            _tape.ResetHardware();
            _roms.Reset();
            _latch = byte.MaxValue;
            _soundDataBus = byte.MaxValue;
            _audio.SetBus(_soundDataBus, writeEnabled: false);
        }
        _memoryExtension.Reset(cold);
        _disks.Reset();
        _winchester.Reset();
        _econet.Reset();
        Cpu.Reset();
    }
    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _keyboard.SetInput(snapshot.Keys, snapshot.HostCharacters);
        UpdateAnalogInputs(snapshot.Controllers);
        _pointer?.SetInput(snapshot.Pointer, _ticks);
        if (_keyboard.BreakPressed && !_break) Reset(false);
        _break = _keyboard.BreakPressed;
    }
    /// <summary>Change le raccordement vidéo sans réinitialiser les registres, la RAM ou le programme exécuté.</summary>
    public void SetOption(string key, string value)
    {
        if (TryConfigure6502Execution(key, value)) return;
        if (key != EmulatorConstants.VideoOutput
            || !EmulatorConstants.VideoOutputs.Contains(value, StringComparer.Ordinal))
            throw new ArgumentOutOfRangeException(nameof(key));
        Video.Monochrome = value == EmulatorConstants.MonochromeOutput;
    }
    public byte[] RunFrame()
    {
        // Les commandes hôtes sont sérialisées entre les frames : le mode de chargement
        // ne change pas dans cette boucle. La lecture matérielle n'a aucun appel MOS à intercepter.
        if (_tape.Settings.Mode == EmulationTapePlaybackMode.Direct)
        {
            while (_ticks < _nextFrame) { if (!BbcTapeFunctions.TryDirectLoad(Cpu, this, _tape)) Cpu.Step(); }
        }
        else if (Cpu.UseDynarec)
        {
            Cpu.RunInstructionsWhile(_framePending);
            while (_ticks < _nextFrame) Cpu.Step();
        }
        else while (_ticks < _nextFrame) Cpu.Step();
        CompleteViaBusCycle();
        _nextFrame += _cyclesPerFrame;
        return Video.Render();
    }
    /// <summary>La carte remet ses échantillons au cœur ; le Common possède la sortie audio physique.</summary>
    public short[] DrainAudio() => _audio.DrainSamples();
    public void Tick()
    {
        CompleteViaBusCycle();
        _ticks++;
        if ((_ticks & 127) == 0) NetworkPoll?.Invoke(128);
        _audio.Tick();
        if (_tapeClockRequired) _tape.Tick();
        else _serial.Tick();
        if (_ticks >= _adcWakeTick) _adc!.AdvanceTo(_ticks);
        if (_ticks >= _pointerWakeTick) _pointer!.AdvanceTo(_ticks);
        _disks.Tick();
        if (_ticks >= _winchesterWakeTick) _winchesterWakeTick = _winchester.AdvanceTo(_ticks);
        if (_econetClockEnabled) _econet.Tick();
        Video.Tick();
        ClockVia();
        if ((_ticks & Io.ViaPhaseMask) == Io.ViaTrailingPhase)
        {
            if ((_latch & 8) != 0) _keyboardColumn = (_keyboardColumn + 1) & 15;
            else _keyboardColumn = _via.OutputA & 15;
            _via.SetKeyboardLine(_keyboard.ColumnPressed(_keyboardColumn));
        }
    }
    private byte ReadBus(ushort address)
    {
        if (address < MemoryExtensionConstants.RamEnd) return _memoryExtension.Read(address, _ram);
        if (address < 0xc000) return _roms.Read(address);
        if (address < 0xfc00 || address >= 0xff00) return _mos[address & 0x3fff];
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) return _winchester.Read(address);
        if (address < 0xfe00) return 255;
        if (address < 0xfe08) return (address & 1) != 0 ? Video.ReadRegister() : (byte)0;
        if (address < 0xfe10) return _acia.Read((address & 1) != 0);
        if (address < 0xfe18) return _tape.ReadUla();
        if (address < 0xfe20) return _econet.ReadStation();
        if (address < 0xfe28) { _econet.EnableNmi(); return 0xfe; }
        if (address is >= 0xfe40 and < 0xfe60) return _via.Read(address & 15);
        if (address is >= Io.UserViaStart and < Io.UserViaEnd) return _userVia?.Read(address & Io.UserViaRegisterMask) ?? Io.UnconnectedBus;
        if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            return _adc?.Read(address & Io.RegisterMask) ?? Io.UnconnectedBus;
        }
        if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) return _disks.Read(address);
        if (address is >= 0xfea0 and < 0xfec0) return _econet.Read(address);
        return 0xfe;
    }
    private void WriteBus(ushort address, byte value)
    {
        if (address < MemoryExtensionConstants.RamEnd)
        {
            _memoryExtension.Write(address, value, _ram);
            return;
        }
        if (address < MemoryExtensionConstants.RamEnd + BbcMicroFirmwareConstants.BankSize) { _roms.Write(address, value); return; }
        if (_memoryExtension.Control(address)) return;
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) { _winchester.Write(address, value); return; }
        if (address is >= 0xfe00 and < 0xfe08)
        {
            if ((address & 1) == 0) Video.Select(value); else Video.WriteRegister(value);
        }
        else if (address is >= 0xfe08 and < 0xfe10) _acia.Write((address & 1) != 0, value);
        else if (address is >= 0xfe10 and < 0xfe18) _tape.WriteUla(value);
        else if (address is >= 0xfe18 and < 0xfe20) _econet.DisableNmi();
        else if (address is >= 0xfe20 and < 0xfe30) Video.WriteUla(address, value);
        else if (address is >= DiskConstants.RomSelectStart and < DiskConstants.RomSelectEnd)
        {
            _roms.Select(value);
        }
        else if (address is >= 0xfe40 and < 0xfe60) _via.Write(address & 15, value);
        else if (address is >= Io.UserViaStart and < Io.UserViaEnd) _userVia?.Write(address & Io.UserViaRegisterMask, value);
        else if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            _adc?.Write(address & Io.RegisterMask, value);
        }
        else if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) _disks.Write(address, value);
        else if (address is >= 0xfea0 and < 0xfec0) _econet.Write(address, value);
    }
    /// <summary>PB0–PB2 désignent la sortie du verrou ; PB3 fournit le niveau à mémoriser.</summary>
    private void WriteLatch(byte value)
    {
        var mask = 1 << (value & 7);
        _latch = (value & 8) != 0 ? (byte)(_latch | mask) : (byte)(_latch & ~mask);
        // IC32 sortie 0 : validation active basse du PSG sur le bus lent PA0–PA7.
        _audio.SetBus(_soundDataBus, (_latch & Io.SoundWriteEnableMask) == 0);
        Video.ScreenWrap = ((_latch >> 4) & 3) switch { 0 => 0x4000, 1 => 0x6000, 2 => 0x3000, _ => 0x5800 };
    }
    private void UpdateAnalogInputs(IReadOnlyList<EmulationControllerState> controllers)
    {
        _fireInputs = Io.OpenInputs;
        if (_adc is null) return;
        _adc.AdvanceTo(_ticks);
        var fireMask = 1u << EmulationSdk.InputProcessing.ControllerButtonIndex(EmulationControllerCommandIds.A);
        for (var index = 0; index < Io.ControllerCount; index++)
        {
            var controller = index < controllers.Count ? controllers[index] : EmulationControllerState.Empty;
            _adc.SetChannel(index * Io.AxesPerController, (ushort)(short.MaxValue - controller.LeftX));
            _adc.SetChannel(index * Io.AxesPerController + 1, (ushort)(short.MaxValue - controller.LeftY));
            if ((controller.Buttons & fireMask) != 0) _fireInputs &= (byte)~(Io.FirstFireLine << index);
        }
    }
}

```

#### Nouveau code complet
> **NON CONSERVÉ — NE PAS APPLIQUER : cette proposition a été retirée de la version à 53,44 FPS.**

```csharp
using BbcAudio = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Audio;
using BbcHardwareConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants;
using RetroMediaLab.Chips.Network.Motorola.M6800.Chip6854.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Enums;
using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Services;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;
using TapeConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.TapeConstants;
using BbcTapeFunctions = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Functions.TapeFunctions;
using DiskConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.DiskConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

/// <summary>BBC Micro Model A motherboard and its installed expansions.</summary>
internal sealed partial class BbcMicroModelABoard : ICpuBus, IAcornMachine
{
    private readonly byte[] _ram;
    private readonly MemoryExtension _memoryExtension;
    private readonly byte[] _mos;
    private readonly SidewaysRoms _roms;
    private readonly Disks _disks;
    private readonly Winchester _winchester;
    private long _winchesterWakeTick = long.MaxValue;
    private readonly Econet _econet;
    private readonly bool _econetClockEnabled;
    private readonly Via6522 _via = new();
    private readonly Via6522? _userVia;
    private readonly UserPortPointer? _pointer;
    private long _pointerWakeTick = long.MaxValue;
    private readonly Adc7002? _adc;
    private long _adcWakeTick = long.MaxValue;
    private byte _fireInputs = Io.OpenInputs;
    private readonly Keyboard _keyboard = new();
    private readonly BbcAudio _audio = new();
    private readonly Acia6850 _acia = new(TapeConstants.CpuClock, TapeConstants.ExternalAciaClock);
    private readonly Serial _serial;
    private readonly Tape _tape;
    private bool _tapeClockRequired;
    private byte _latch = 255;
    private byte _soundDataBus = byte.MaxValue;
    private int _keyboardColumn;
    private long _ticks, _nextFrame;
    private readonly int _cyclesPerFrame;
    private readonly Func<bool> _framePending;
    private bool _break;
    internal Cpu6502 Cpu { get; }
    // Ces lignes conservent les niveaux par défaut du bus BBC : RDY/DBE hauts,
    // SO/RESET inactifs ; SYNC n'a pas de récepteur sur cet assemblage.
    public CpuBusControlSignals ControlSignals =>
        CpuBusControlSignals.None;
    public long? ProcessorClockHz => BbcMicroModelConstants.CpuFrequencyHz;
    internal Video Video { get; }
    public int? VideoHeight => Video.OutputHeight;
    public EmulationVideoScanMode VideoScanMode => Video.ScanMode;
    public bool SupportsPointerCapture => _pointer is not null;
    public bool Irq => _interruptSources != BbcInterruptSources.None;
    public bool Nmi => _nmiSources != BbcNmiSources.None;
    public Action<ReadOnlyMemory<byte>>? NetworkFrameTransmitted { get => _econet.FrameTransmitted; set => _econet.FrameTransmitted = value; }
    public Action<int>? NetworkPoll { get; set; }
    public bool ReceiveNetworkFrame(ReadOnlySpan<byte> frame, bool validFcs = true) => _econet.Receive(frame, validFcs);
    public void SetNetworkLine(bool clockPresent, bool clearToSend = true, bool idle = true) => _econet.SetLine(clockPresent, clearToSend, idle);
    public int FloppyDriveCount => StorageConstants.DriveCount;
    public int HardDiskDriveCount => StorageConstants.HardDiskCount;
    public void AttachFloppy(int index, IEmulationDiskImage? image) => _disks.Attach(index, image);
    public bool FloppyActive(int index) => _disks.Active(index);
    public bool FloppyMotor(int index) => _disks.Motor(index);
    public bool FloppyReading(int index) => _disks.Reading(index);
    public bool FloppyWriting(int index) => _disks.Writing(index);
    public long FloppySeekSteps(int index) => _disks.SeekSteps(index);
    public long FloppyReadBytes(int index) => _disks.ReadBytes(index);
    public long FloppyWrittenBytes(int index) => _disks.WrittenBytes(index);
    public void ConfigureFloppySpeed(int index, int percent) => _disks.SetSpeed(index, percent);
    public void AttachHardDisk(int unit, IEmulationDiskImage? image) => _winchester.Attach(unit, image);
    public bool HardDiskActive(int unit) => _winchester.Active(unit);
    public bool HardDiskMotor(int unit) => _winchester.Motor(unit);
    public bool HardDiskWriting(int unit) => _winchester.Writing(unit);
    public long HardDiskSeekCount(int unit) => _winchester.SeekCount(unit);
    public long HardDiskReadBlocks(int unit) => _winchester.ReadBlocks(unit);
    public long HardDiskWrittenBlocks(int unit) => _winchester.WrittenBlocks(unit);
    public void ConfigureHardDisk(int unit, int latencyMilliseconds, int speedPercent, int? writeLatencyMilliseconds = null) => _winchester.Configure(unit, latencyMilliseconds, speedPercent, writeLatencyMilliseconds);
    public IEmulatorTapeTransport TapeTransport => _tape;
    public void InsertTape(EmulationTapeSignal signal, bool writable = false) => _tape.Insert(signal, writable);
    public bool TapeHasChanges => _tape.HasChanges;
    public EmulationTapeSignal RecordedTape => _tape.RecordedSignal;
    public void MarkTapeSaved() => _tape.MarkSaved();
    public void RefreshTapeIndex(EmulationTapeSignal signal) => _tape.RefreshIndex(signal);
    public void ConfigureTape(EmulationTapeSettings settings) => _tape.Configure(settings);
    public void EjectTape() => _tape.Eject();

    internal BbcMicroModelABoard(ReadOnlySpan<byte> mos, ReadOnlySpan<byte> basic, int memoryBytes = (int)BbcMicroModelConstants.SixteenKibibytes, ReadOnlySpan<byte> characters = default, bool diskInterface = false, IReadOnlyDictionary<int, byte[]>? optionRoms = null, bool wd1770 = false, bool winchesterInterface = false, bool econetInterface = false, int econetStation = 1, int econetCyclesPerByte = Mc6854.DefaultCyclesPerByte, MemoryExtensionSettings? memoryExtension = null, SidewaysExpansionSettings? sidewaysExpansion = null, bool expandedIo = false, EmulationVideoStandard videoStandard = EmulationVideoStandard.Pal, bool userPortPointer = false, bool? analogInterface = null)
    {
        if (mos.Length != BbcMicroFirmwareConstants.BankSize || basic.Length != BbcMicroFirmwareConstants.BankSize) throw new ArgumentException("MOS et BASIC doivent chacun contenir 16 384 octets.");
        if (memoryBytes != BbcMicroModelConstants.SixteenKibibytes && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        memoryExtension ??= new(MemoryExtensionConstants.None);
        if (memoryExtension.Enabled && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        _ram = new byte[memoryBytes];
        _memoryExtension = new(memoryExtension);
        _deferredReadCycles = !memoryExtension.Enabled && !econetInterface;
        _mos = mos.ToArray();
        _roms = new SidewaysRoms(basic, optionRoms, sidewaysExpansion);
        _disks = new Disks(diskInterface, wd1770);
        _winchester = new Winchester(winchesterInterface, () => _ticks)
        {
            NextClockEventChanged = next => _winchesterWakeTick = next ?? long.MaxValue
        };
        _econetClockEnabled = econetInterface;
        _econet = new Econet(econetInterface, econetStation, econetCyclesPerByte);
        if (videoStandard is not (EmulationVideoStandard.Pal or EmulationVideoStandard.Ntsc)) throw new ArgumentOutOfRangeException(nameof(videoStandard));
        _cyclesPerFrame = videoStandard == EmulationVideoStandard.Ntsc ? BbcMicroModelConstants.NtscCyclesPerFrame : BbcMicroModelConstants.CyclesPerFrame;
        _nextFrame = _cyclesPerFrame;
        _framePending = () => _ticks < _nextFrame - 1;
        Video = new Video(_ram, characters, videoStandard == EmulationVideoStandard.Ntsc ? BbcHardwareConstants.VideoConstants.NtscHeight : BbcHardwareConstants.VideoConstants.Height, teletextHighBankOnly: false, groupedCrtcClocks: true);
        Video.VSyncChanged = _via.SetCa1;
        _serial = new Serial(_acia);
        _tape = new Tape(_serial)
        {
            ClockRequiredChanged = required => _tapeClockRequired = required
        };
        _via.ReadPortA = () => (_latch & 8) == 0 ? _keyboard.Read(_via.OutputA) : byte.MaxValue;
        _userVia = expandedIo ? new Via6522() : null;
        _userVia?.SetPb6(true);
        if (userPortPointer)
        {
            if (_userVia is null) throw new ArgumentException(nameof(userPortPointer));
            _pointer = new UserPortPointer(false, _userVia.SetCb1, _userVia.SetCb2)
            {
                NextSignalChanged = next => _pointerWakeTick = next ?? long.MaxValue
            };
            _userVia.ReadPortB = () => _pointer.PortB;
            _pointer.Pb6Changed = _userVia.SetPb6;
            _userVia.SetPb6((_pointer.PortB & 0x40) != 0);
        }
        _adc = (analogInterface ?? expandedIo) ? new Adc7002(_via.SetCb1) : null;
        if (_adc is not null) _adc.NextClockEventChanged = next => _adcWakeTick = next ?? long.MaxValue;
        UpdateAnalogInputs(EmulationInputSnapshot.Empty.Controllers);
        _via.ReadPortB = () => (_adc is null ? null : (byte?)_fireInputs) ?? Io.OpenInputs;
        // Les boutons analogiques occupent PB4/PB5 ; PB6 reste haut.
        _via.SetPb6(true);
        _via.WritePortB = WriteLatch;
        _via.PortAPinsChanged = value =>
        {
            _soundDataBus = value;
            _audio.SetBus(value, (_latch & Io.SoundWriteEnableMask) == 0);
        };
        Cpu = new Cpu6502(this);
        ConnectInterrupts();
        Reset(true);
    }
    public void Reset(bool cold)
    {
        CompleteViaBusCycle();
        if (cold)
        {
            Array.Clear(_ram);
            _via.Reset();
            _userVia?.Reset();
            _pointer?.SynchronizePins();
            _adc?.AdvanceTo(_ticks);
            _adc?.Reset();
            Video.Reset();
            _via.SetCa1(Video.VSync);
            _audio.Reset();
            _tape.ResetHardware();
            _roms.Reset();
            _latch = byte.MaxValue;
            _soundDataBus = byte.MaxValue;
            _audio.SetBus(_soundDataBus, writeEnabled: false);
        }
        _memoryExtension.Reset(cold);
        _disks.Reset();
        _winchester.Reset();
        _econet.Reset();
        Cpu.Reset();
    }
    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _keyboard.SetInput(snapshot.Keys, snapshot.HostCharacters);
        UpdateAnalogInputs(snapshot.Controllers);
        _pointer?.SetInput(snapshot.Pointer, _ticks);
        if (_keyboard.BreakPressed && !_break) Reset(false);
        _break = _keyboard.BreakPressed;
    }
    /// <summary>Change le raccordement vidéo sans réinitialiser les registres, la RAM ou le programme exécuté.</summary>
    public void SetOption(string key, string value)
    {
        if (TryConfigure6502Execution(key, value)) return;
        if (key != EmulatorConstants.VideoOutput
            || !EmulatorConstants.VideoOutputs.Contains(value, StringComparer.Ordinal))
            throw new ArgumentOutOfRangeException(nameof(key));
        Video.Monochrome = value == EmulatorConstants.MonochromeOutput;
    }
    public byte[] RunFrame()
    {
        // Les commandes hôtes sont sérialisées entre les frames : le mode de chargement
        // ne change pas dans cette boucle. La lecture matérielle n'a aucun appel MOS à intercepter.
        if (_tape.Settings.Mode == EmulationTapePlaybackMode.Direct)
        {
            while (_ticks < _nextFrame) { if (!BbcTapeFunctions.TryDirectLoad(Cpu, this, _tape)) Cpu.Step(); }
        }
        else if (Cpu.UseDynarec)
        {
            Cpu.RunInstructionsWhile(_framePending);
            while (_ticks < _nextFrame) Cpu.Step();
        }
        else while (_ticks < _nextFrame) Cpu.Step();
        CompleteViaBusCycle();
        _nextFrame += _cyclesPerFrame;
        return Video.Render();
    }
    /// <summary>La carte remet ses échantillons au cœur ; le Common possède la sortie audio physique.</summary>
    public short[] DrainAudio() => _audio.DrainSamples();
    public void Tick()
    {
        CompleteViaBusCycle();
        _ticks++;
        if ((_ticks & 127) == 0) NetworkPoll?.Invoke(128);
        _audio.Tick();
        if (_tapeClockRequired) _tape.Tick();
        else _serial.Tick();
        if (_ticks >= _adcWakeTick) _adc!.AdvanceTo(_ticks);
        if (_ticks >= _pointerWakeTick) _pointer!.AdvanceTo(_ticks);
        _disks.Tick();
        if (_ticks >= _winchesterWakeTick) _winchesterWakeTick = _winchester.AdvanceTo(_ticks);
        if (_econetClockEnabled) _econet.Tick();
        Video.Tick();
        ClockVia();
        if ((_ticks & Io.ViaPhaseMask) == Io.ViaTrailingPhase)
        {
            if ((_latch & 8) != 0) _keyboardColumn = (_keyboardColumn + 1) & 15;
            else _keyboardColumn = _via.OutputA & 15;
            _via.SetKeyboardLine(_keyboard.ColumnPressed(_keyboardColumn));
        }
    }
    private byte ReadBus(ushort address)
    {
        if (address < MemoryExtensionConstants.RamEnd) return _memoryExtension.Read(address, _ram);
        if (address < 0xc000) return _roms.Read(address);
        if (address < 0xfc00 || address >= 0xff00) return _mos[address & 0x3fff];
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) return _winchester.Read(address);
        if (address < 0xfe00) return 255;
        if (address < 0xfe08) return (address & 1) != 0 ? Video.ReadRegister() : (byte)0;
        if (address < 0xfe10) return _acia.Read((address & 1) != 0);
        if (address < 0xfe18) return _tape.ReadUla();
        if (address < 0xfe20) return _econet.ReadStation();
        if (address < 0xfe28) { _econet.EnableNmi(); return 0xfe; }
        if (address is >= 0xfe40 and < 0xfe60) return _via.Read(address & 15);
        if (address is >= Io.UserViaStart and < Io.UserViaEnd) return _userVia?.Read(address & Io.UserViaRegisterMask) ?? Io.UnconnectedBus;
        if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            return _adc?.Read(address & Io.RegisterMask) ?? Io.UnconnectedBus;
        }
        if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) return _disks.Read(address);
        if (address is >= 0xfea0 and < 0xfec0) return _econet.Read(address);
        return 0xfe;
    }
    private void WriteBus(ushort address, byte value)
    {
        if (address < MemoryExtensionConstants.RamEnd)
        {
            _memoryExtension.Write(address, value, _ram);
            return;
        }
        if (address < MemoryExtensionConstants.RamEnd + BbcMicroFirmwareConstants.BankSize) { _roms.Write(address, value); return; }
        if (_memoryExtension.Control(address)) return;
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) { _winchester.Write(address, value); return; }
        if (address is >= 0xfe00 and < 0xfe08)
        {
            if ((address & 1) == 0) Video.Select(value); else Video.WriteRegister(value);
        }
        else if (address is >= 0xfe08 and < 0xfe10) _acia.Write((address & 1) != 0, value);
        else if (address is >= 0xfe10 and < 0xfe18) _tape.WriteUla(value);
        else if (address is >= 0xfe18 and < 0xfe20) _econet.DisableNmi();
        else if (address is >= 0xfe20 and < 0xfe30) Video.WriteUla(address, value);
        else if (address is >= DiskConstants.RomSelectStart and < DiskConstants.RomSelectEnd)
        {
            _roms.Select(value);
        }
        else if (address is >= 0xfe40 and < 0xfe60) _via.Write(address & 15, value);
        else if (address is >= Io.UserViaStart and < Io.UserViaEnd) _userVia?.Write(address & Io.UserViaRegisterMask, value);
        else if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            _adc?.Write(address & Io.RegisterMask, value);
        }
        else if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) _disks.Write(address, value);
        else if (address is >= 0xfea0 and < 0xfec0) _econet.Write(address, value);
    }
    /// <summary>PB0–PB2 désignent la sortie du verrou ; PB3 fournit le niveau à mémoriser.</summary>
    private void WriteLatch(byte value)
    {
        var mask = 1 << (value & 7);
        _latch = (value & 8) != 0 ? (byte)(_latch | mask) : (byte)(_latch & ~mask);
        // IC32 sortie 0 : validation active basse du PSG sur le bus lent PA0–PA7.
        _audio.SetBus(_soundDataBus, (_latch & Io.SoundWriteEnableMask) == 0);
        Video.ScreenWrap = ((_latch >> 4) & 3) switch { 0 => 0x4000, 1 => 0x6000, 2 => 0x3000, _ => 0x5800 };
    }
    private void UpdateAnalogInputs(IReadOnlyList<EmulationControllerState> controllers)
    {
        _fireInputs = Io.OpenInputs;
        if (_adc is null) return;
        _adc.AdvanceTo(_ticks);
        var fireMask = 1u << EmulationSdk.InputProcessing.ControllerButtonIndex(EmulationControllerCommandIds.A);
        for (var index = 0; index < Io.ControllerCount; index++)
        {
            var controller = index < controllers.Count ? controllers[index] : EmulationControllerState.Empty;
            _adc.SetChannel(index * Io.AxesPerController, (ushort)(short.MaxValue - controller.LeftX));
            _adc.SetChannel(index * Io.AxesPerController + 1, (ushort)(short.MaxValue - controller.LeftY));
            if ((controller.Buttons & fireMask) != 0) _fireInputs &= (byte)~(Io.FirstFireLine << index);
        }
    }
}

```


### Nouveau fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/Video.Crtc.Linear.cs`

> **NON CONSERVÉ — NE PAS APPLIQUER : cette proposition a été retirée de la version à 53,44 FPS.**

```csharp
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class Video
{
    private Func<int, int, bool>? _linearCrtcProbe;
    private int _linearCrtcRemaining;
    private int _linearCrtcPending;

    private bool QualifyLinearCrtc(int firstAddress, int count)
    {
        _linearCrtcRemaining = count;
        return false;
    }

    private bool TryAdvanceLinearCrtc()
    {
        if (_linearCrtcRemaining == 0)
        {
            _linearCrtcProbe ??= QualifyLinearCrtc;
            _crtc.AdvanceLinearCharacters(int.MaxValue, _linearCrtcProbe);
        }
        if (_linearCrtcRemaining == 0) return false;
        _linearCrtcPending++;
        _linearCrtcRemaining--;
        _crtcMemoryAddress++;
        _crtcDisplayColumn++;
        if (_linearCrtcRemaining == 0) FlushLinearCrtc();
        return true;
    }

    private void FlushLinearCrtc()
    {
        int pending = _linearCrtcPending;
        DiscardLinearCrtc();
        if (pending == 0) return;
        if (pending == 1)
        {
            if (_crtc.Tick()) throw new InvalidOperationException();
        }
        else if (_crtc.AdvanceLinearCharacters(pending, static (_, _) => true) != pending)
        {
            throw new InvalidOperationException();
        }
        RefreshCrtcSignals();
    }

    private void DiscardLinearCrtc()
    {
        _linearCrtcPending = 0;
        _linearCrtcRemaining = 0;
    }
}
```


### Révision après les passages B1 / A1 / B2

B1 donne 46,698 FPS, A1 48,885 FPS, B2 48,782 FPS. Aucun gain du premier lot n'est démontré. Un coût supplémentaire est présent dans son chemin : il tente de qualifier une fenêtre CRTC même lorsque DE est inactif ou que le curseur est actif, alors que le chemin scalaire doit déjà traiter ces limites. Le raccordement peut éviter ces requêtes de qualification sur ces caractères à partir des niveaux qu'il possède déjà. Le prochain passage détermine si cette économie suffit ; le lot sera retiré si le gain reste absent.

Ancienne condition :
> **CODE AVANT — référence historique, pas une correction à appliquer.**

```csharp
        if (_groupedCrtcClocks && TryAdvanceLinearCrtc()) return;
```

Nouveau code complet de `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/Video.cs` :
> **NON CONSERVÉ — NE PAS APPLIQUER : cette proposition a été retirée de la version à 53,44 FPS.**

```csharp
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Contracts;
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services;
using RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services;
using RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Services;
using VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.VideoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

/// <summary>Carte vidéo BBC : le CRTC, VIDPROC, SAA5050 et leurs connexions restent distincts.</summary>
internal sealed partial class Video
{
    private readonly byte[] _ram;
    private readonly bool _groupedCrtcClocks;
    private readonly bool _teletextHighBankOnly;
    private readonly Crtc6845 _crtc = new(Crtc6845Model.Hd6845S);
    private readonly TeletextSaa5050 _teletext;
    private readonly BbcVideoUla _ula = new();
    private uint[] _drawing;
    private uint[] _completed;
    private bool _monochrome;
    private int _phase;
    private bool _characterPending;
    private int _scanoutX;
    private int _scanoutLine;
    private bool _scanoutVisible;
    private int _lineMasterDot;

    public int Height { get; }
    public int ScreenWrap { get; set; } = VideoConstants.DefaultScreenWrap;
    public bool Monochrome
    {
        get => _monochrome;
        set
        {
            _monochrome = value;
            _scanoutLookup = value ? MonochromeScanoutLookup : ColourScanoutLookup;
        }
    }
    public Func<int, byte>? ReadMemory { get; set; }
    public bool VSync => _crtcVSync;
    public Action<bool>? VSyncChanged { get; set; }
    public long Frame => _crtc.Frame;

    /// <summary>La carte emprunte la RAM ; ses circuits et tampons lui appartiennent.</summary>
    public Video(byte[] ram, ReadOnlySpan<byte> characters, int height = VideoConstants.Height)
        : this(ram, characters, height, false)
    {
    }

    public Video(byte[] ram, ReadOnlySpan<byte> characters, int height, bool teletextHighBankOnly, bool groupedCrtcClocks = false)
    {
        if (height is not (VideoConstants.Height or VideoConstants.NtscHeight)) throw new ArgumentOutOfRangeException(nameof(height));
        _ram = ram;
        _groupedCrtcClocks = groupedCrtcClocks;
        _teletextHighBankOnly = teletextHighBankOnly;
        _teletext = new(characters);
        _crtc.VSyncChanged = ReceiveVerticalSync;
        _crtcVSync = _crtc.VSync;
        Height = height;
        _drawing = new uint[VideoConstants.ScanoutWordsPerLine * Height];
        _completed = new uint[_drawing.Length];
        _previousField = new uint[_drawing.Length];
        Reset();
    }

    public void Reset()
    {
        DiscardLinearCrtc();
        _crtc.Reset();
        RefreshCrtcSignals();
        _teletext.Reset();
        _ula.Reset();
        ResetTeletextWiring();
        Array.Clear(_drawing);
        Array.Clear(_completed);
        ResetFields();
        _phase = VideoConstants.CpuPhaseMask;
        _scanoutX = _scanoutLine = _lineMasterDot = 0;
        _characterPending = _scanoutVisible = false;
        ScreenWrap = VideoConstants.DefaultScreenWrap;
    }

    public void Select(byte value)
    {
        FlushLinearCrtc();
        _crtc.Select(value);
    }
    public void WriteRegister(byte value)
    {
        FlushLinearCrtc();
        _crtc.Write(value);
        RefreshCrtcSignals();
    }
    public byte ReadRegister()
    {
        FlushLinearCrtc();
        return _crtc.Read();
    }
    public void WriteUla(ushort address, byte value)
    {
        FlushLinearCrtc();
        _ula.Write(address, value);
    }

    /// <summary>Un cycle CPU 2 MHz : huit périodes 16 MHz, sans dessiner à l'avance la demi-cellule suivante.</summary>
    public void Tick()
    {
        _phase ^= VideoConstants.CpuPhaseMask;
        var fast = _ula.FastCrtc;
        var fetch = fast || _phase == 0;
        var data = PrepareTeletext(fetch);
        if (fetch)
        {
            _characterPending = true;
            _ula.SetCharacterInputs(data, _crtcCursor,
                _crtcDisplayEnabled && (_crtcRaster & VideoConstants.BitmapRasterBlankBit) == 0);
            var width = fast ? VideoConstants.BitmapCellWidth : VideoConstants.WideBitmapCellWidth;
            _scanoutX = _crtcDisplayColumn * width;
            _scanoutLine = _crtcScanline;
            _scanoutVisible = _crtcProgrammed;
        }
        // Huit points 16 MHz contiennent exactement six transitions TR6 :
        // RGB initial, puis échantillons 0,1,2,2,3,4,5. Aucun front n'est supprimé.
        var initialRgb = (uint)_teletext.Rgb;
        var samples = (uint)_teletext.ClockHalfDots(VideoConstants.TeletextHalfDotsPerCpuCycle);
        var teletext = initialRgb |
            ((samples & VideoConstants.TeletextFirstSampleGroupMask) << VideoConstants.ColourBits) |
            (((samples >> VideoConstants.TeletextRepeatedSampleShift) & VideoConstants.ColourMask) << VideoConstants.TeletextRepeatedOutputShift) |
            ((samples >> VideoConstants.TeletextFirstSampleGroupBits) << VideoConstants.TeletextLastOutputGroupShift);
        var output = _ula.ClockMasterPeriods(teletext);
        var selected = _ula.TeletextSelected;
        var left = selected ? _lineMasterDot + 1 - VideoConstants.TeletextViewportMasterDots : _scanoutX;
        _lineMasterDot += VideoConstants.CpuMasterDots;
        _scanoutX += VideoConstants.CpuMasterDots;
        if (_scanoutVisible && (uint)_scanoutLine < Height) WriteScanout(left, _scanoutLine, output);
        if (!_characterPending || (!fast && _phase == 0)) return;
        _characterPending = false;
        if (_groupedCrtcClocks && _crtcDisplayEnabled && !_crtcCursor && TryAdvanceLinearCrtc()) return;
        var frameStarted = _crtc.Tick();
        RefreshCrtcSignals();
        if (_crtc.Column == 0) _lineMasterDot = 0;
        if (frameStarted && _crtcProgrammed)
        {
            CompleteField();
        }
    }

    /// <summary>Copie immuable de la dernière image terminée.</summary>
    public byte[] Render() => RenderCachedScanout();

}

```


### Décision du lot CRTC linéaire : retrait

| Version Debug dynarec | FPS | Écart au contrôle A1 |
| --- | ---: | ---: |
| A1 : contrôle conservé | 48,885 | — |
| B1 : qualification à chaque caractère | 46,698 | −4,47 % |
| B2 : répétition du même candidat | 48,782 | −0,21 % |
| C1 : qualification limitée aux caractères affichés sans curseur | 49,248 | +0,74 % |

Le lot n'apporte pas de gain significatif démontré et est retiré. Le premier candidat avait 64 états complets concordants et des fenêtres différées observées sur les 32 captures de chaque moteur. La version filtrée possède aussi 64 états complets concordants ; son assertion de couverture a cependant échoué parce que les observations étaient effectuées seulement en fin de frame, hors de ses fenêtres affichées. Ce relevé nul ne prouve pas une absence d'exécution de ce chemin. Aucune couverture en milieu de ligne de cette variante n'a été mesurée : le candidat n'est donc pas présenté comme validé exhaustivement. Aucune nouvelle variante de détail n'est poursuivie pour un écart inférieur à 1 %.

Les sources vidéo, la board et le banc antérieurs sont restaurés. Tous les codes proposés restent dans le document jusqu'au commit. Les chiffres ci-dessus ne modifient pas le tableau FPS de référence.

## Pourquoi rejouer les deux fronts VIA pendant un intervalle sans effet observable ?

> **STATUT DU LOT : NON CONSERVÉ / RETIRÉ DES SOURCES. La décision et les résultats de comparaison sont conservés plus bas.**

Le raccordement peut cumuler les periodes PH2 completes qualifiees par le VIA, strictement avant sa prochaine frontiere. Le VIA reste en phase haute pendant cet intervalle derive ; une demi-periode descendante en attente est conservee separement. Avant une lecture/ecriture VIA, un changement CA1/CA2, une capture, un RESET ou un nouvel input hote, les periodes ecoulees et l'eventuel front descendant sont appliques dans leur ordre original. Le front descendant du transfert de bus courant reste toujours apres ce transfert.

L'activation est limitee au Model A sans VIA utilisateur, ADC ou pointeur : toutes les entrees du VIA systeme de cet assemblage sont donc routees par la carte. Les configurations avec ces extensions conservent leurs fronts ordinaires. L'absence de changement du niveau clavier evite aussi de rappeler SetCa2 avec la meme valeur. Le temps machine, le CPU, les autres peripheriques et les interruptions ne sont pas avances en avance ni supprimes. Common/Dynarec est inchange. Le code est experimental jusqu'aux controles d'etat et mesures.

### Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/BbcMicro.ModelA.Board.cs`

#### Avant
> **CODE AVANT — référence historique, pas une correction à appliquer.**

```csharp
using BbcAudio = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Audio;
using BbcHardwareConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants;
using RetroMediaLab.Chips.Network.Motorola.M6800.Chip6854.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Enums;
using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Services;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;
using TapeConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.TapeConstants;
using BbcTapeFunctions = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Functions.TapeFunctions;
using DiskConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.DiskConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

/// <summary>BBC Micro Model A motherboard and its installed expansions.</summary>
internal sealed partial class BbcMicroModelABoard : ICpuBus, IAcornMachine
{
    private readonly byte[] _ram;
    private readonly MemoryExtension _memoryExtension;
    private readonly byte[] _mos;
    private readonly SidewaysRoms _roms;
    private readonly Disks _disks;
    private readonly Winchester _winchester;
    private long _winchesterWakeTick = long.MaxValue;
    private readonly Econet _econet;
    private readonly bool _econetClockEnabled;
    private readonly Via6522 _via = new();
    private readonly Via6522? _userVia;
    private readonly UserPortPointer? _pointer;
    private long _pointerWakeTick = long.MaxValue;
    private readonly Adc7002? _adc;
    private long _adcWakeTick = long.MaxValue;
    private byte _fireInputs = Io.OpenInputs;
    private readonly Keyboard _keyboard = new();
    private readonly BbcAudio _audio = new();
    private readonly Acia6850 _acia = new(TapeConstants.CpuClock, TapeConstants.ExternalAciaClock);
    private readonly Serial _serial;
    private readonly Tape _tape;
    private bool _tapeClockRequired;
    private byte _latch = 255;
    private byte _soundDataBus = byte.MaxValue;
    private int _keyboardColumn;
    private long _ticks, _nextFrame;
    private readonly int _cyclesPerFrame;
    private readonly Func<bool> _framePending;
    private bool _break;
    internal Cpu6502 Cpu { get; }
    // Ces lignes conservent les niveaux par défaut du bus BBC : RDY/DBE hauts,
    // SO/RESET inactifs ; SYNC n'a pas de récepteur sur cet assemblage.
    public CpuBusControlSignals ControlSignals =>
        CpuBusControlSignals.None;
    public long? ProcessorClockHz => BbcMicroModelConstants.CpuFrequencyHz;
    internal Video Video { get; }
    public int? VideoHeight => Video.OutputHeight;
    public EmulationVideoScanMode VideoScanMode => Video.ScanMode;
    public bool SupportsPointerCapture => _pointer is not null;
    public bool Irq => _interruptSources != BbcInterruptSources.None;
    public bool Nmi => _nmiSources != BbcNmiSources.None;
    public Action<ReadOnlyMemory<byte>>? NetworkFrameTransmitted { get => _econet.FrameTransmitted; set => _econet.FrameTransmitted = value; }
    public Action<int>? NetworkPoll { get; set; }
    public bool ReceiveNetworkFrame(ReadOnlySpan<byte> frame, bool validFcs = true) => _econet.Receive(frame, validFcs);
    public void SetNetworkLine(bool clockPresent, bool clearToSend = true, bool idle = true) => _econet.SetLine(clockPresent, clearToSend, idle);
    public int FloppyDriveCount => StorageConstants.DriveCount;
    public int HardDiskDriveCount => StorageConstants.HardDiskCount;
    public void AttachFloppy(int index, IEmulationDiskImage? image) => _disks.Attach(index, image);
    public bool FloppyActive(int index) => _disks.Active(index);
    public bool FloppyMotor(int index) => _disks.Motor(index);
    public bool FloppyReading(int index) => _disks.Reading(index);
    public bool FloppyWriting(int index) => _disks.Writing(index);
    public long FloppySeekSteps(int index) => _disks.SeekSteps(index);
    public long FloppyReadBytes(int index) => _disks.ReadBytes(index);
    public long FloppyWrittenBytes(int index) => _disks.WrittenBytes(index);
    public void ConfigureFloppySpeed(int index, int percent) => _disks.SetSpeed(index, percent);
    public void AttachHardDisk(int unit, IEmulationDiskImage? image) => _winchester.Attach(unit, image);
    public bool HardDiskActive(int unit) => _winchester.Active(unit);
    public bool HardDiskMotor(int unit) => _winchester.Motor(unit);
    public bool HardDiskWriting(int unit) => _winchester.Writing(unit);
    public long HardDiskSeekCount(int unit) => _winchester.SeekCount(unit);
    public long HardDiskReadBlocks(int unit) => _winchester.ReadBlocks(unit);
    public long HardDiskWrittenBlocks(int unit) => _winchester.WrittenBlocks(unit);
    public void ConfigureHardDisk(int unit, int latencyMilliseconds, int speedPercent, int? writeLatencyMilliseconds = null) => _winchester.Configure(unit, latencyMilliseconds, speedPercent, writeLatencyMilliseconds);
    public IEmulatorTapeTransport TapeTransport => _tape;
    public void InsertTape(EmulationTapeSignal signal, bool writable = false) => _tape.Insert(signal, writable);
    public bool TapeHasChanges => _tape.HasChanges;
    public EmulationTapeSignal RecordedTape => _tape.RecordedSignal;
    public void MarkTapeSaved() => _tape.MarkSaved();
    public void RefreshTapeIndex(EmulationTapeSignal signal) => _tape.RefreshIndex(signal);
    public void ConfigureTape(EmulationTapeSettings settings) => _tape.Configure(settings);
    public void EjectTape() => _tape.Eject();

    internal BbcMicroModelABoard(ReadOnlySpan<byte> mos, ReadOnlySpan<byte> basic, int memoryBytes = (int)BbcMicroModelConstants.SixteenKibibytes, ReadOnlySpan<byte> characters = default, bool diskInterface = false, IReadOnlyDictionary<int, byte[]>? optionRoms = null, bool wd1770 = false, bool winchesterInterface = false, bool econetInterface = false, int econetStation = 1, int econetCyclesPerByte = Mc6854.DefaultCyclesPerByte, MemoryExtensionSettings? memoryExtension = null, SidewaysExpansionSettings? sidewaysExpansion = null, bool expandedIo = false, EmulationVideoStandard videoStandard = EmulationVideoStandard.Pal, bool userPortPointer = false, bool? analogInterface = null)
    {
        if (mos.Length != BbcMicroFirmwareConstants.BankSize || basic.Length != BbcMicroFirmwareConstants.BankSize) throw new ArgumentException("MOS et BASIC doivent chacun contenir 16 384 octets.");
        if (memoryBytes != BbcMicroModelConstants.SixteenKibibytes && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        memoryExtension ??= new(MemoryExtensionConstants.None);
        if (memoryExtension.Enabled && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        _ram = new byte[memoryBytes];
        _memoryExtension = new(memoryExtension);
        _deferredReadCycles = !memoryExtension.Enabled && !econetInterface;
        _mos = mos.ToArray();
        _roms = new SidewaysRoms(basic, optionRoms, sidewaysExpansion);
        _disks = new Disks(diskInterface, wd1770);
        _winchester = new Winchester(winchesterInterface, () => _ticks)
        {
            NextClockEventChanged = next => _winchesterWakeTick = next ?? long.MaxValue
        };
        _econetClockEnabled = econetInterface;
        _econet = new Econet(econetInterface, econetStation, econetCyclesPerByte);
        if (videoStandard is not (EmulationVideoStandard.Pal or EmulationVideoStandard.Ntsc)) throw new ArgumentOutOfRangeException(nameof(videoStandard));
        _cyclesPerFrame = videoStandard == EmulationVideoStandard.Ntsc ? BbcMicroModelConstants.NtscCyclesPerFrame : BbcMicroModelConstants.CyclesPerFrame;
        _nextFrame = _cyclesPerFrame;
        _framePending = () => _ticks < _nextFrame - 1;
        Video = new Video(_ram, characters, videoStandard == EmulationVideoStandard.Ntsc ? BbcHardwareConstants.VideoConstants.NtscHeight : BbcHardwareConstants.VideoConstants.Height, teletextHighBankOnly: false);
        Video.VSyncChanged = _via.SetCa1;
        _serial = new Serial(_acia);
        _tape = new Tape(_serial)
        {
            ClockRequiredChanged = required => _tapeClockRequired = required
        };
        _via.ReadPortA = () => (_latch & 8) == 0 ? _keyboard.Read(_via.OutputA) : byte.MaxValue;
        _userVia = expandedIo ? new Via6522() : null;
        _userVia?.SetPb6(true);
        if (userPortPointer)
        {
            if (_userVia is null) throw new ArgumentException(nameof(userPortPointer));
            _pointer = new UserPortPointer(false, _userVia.SetCb1, _userVia.SetCb2)
            {
                NextSignalChanged = next => _pointerWakeTick = next ?? long.MaxValue
            };
            _userVia.ReadPortB = () => _pointer.PortB;
            _pointer.Pb6Changed = _userVia.SetPb6;
            _userVia.SetPb6((_pointer.PortB & 0x40) != 0);
        }
        _adc = (analogInterface ?? expandedIo) ? new Adc7002(_via.SetCb1) : null;
        if (_adc is not null) _adc.NextClockEventChanged = next => _adcWakeTick = next ?? long.MaxValue;
        UpdateAnalogInputs(EmulationInputSnapshot.Empty.Controllers);
        _via.ReadPortB = () => (_adc is null ? null : (byte?)_fireInputs) ?? Io.OpenInputs;
        // Les boutons analogiques occupent PB4/PB5 ; PB6 reste haut.
        _via.SetPb6(true);
        _via.WritePortB = WriteLatch;
        _via.PortAPinsChanged = value =>
        {
            _soundDataBus = value;
            _audio.SetBus(value, (_latch & Io.SoundWriteEnableMask) == 0);
        };
        Cpu = new Cpu6502(this);
        ConnectInterrupts();
        Reset(true);
    }
    public void Reset(bool cold)
    {
        CompleteViaBusCycle();
        if (cold)
        {
            Array.Clear(_ram);
            _via.Reset();
            _userVia?.Reset();
            _pointer?.SynchronizePins();
            _adc?.AdvanceTo(_ticks);
            _adc?.Reset();
            Video.Reset();
            _via.SetCa1(Video.VSync);
            _audio.Reset();
            _tape.ResetHardware();
            _roms.Reset();
            _latch = byte.MaxValue;
            _soundDataBus = byte.MaxValue;
            _audio.SetBus(_soundDataBus, writeEnabled: false);
        }
        _memoryExtension.Reset(cold);
        _disks.Reset();
        _winchester.Reset();
        _econet.Reset();
        Cpu.Reset();
    }
    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _keyboard.SetInput(snapshot.Keys, snapshot.HostCharacters);
        UpdateAnalogInputs(snapshot.Controllers);
        _pointer?.SetInput(snapshot.Pointer, _ticks);
        if (_keyboard.BreakPressed && !_break) Reset(false);
        _break = _keyboard.BreakPressed;
    }
    /// <summary>Change le raccordement vidéo sans réinitialiser les registres, la RAM ou le programme exécuté.</summary>
    public void SetOption(string key, string value)
    {
        if (TryConfigure6502Execution(key, value)) return;
        if (key != EmulatorConstants.VideoOutput
            || !EmulatorConstants.VideoOutputs.Contains(value, StringComparer.Ordinal))
            throw new ArgumentOutOfRangeException(nameof(key));
        Video.Monochrome = value == EmulatorConstants.MonochromeOutput;
    }
    public byte[] RunFrame()
    {
        // Les commandes hôtes sont sérialisées entre les frames : le mode de chargement
        // ne change pas dans cette boucle. La lecture matérielle n'a aucun appel MOS à intercepter.
        if (_tape.Settings.Mode == EmulationTapePlaybackMode.Direct)
        {
            while (_ticks < _nextFrame) { if (!BbcTapeFunctions.TryDirectLoad(Cpu, this, _tape)) Cpu.Step(); }
        }
        else if (Cpu.UseDynarec)
        {
            Cpu.RunInstructionsWhile(_framePending);
            while (_ticks < _nextFrame) Cpu.Step();
        }
        else while (_ticks < _nextFrame) Cpu.Step();
        CompleteViaBusCycle();
        _nextFrame += _cyclesPerFrame;
        return Video.Render();
    }
    /// <summary>La carte remet ses échantillons au cœur ; le Common possède la sortie audio physique.</summary>
    public short[] DrainAudio() => _audio.DrainSamples();
    public void Tick()
    {
        CompleteViaBusCycle();
        _ticks++;
        if ((_ticks & 127) == 0) NetworkPoll?.Invoke(128);
        _audio.Tick();
        if (_tapeClockRequired) _tape.Tick();
        else _serial.Tick();
        if (_ticks >= _adcWakeTick) _adc!.AdvanceTo(_ticks);
        if (_ticks >= _pointerWakeTick) _pointer!.AdvanceTo(_ticks);
        _disks.Tick();
        if (_ticks >= _winchesterWakeTick) _winchesterWakeTick = _winchester.AdvanceTo(_ticks);
        if (_econetClockEnabled) _econet.Tick();
        Video.Tick();
        ClockVia();
        if ((_ticks & Io.ViaPhaseMask) == Io.ViaTrailingPhase)
        {
            if ((_latch & 8) != 0) _keyboardColumn = (_keyboardColumn + 1) & 15;
            else _keyboardColumn = _via.OutputA & 15;
            _via.SetKeyboardLine(_keyboard.ColumnPressed(_keyboardColumn));
        }
    }
    private byte ReadBus(ushort address)
    {
        if (address < MemoryExtensionConstants.RamEnd) return _memoryExtension.Read(address, _ram);
        if (address < 0xc000) return _roms.Read(address);
        if (address < 0xfc00 || address >= 0xff00) return _mos[address & 0x3fff];
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) return _winchester.Read(address);
        if (address < 0xfe00) return 255;
        if (address < 0xfe08) return (address & 1) != 0 ? Video.ReadRegister() : (byte)0;
        if (address < 0xfe10) return _acia.Read((address & 1) != 0);
        if (address < 0xfe18) return _tape.ReadUla();
        if (address < 0xfe20) return _econet.ReadStation();
        if (address < 0xfe28) { _econet.EnableNmi(); return 0xfe; }
        if (address is >= 0xfe40 and < 0xfe60) return _via.Read(address & 15);
        if (address is >= Io.UserViaStart and < Io.UserViaEnd) return _userVia?.Read(address & Io.UserViaRegisterMask) ?? Io.UnconnectedBus;
        if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            return _adc?.Read(address & Io.RegisterMask) ?? Io.UnconnectedBus;
        }
        if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) return _disks.Read(address);
        if (address is >= 0xfea0 and < 0xfec0) return _econet.Read(address);
        return 0xfe;
    }
    private void WriteBus(ushort address, byte value)
    {
        if (address < MemoryExtensionConstants.RamEnd)
        {
            _memoryExtension.Write(address, value, _ram);
            return;
        }
        if (address < MemoryExtensionConstants.RamEnd + BbcMicroFirmwareConstants.BankSize) { _roms.Write(address, value); return; }
        if (_memoryExtension.Control(address)) return;
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) { _winchester.Write(address, value); return; }
        if (address is >= 0xfe00 and < 0xfe08)
        {
            if ((address & 1) == 0) Video.Select(value); else Video.WriteRegister(value);
        }
        else if (address is >= 0xfe08 and < 0xfe10) _acia.Write((address & 1) != 0, value);
        else if (address is >= 0xfe10 and < 0xfe18) _tape.WriteUla(value);
        else if (address is >= 0xfe18 and < 0xfe20) _econet.DisableNmi();
        else if (address is >= 0xfe20 and < 0xfe30) Video.WriteUla(address, value);
        else if (address is >= DiskConstants.RomSelectStart and < DiskConstants.RomSelectEnd)
        {
            _roms.Select(value);
        }
        else if (address is >= 0xfe40 and < 0xfe60) _via.Write(address & 15, value);
        else if (address is >= Io.UserViaStart and < Io.UserViaEnd) _userVia?.Write(address & Io.UserViaRegisterMask, value);
        else if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            _adc?.Write(address & Io.RegisterMask, value);
        }
        else if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) _disks.Write(address, value);
        else if (address is >= 0xfea0 and < 0xfec0) _econet.Write(address, value);
    }
    /// <summary>PB0–PB2 désignent la sortie du verrou ; PB3 fournit le niveau à mémoriser.</summary>
    private void WriteLatch(byte value)
    {
        var mask = 1 << (value & 7);
        _latch = (value & 8) != 0 ? (byte)(_latch | mask) : (byte)(_latch & ~mask);
        // IC32 sortie 0 : validation active basse du PSG sur le bus lent PA0–PA7.
        _audio.SetBus(_soundDataBus, (_latch & Io.SoundWriteEnableMask) == 0);
        Video.ScreenWrap = ((_latch >> 4) & 3) switch { 0 => 0x4000, 1 => 0x6000, 2 => 0x3000, _ => 0x5800 };
    }
    private void UpdateAnalogInputs(IReadOnlyList<EmulationControllerState> controllers)
    {
        _fireInputs = Io.OpenInputs;
        if (_adc is null) return;
        _adc.AdvanceTo(_ticks);
        var fireMask = 1u << EmulationSdk.InputProcessing.ControllerButtonIndex(EmulationControllerCommandIds.A);
        for (var index = 0; index < Io.ControllerCount; index++)
        {
            var controller = index < controllers.Count ? controllers[index] : EmulationControllerState.Empty;
            _adc.SetChannel(index * Io.AxesPerController, (ushort)(short.MaxValue - controller.LeftX));
            _adc.SetChannel(index * Io.AxesPerController + 1, (ushort)(short.MaxValue - controller.LeftY));
            if ((controller.Buttons & fireMask) != 0) _fireInputs &= (byte)~(Io.FirstFireLine << index);
        }
    }
}

```

#### Nouveau code complet
> **NON CONSERVÉ — NE PAS APPLIQUER : cette proposition a été retirée de la version à 53,44 FPS.**

```csharp
using BbcAudio = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Audio;
using BbcHardwareConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants;
using RetroMediaLab.Chips.Network.Motorola.M6800.Chip6854.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Enums;
using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Services;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;
using TapeConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.TapeConstants;
using BbcTapeFunctions = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Functions.TapeFunctions;
using DiskConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.DiskConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

/// <summary>BBC Micro Model A motherboard and its installed expansions.</summary>
internal sealed partial class BbcMicroModelABoard : ICpuBus, IAcornMachine
{
    private readonly byte[] _ram;
    private readonly MemoryExtension _memoryExtension;
    private readonly byte[] _mos;
    private readonly SidewaysRoms _roms;
    private readonly Disks _disks;
    private readonly Winchester _winchester;
    private long _winchesterWakeTick = long.MaxValue;
    private readonly Econet _econet;
    private readonly bool _econetClockEnabled;
    private readonly Via6522 _via = new();
    private readonly Via6522? _userVia;
    private readonly UserPortPointer? _pointer;
    private long _pointerWakeTick = long.MaxValue;
    private readonly Adc7002? _adc;
    private long _adcWakeTick = long.MaxValue;
    private byte _fireInputs = Io.OpenInputs;
    private readonly Keyboard _keyboard = new();
    private readonly BbcAudio _audio = new();
    private readonly Acia6850 _acia = new(TapeConstants.CpuClock, TapeConstants.ExternalAciaClock);
    private readonly Serial _serial;
    private readonly Tape _tape;
    private bool _tapeClockRequired;
    private byte _latch = 255;
    private byte _soundDataBus = byte.MaxValue;
    private int _keyboardColumn;
    private long _ticks, _nextFrame;
    private readonly int _cyclesPerFrame;
    private readonly Func<bool> _framePending;
    private bool _break;
    internal Cpu6502 Cpu { get; }
    // Ces lignes conservent les niveaux par défaut du bus BBC : RDY/DBE hauts,
    // SO/RESET inactifs ; SYNC n'a pas de récepteur sur cet assemblage.
    public CpuBusControlSignals ControlSignals =>
        CpuBusControlSignals.None;
    public long? ProcessorClockHz => BbcMicroModelConstants.CpuFrequencyHz;
    internal Video Video { get; }
    public int? VideoHeight => Video.OutputHeight;
    public EmulationVideoScanMode VideoScanMode => Video.ScanMode;
    public bool SupportsPointerCapture => _pointer is not null;
    public bool Irq => _interruptSources != BbcInterruptSources.None;
    public bool Nmi => _nmiSources != BbcNmiSources.None;
    public Action<ReadOnlyMemory<byte>>? NetworkFrameTransmitted { get => _econet.FrameTransmitted; set => _econet.FrameTransmitted = value; }
    public Action<int>? NetworkPoll { get; set; }
    public bool ReceiveNetworkFrame(ReadOnlySpan<byte> frame, bool validFcs = true) => _econet.Receive(frame, validFcs);
    public void SetNetworkLine(bool clockPresent, bool clearToSend = true, bool idle = true) => _econet.SetLine(clockPresent, clearToSend, idle);
    public int FloppyDriveCount => StorageConstants.DriveCount;
    public int HardDiskDriveCount => StorageConstants.HardDiskCount;
    public void AttachFloppy(int index, IEmulationDiskImage? image) => _disks.Attach(index, image);
    public bool FloppyActive(int index) => _disks.Active(index);
    public bool FloppyMotor(int index) => _disks.Motor(index);
    public bool FloppyReading(int index) => _disks.Reading(index);
    public bool FloppyWriting(int index) => _disks.Writing(index);
    public long FloppySeekSteps(int index) => _disks.SeekSteps(index);
    public long FloppyReadBytes(int index) => _disks.ReadBytes(index);
    public long FloppyWrittenBytes(int index) => _disks.WrittenBytes(index);
    public void ConfigureFloppySpeed(int index, int percent) => _disks.SetSpeed(index, percent);
    public void AttachHardDisk(int unit, IEmulationDiskImage? image) => _winchester.Attach(unit, image);
    public bool HardDiskActive(int unit) => _winchester.Active(unit);
    public bool HardDiskMotor(int unit) => _winchester.Motor(unit);
    public bool HardDiskWriting(int unit) => _winchester.Writing(unit);
    public long HardDiskSeekCount(int unit) => _winchester.SeekCount(unit);
    public long HardDiskReadBlocks(int unit) => _winchester.ReadBlocks(unit);
    public long HardDiskWrittenBlocks(int unit) => _winchester.WrittenBlocks(unit);
    public void ConfigureHardDisk(int unit, int latencyMilliseconds, int speedPercent, int? writeLatencyMilliseconds = null) => _winchester.Configure(unit, latencyMilliseconds, speedPercent, writeLatencyMilliseconds);
    public IEmulatorTapeTransport TapeTransport => _tape;
    public void InsertTape(EmulationTapeSignal signal, bool writable = false) => _tape.Insert(signal, writable);
    public bool TapeHasChanges => _tape.HasChanges;
    public EmulationTapeSignal RecordedTape => _tape.RecordedSignal;
    public void MarkTapeSaved() => _tape.MarkSaved();
    public void RefreshTapeIndex(EmulationTapeSignal signal) => _tape.RefreshIndex(signal);
    public void ConfigureTape(EmulationTapeSettings settings) => _tape.Configure(settings);
    public void EjectTape() => _tape.Eject();

    internal BbcMicroModelABoard(ReadOnlySpan<byte> mos, ReadOnlySpan<byte> basic, int memoryBytes = (int)BbcMicroModelConstants.SixteenKibibytes, ReadOnlySpan<byte> characters = default, bool diskInterface = false, IReadOnlyDictionary<int, byte[]>? optionRoms = null, bool wd1770 = false, bool winchesterInterface = false, bool econetInterface = false, int econetStation = 1, int econetCyclesPerByte = Mc6854.DefaultCyclesPerByte, MemoryExtensionSettings? memoryExtension = null, SidewaysExpansionSettings? sidewaysExpansion = null, bool expandedIo = false, EmulationVideoStandard videoStandard = EmulationVideoStandard.Pal, bool userPortPointer = false, bool? analogInterface = null)
    {
        if (mos.Length != BbcMicroFirmwareConstants.BankSize || basic.Length != BbcMicroFirmwareConstants.BankSize) throw new ArgumentException("MOS et BASIC doivent chacun contenir 16 384 octets.");
        if (memoryBytes != BbcMicroModelConstants.SixteenKibibytes && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        memoryExtension ??= new(MemoryExtensionConstants.None);
        if (memoryExtension.Enabled && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        _ram = new byte[memoryBytes];
        _memoryExtension = new(memoryExtension);
        _deferredReadCycles = !memoryExtension.Enabled && !econetInterface;
        _mos = mos.ToArray();
        _roms = new SidewaysRoms(basic, optionRoms, sidewaysExpansion);
        _disks = new Disks(diskInterface, wd1770);
        _winchester = new Winchester(winchesterInterface, () => _ticks)
        {
            NextClockEventChanged = next => _winchesterWakeTick = next ?? long.MaxValue
        };
        _econetClockEnabled = econetInterface;
        _econet = new Econet(econetInterface, econetStation, econetCyclesPerByte);
        if (videoStandard is not (EmulationVideoStandard.Pal or EmulationVideoStandard.Ntsc)) throw new ArgumentOutOfRangeException(nameof(videoStandard));
        _cyclesPerFrame = videoStandard == EmulationVideoStandard.Ntsc ? BbcMicroModelConstants.NtscCyclesPerFrame : BbcMicroModelConstants.CyclesPerFrame;
        _nextFrame = _cyclesPerFrame;
        _framePending = () => _ticks < _nextFrame - 1;
        Video = new Video(_ram, characters, videoStandard == EmulationVideoStandard.Ntsc ? BbcHardwareConstants.VideoConstants.NtscHeight : BbcHardwareConstants.VideoConstants.Height, teletextHighBankOnly: false);
        Video.VSyncChanged = SetViaVerticalSync;
        _serial = new Serial(_acia);
        _tape = new Tape(_serial)
        {
            ClockRequiredChanged = required => _tapeClockRequired = required
        };
        _via.ReadPortA = () => (_latch & 8) == 0 ? _keyboard.Read(_via.OutputA) : byte.MaxValue;
        _userVia = expandedIo ? new Via6522() : null;
        _userVia?.SetPb6(true);
        if (userPortPointer)
        {
            if (_userVia is null) throw new ArgumentException(nameof(userPortPointer));
            _pointer = new UserPortPointer(false, _userVia.SetCb1, _userVia.SetCb2)
            {
                NextSignalChanged = next => _pointerWakeTick = next ?? long.MaxValue
            };
            _userVia.ReadPortB = () => _pointer.PortB;
            _pointer.Pb6Changed = _userVia.SetPb6;
            _userVia.SetPb6((_pointer.PortB & 0x40) != 0);
        }
        _adc = (analogInterface ?? expandedIo) ? new Adc7002(_via.SetCb1) : null;
        if (_adc is not null) _adc.NextClockEventChanged = next => _adcWakeTick = next ?? long.MaxValue;
        UpdateAnalogInputs(EmulationInputSnapshot.Empty.Controllers);
        _via.ReadPortB = () => (_adc is null ? null : (byte?)_fireInputs) ?? Io.OpenInputs;
        // Les boutons analogiques occupent PB4/PB5 ; PB6 reste haut.
        _via.SetPb6(true);
        _via.WritePortB = WriteLatch;
        _via.PortAPinsChanged = value =>
        {
            _soundDataBus = value;
            _audio.SetBus(value, (_latch & Io.SoundWriteEnableMask) == 0);
        };
        _groupDeferredVia = _userVia is null && _adc is null && _pointer is null;
        Cpu = new Cpu6502(this);
        ConnectInterrupts();
        Reset(true);
    }
    public void Reset(bool cold)
    {
        CompleteViaBusCycle();
        FlushDeferredVia();
        if (cold)
        {
            Array.Clear(_ram);
            _via.Reset();
            _userVia?.Reset();
            _pointer?.SynchronizePins();
            _adc?.AdvanceTo(_ticks);
            _adc?.Reset();
            Video.Reset();
            SetViaVerticalSync(Video.VSync);
            _audio.Reset();
            _tape.ResetHardware();
            _roms.Reset();
            _latch = byte.MaxValue;
            _soundDataBus = byte.MaxValue;
            _audio.SetBus(_soundDataBus, writeEnabled: false);
        }
        _memoryExtension.Reset(cold);
        _disks.Reset();
        _winchester.Reset();
        _econet.Reset();
        Cpu.Reset();
    }
    public void SetInput(EmulationInputSnapshot snapshot)
    {
        FlushDeferredVia();
        _keyboard.SetInput(snapshot.Keys, snapshot.HostCharacters);
        UpdateAnalogInputs(snapshot.Controllers);
        _pointer?.SetInput(snapshot.Pointer, _ticks);
        if (_keyboard.BreakPressed && !_break) Reset(false);
        _break = _keyboard.BreakPressed;
    }
    /// <summary>Change le raccordement vidéo sans réinitialiser les registres, la RAM ou le programme exécuté.</summary>
    public void SetOption(string key, string value)
    {
        if (TryConfigure6502Execution(key, value)) return;
        if (key != EmulatorConstants.VideoOutput
            || !EmulatorConstants.VideoOutputs.Contains(value, StringComparer.Ordinal))
            throw new ArgumentOutOfRangeException(nameof(key));
        Video.Monochrome = value == EmulatorConstants.MonochromeOutput;
    }
    public byte[] RunFrame()
    {
        // Les commandes hôtes sont sérialisées entre les frames : le mode de chargement
        // ne change pas dans cette boucle. La lecture matérielle n'a aucun appel MOS à intercepter.
        if (_tape.Settings.Mode == EmulationTapePlaybackMode.Direct)
        {
            while (_ticks < _nextFrame) { if (!BbcTapeFunctions.TryDirectLoad(Cpu, this, _tape)) Cpu.Step(); }
        }
        else if (Cpu.UseDynarec)
        {
            Cpu.RunInstructionsWhile(_framePending);
            while (_ticks < _nextFrame) Cpu.Step();
        }
        else while (_ticks < _nextFrame) Cpu.Step();
        CompleteViaBusCycle();
        _nextFrame += _cyclesPerFrame;
        return Video.Render();
    }
    /// <summary>La carte remet ses échantillons au cœur ; le Common possède la sortie audio physique.</summary>
    public short[] DrainAudio() => _audio.DrainSamples();
    public void Tick()
    {
        CompleteViaBusCycle();
        _ticks++;
        if ((_ticks & 127) == 0) NetworkPoll?.Invoke(128);
        _audio.Tick();
        if (_tapeClockRequired) _tape.Tick();
        else _serial.Tick();
        if (_ticks >= _adcWakeTick) _adc!.AdvanceTo(_ticks);
        if (_ticks >= _pointerWakeTick) _pointer!.AdvanceTo(_ticks);
        _disks.Tick();
        if (_ticks >= _winchesterWakeTick) _winchesterWakeTick = _winchester.AdvanceTo(_ticks);
        if (_econetClockEnabled) _econet.Tick();
        Video.Tick();
        ClockVia();
        if ((_ticks & Io.ViaPhaseMask) == Io.ViaTrailingPhase)
        {
            if ((_latch & 8) != 0) _keyboardColumn = (_keyboardColumn + 1) & 15;
            else _keyboardColumn = _via.OutputA & 15;
            SetViaKeyboardLine(_keyboard.ColumnPressed(_keyboardColumn));
        }
    }
    private byte ReadBus(ushort address)
    {
        if (address < MemoryExtensionConstants.RamEnd) return _memoryExtension.Read(address, _ram);
        if (address < 0xc000) return _roms.Read(address);
        if (address < 0xfc00 || address >= 0xff00) return _mos[address & 0x3fff];
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) return _winchester.Read(address);
        if (address < 0xfe00) return 255;
        if (address < 0xfe08) return (address & 1) != 0 ? Video.ReadRegister() : (byte)0;
        if (address < 0xfe10) return _acia.Read((address & 1) != 0);
        if (address < 0xfe18) return _tape.ReadUla();
        if (address < 0xfe20) return _econet.ReadStation();
        if (address < 0xfe28) { _econet.EnableNmi(); return 0xfe; }
        if (address is >= 0xfe40 and < 0xfe60) { FlushDeferredVia(); return _via.Read(address & 15); }
        if (address is >= Io.UserViaStart and < Io.UserViaEnd) return _userVia?.Read(address & Io.UserViaRegisterMask) ?? Io.UnconnectedBus;
        if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            return _adc?.Read(address & Io.RegisterMask) ?? Io.UnconnectedBus;
        }
        if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) return _disks.Read(address);
        if (address is >= 0xfea0 and < 0xfec0) return _econet.Read(address);
        return 0xfe;
    }
    private void WriteBus(ushort address, byte value)
    {
        if (address < MemoryExtensionConstants.RamEnd)
        {
            _memoryExtension.Write(address, value, _ram);
            return;
        }
        if (address < MemoryExtensionConstants.RamEnd + BbcMicroFirmwareConstants.BankSize) { _roms.Write(address, value); return; }
        if (_memoryExtension.Control(address)) return;
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) { _winchester.Write(address, value); return; }
        if (address is >= 0xfe00 and < 0xfe08)
        {
            if ((address & 1) == 0) Video.Select(value); else Video.WriteRegister(value);
        }
        else if (address is >= 0xfe08 and < 0xfe10) _acia.Write((address & 1) != 0, value);
        else if (address is >= 0xfe10 and < 0xfe18) _tape.WriteUla(value);
        else if (address is >= 0xfe18 and < 0xfe20) _econet.DisableNmi();
        else if (address is >= 0xfe20 and < 0xfe30) Video.WriteUla(address, value);
        else if (address is >= DiskConstants.RomSelectStart and < DiskConstants.RomSelectEnd)
        {
            _roms.Select(value);
        }
        else if (address is >= 0xfe40 and < 0xfe60) { FlushDeferredVia(); _via.Write(address & 15, value); }
        else if (address is >= Io.UserViaStart and < Io.UserViaEnd) _userVia?.Write(address & Io.UserViaRegisterMask, value);
        else if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            _adc?.Write(address & Io.RegisterMask, value);
        }
        else if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) _disks.Write(address, value);
        else if (address is >= 0xfea0 and < 0xfec0) _econet.Write(address, value);
    }
    /// <summary>PB0–PB2 désignent la sortie du verrou ; PB3 fournit le niveau à mémoriser.</summary>
    private void WriteLatch(byte value)
    {
        var mask = 1 << (value & 7);
        _latch = (value & 8) != 0 ? (byte)(_latch | mask) : (byte)(_latch & ~mask);
        // IC32 sortie 0 : validation active basse du PSG sur le bus lent PA0–PA7.
        _audio.SetBus(_soundDataBus, (_latch & Io.SoundWriteEnableMask) == 0);
        Video.ScreenWrap = ((_latch >> 4) & 3) switch { 0 => 0x4000, 1 => 0x6000, 2 => 0x3000, _ => 0x5800 };
    }
    private void UpdateAnalogInputs(IReadOnlyList<EmulationControllerState> controllers)
    {
        _fireInputs = Io.OpenInputs;
        if (_adc is null) return;
        _adc.AdvanceTo(_ticks);
        var fireMask = 1u << EmulationSdk.InputProcessing.ControllerButtonIndex(EmulationControllerCommandIds.A);
        for (var index = 0; index < Io.ControllerCount; index++)
        {
            var controller = index < controllers.Count ? controllers[index] : EmulationControllerState.Empty;
            _adc.SetChannel(index * Io.AxesPerController, (ushort)(short.MaxValue - controller.LeftX));
            _adc.SetChannel(index * Io.AxesPerController + 1, (ushort)(short.MaxValue - controller.LeftY));
            if ((controller.Buttons & fireMask) != 0) _fireInputs &= (byte)~(Io.FirstFireLine << index);
        }
    }
}

```


### Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/ModelA/Services/BbcMicro.ModelA.Board.Via.cs`

#### Avant
> **CODE AVANT — référence historique, pas une correction à appliquer.**

```csharp
using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

internal sealed partial class BbcMicroModelABoard
{
    private bool _viaTrailingEdgePending;

    public byte Read(ushort address)
    {
        try { return ReadBus(address); }
        finally { CompleteViaBusCycle(); }
    }

    public void Write(ushort address, byte value)
    {
        try { WriteBus(address, value); }
        finally { CompleteViaBusCycle(); }
    }

    private void ClockVia()
    {
        if ((_ticks & Io.ViaPhaseMask) == Io.ViaTrailingPhase)
            _viaTrailingEdgePending = true;
        else
        {
            _via.Phi2LeadingEdge();
            _userVia?.Phi2LeadingEdge();
        }
    }

    private void CompleteViaBusCycle()
    {
        if (!_viaTrailingEdgePending) return;
        _viaTrailingEdgePending = false;
        _via.Phi2TrailingEdge();
        _userVia?.Phi2TrailingEdge();
    }
}

```

#### Nouveau code complet
> **NON CONSERVÉ — NE PAS APPLIQUER : cette proposition a été retirée de la version à 53,44 FPS.**

```csharp
using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

internal sealed partial class BbcMicroModelABoard
{
    private bool _viaTrailingEdgePending;

    public byte Read(ushort address)
    {
        try { return ReadBus(address); }
        finally { CompleteViaBusCycle(); }
    }

    public void Write(ushort address, byte value)
    {
        try { WriteBus(address, value); }
        finally { CompleteViaBusCycle(); }
    }

    private void ClockVia()
    {
        if ((_ticks & Io.ViaPhaseMask) == Io.ViaTrailingPhase)
            _viaTrailingEdgePending = true;
        else if (!_groupDeferredVia || !ClockDeferredVia())
        {
            _via.Phi2LeadingEdge();
            _userVia?.Phi2LeadingEdge();
            if (_groupDeferredVia) BeginDeferredViaWindow();
        }
    }

    private void CompleteViaBusCycle()
    {
        if (!_viaTrailingEdgePending) return;
        _viaTrailingEdgePending = false;
        if (_viaStableRemaining != 0) _viaDeferredTrailing = true;
        else _via.Phi2TrailingEdge();
        _userVia?.Phi2TrailingEdge();
    }
}

```


### Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/ModelA/Services/BbcMicro.ModelA.Board.State.cs`

#### Avant
> **CODE AVANT — référence historique, pas une correction à appliquer.**

```csharp
using BbcMicroStateConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroStateConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

internal sealed partial class BbcMicroModelABoard
{
    private long _reservedMasterClockWakeTick = long.MaxValue;

    // Les assemblages optionnels non raccordés ne proposent pas de sauvegarde partielle.
    public Type? StateType => !_winchester.Enabled ? typeof(BbcMicroState) : null;

    public object CaptureState()
    {
        if (StateType is null) throw new NotSupportedException();
        return new BbcMicroState
        {
            Version = BbcMicroStateConstants.Version,
            Tube = null,
            Turbo = null,
            MasterMemory = null,
            MasterClock = null,
            Pointer = _pointer?.CaptureState(),
            PointerWakeTick = _pointerWakeTick,
            Ram = (byte[])_ram.Clone(),
            PlusMemory = null,
            CyclesPerFrame = _cyclesPerFrame,
            Cpu = Cpu.CaptureState(),
            SystemVia = _via.CaptureState(),
            UserVia = _userVia?.CaptureState(),
            Adc = _adc?.CaptureState(),
            Keyboard = _keyboard.CaptureState(),
            SidewaysRam = _roms.CaptureState(),
            MemoryExtension = _memoryExtension.CaptureState(),
            Audio = _audio.CaptureState(),
            Video = Video.CaptureState(),
            Serial = _serial.CaptureState(),
            Tape = _tape.CaptureState(),
            Disks = _disks.CaptureState(),
            Econet = _econet.CaptureState(),
            MasterClockWakeTick = _reservedMasterClockWakeTick,
            WinchesterWakeTick = _winchesterWakeTick,
            AdcWakeTick = _adcWakeTick,
            FireInputs = _fireInputs,
            TapeClockRequired = _tapeClockRequired,
            Latch = _latch,
            SoundDataBus = _soundDataBus,
            KeyboardColumn = _keyboardColumn,
            Ticks = _ticks,
            NextFrame = _nextFrame,
            Break = _break,
            InterruptSources = _interruptSources,
            NmiSources = _nmiSources,
            ViaTrailingEdgePending = _viaTrailingEdgePending,
        };
    }

    public void RestoreState(object state)
    {
        if (StateType is null) throw new NotSupportedException();
        if (state is not BbcMicroState saved || saved.Version is < 0 or > BbcMicroStateConstants.Version
            || saved.Tube is not null
            || saved.Turbo is not null
            || saved.MasterMemory is not null
            || saved.MasterClock is not null
            || (_pointer is null) != (saved.Pointer is null)
            || saved.Ram?.Length != _ram.Length
            || saved.CyclesPerFrame != _cyclesPerFrame || (_userVia is null) != (saved.UserVia is null)
            || (_adc is null) != (saved.Adc is null) || saved.PlusMemory is not null)
            throw new ArgumentException(nameof(state));
        saved.Ram.CopyTo(_ram, 0);
        _ticks = saved.Ticks;
        _pointer?.RestoreState(saved.Pointer!);
        _pointerWakeTick = saved.PointerWakeTick;
        _roms.RestoreState(saved.SidewaysRam);
        _memoryExtension.RestoreState(saved.MemoryExtension);
        _keyboard.RestoreState(saved.Keyboard);
        _via.RestoreState(saved.SystemVia);
        if (_userVia is not null) _userVia.RestoreState(saved.UserVia!);
        if (_adc is not null) _adc.RestoreState(saved.Adc!);
        _audio.RestoreState(saved.Audio);
        Video.RestoreState(saved.Video);
        _serial.RestoreState(saved.Serial);
        _tape.RestoreState(saved.Tape);
        _disks.RestoreState(saved.Disks);
        _econet.RestoreState(saved.Econet);
        _reservedMasterClockWakeTick = saved.MasterClockWakeTick;
        _winchesterWakeTick = saved.WinchesterWakeTick;
        _adcWakeTick = saved.AdcWakeTick;
        _fireInputs = saved.FireInputs;
        _tapeClockRequired = saved.TapeClockRequired;
        _latch = saved.Latch;
        _soundDataBus = saved.SoundDataBus;
        _keyboardColumn = saved.KeyboardColumn;
        _ticks = saved.Ticks;
        _nextFrame = saved.NextFrame;
        _break = saved.Break;
        _interruptSources = saved.InterruptSources;
        _nmiSources = saved.NmiSources;
        _viaTrailingEdgePending = saved.ViaTrailingEdgePending;
        Cpu.RestoreState(saved.Cpu);
    }
}

```

#### Nouveau code complet
> **NON CONSERVÉ — NE PAS APPLIQUER : cette proposition a été retirée de la version à 53,44 FPS.**

```csharp
using BbcMicroStateConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroStateConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

internal sealed partial class BbcMicroModelABoard
{
    private long _reservedMasterClockWakeTick = long.MaxValue;

    // Les assemblages optionnels non raccordés ne proposent pas de sauvegarde partielle.
    public Type? StateType => !_winchester.Enabled ? typeof(BbcMicroState) : null;

    public object CaptureState()
    {
        if (StateType is null) throw new NotSupportedException();
        FlushDeferredVia();
        return new BbcMicroState
        {
            Version = BbcMicroStateConstants.Version,
            Tube = null,
            Turbo = null,
            MasterMemory = null,
            MasterClock = null,
            Pointer = _pointer?.CaptureState(),
            PointerWakeTick = _pointerWakeTick,
            Ram = (byte[])_ram.Clone(),
            PlusMemory = null,
            CyclesPerFrame = _cyclesPerFrame,
            Cpu = Cpu.CaptureState(),
            SystemVia = _via.CaptureState(),
            UserVia = _userVia?.CaptureState(),
            Adc = _adc?.CaptureState(),
            Keyboard = _keyboard.CaptureState(),
            SidewaysRam = _roms.CaptureState(),
            MemoryExtension = _memoryExtension.CaptureState(),
            Audio = _audio.CaptureState(),
            Video = Video.CaptureState(),
            Serial = _serial.CaptureState(),
            Tape = _tape.CaptureState(),
            Disks = _disks.CaptureState(),
            Econet = _econet.CaptureState(),
            MasterClockWakeTick = _reservedMasterClockWakeTick,
            WinchesterWakeTick = _winchesterWakeTick,
            AdcWakeTick = _adcWakeTick,
            FireInputs = _fireInputs,
            TapeClockRequired = _tapeClockRequired,
            Latch = _latch,
            SoundDataBus = _soundDataBus,
            KeyboardColumn = _keyboardColumn,
            Ticks = _ticks,
            NextFrame = _nextFrame,
            Break = _break,
            InterruptSources = _interruptSources,
            NmiSources = _nmiSources,
            ViaTrailingEdgePending = _viaTrailingEdgePending,
        };
    }

    public void RestoreState(object state)
    {
        if (StateType is null) throw new NotSupportedException();
        if (state is not BbcMicroState saved || saved.Version is < 0 or > BbcMicroStateConstants.Version
            || saved.Tube is not null
            || saved.Turbo is not null
            || saved.MasterMemory is not null
            || saved.MasterClock is not null
            || (_pointer is null) != (saved.Pointer is null)
            || saved.Ram?.Length != _ram.Length
            || saved.CyclesPerFrame != _cyclesPerFrame || (_userVia is null) != (saved.UserVia is null)
            || (_adc is null) != (saved.Adc is null) || saved.PlusMemory is not null)
            throw new ArgumentException(nameof(state));
        DiscardDeferredVia();
        _viaKeyboardLevel = saved.SystemVia.Ca2;
        saved.Ram.CopyTo(_ram, 0);
        _ticks = saved.Ticks;
        _pointer?.RestoreState(saved.Pointer!);
        _pointerWakeTick = saved.PointerWakeTick;
        _roms.RestoreState(saved.SidewaysRam);
        _memoryExtension.RestoreState(saved.MemoryExtension);
        _keyboard.RestoreState(saved.Keyboard);
        _via.RestoreState(saved.SystemVia);
        if (_userVia is not null) _userVia.RestoreState(saved.UserVia!);
        if (_adc is not null) _adc.RestoreState(saved.Adc!);
        _audio.RestoreState(saved.Audio);
        Video.RestoreState(saved.Video);
        _serial.RestoreState(saved.Serial);
        _tape.RestoreState(saved.Tape);
        _disks.RestoreState(saved.Disks);
        _econet.RestoreState(saved.Econet);
        _reservedMasterClockWakeTick = saved.MasterClockWakeTick;
        _winchesterWakeTick = saved.WinchesterWakeTick;
        _adcWakeTick = saved.AdcWakeTick;
        _fireInputs = saved.FireInputs;
        _tapeClockRequired = saved.TapeClockRequired;
        _latch = saved.Latch;
        _soundDataBus = saved.SoundDataBus;
        _keyboardColumn = saved.KeyboardColumn;
        _ticks = saved.Ticks;
        _nextFrame = saved.NextFrame;
        _break = saved.Break;
        _interruptSources = saved.InterruptSources;
        _nmiSources = saved.NmiSources;
        _viaTrailingEdgePending = saved.ViaTrailingEdgePending;
        Cpu.RestoreState(saved.Cpu);
    }
}

```


### Nouveau fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/ModelA/Services/BbcMicro.ModelA.Board.Via.Deferred.cs`

> **NON CONSERVÉ — NE PAS APPLIQUER : cette proposition a été retirée de la version à 53,44 FPS.**

```csharp
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

internal sealed partial class BbcMicroModelABoard
{
    private readonly bool _groupDeferredVia;
    private long _viaStableRemaining;
    private long _viaStablePending;
    private bool _viaDeferredTrailing;
    private bool _viaStableRetry = true;
    private bool _viaKeyboardLevel;

    private void BeginDeferredViaWindow()
    {
        if (!_viaStableRetry) return;
        _viaStableRemaining = _via.GetStableClockLimit(long.MaxValue, out _viaStableRetry);
    }

    private bool ClockDeferredVia()
    {
        if (_viaStableRemaining == 0 || !_viaDeferredTrailing) return false;
        _viaDeferredTrailing = false;
        _viaStablePending++;
        _viaStableRemaining--;
        if (_viaStableRemaining == 0) FlushDeferredVia();
        return true;
    }

    private void FlushDeferredVia()
    {
        long pending = _viaStablePending;
        bool trailing = _viaDeferredTrailing;
        DiscardDeferredVia();
        if (pending != 0 && _via.TryAdvanceStableClocks(pending) != pending)
            throw new InvalidOperationException();
        if (trailing) _via.Phi2TrailingEdge();
    }

    private void DiscardDeferredVia()
    {
        _viaStableRemaining = 0;
        _viaStablePending = 0;
        _viaDeferredTrailing = false;
        _viaStableRetry = true;
    }

    private void SetViaVerticalSync(bool level)
    {
        FlushDeferredVia();
        _via.SetCa1(level);
    }

    private void SetViaKeyboardLine(bool level)
    {
        if (_viaKeyboardLevel == level) return;
        FlushDeferredVia();
        _viaKeyboardLevel = level;
        _via.SetKeyboardLine(level);
    }
}
```


## Decision du lot VIA : retrait apres comparaison

### VIA : comparaison apres regroupement des periodes stables

| Passage Debug dynarec | Version | FPS | Ecart au controle associe |
| --- | --- | ---: | ---: |
| B1 | Candidat | 53.356 | 2.28 % |
| A1 | Controle | 52.166 | — |
| B2 | Candidat | 53.498 | 0.12 % |
| A2 | Controle | 53.436 | — |

Moyenne controle : 52.8010322009991 FPS ; candidat : 53.4268053967643 FPS ; ecart : 1.18515333825873 %. Variation entre A1 et A2 : 2.43436355648619 %. Le second candidat et le second controle sont pratiquement egaux. Le lot ne demontre pas de gain reproductible et est retire.

Les 64 etats complets concordent dans les deux moteurs CPU et les deux modes cassette, avec fenetres VIA effectivement en attente avant toutes les captures. Un second controle de 64 etats incluant la touche A appuyee au passage 3 puis relachee au passage 7 concorde aussi. Les lectures, ecritures, captures, changements d'entree, interruptions et phases de ces scenarios restent conformes ; ce resultat fonctionnel ne justifie pas de conserver un lot sans gain de vitesse demontre.

La qualification non mutante GetStableClockLimit, ses raccordements et les clocks differees sont retires des sources. Le code avant/apres reste dans les documents de correction jusqu'au commit. Cette experience ne modifie pas le tableau FPS de reference.

## Pourquoi quitter la boucle native avant la derniere instruction de la frame ?

> **STATUT DU LOT : NON CONSERVÉ / RETIRÉ DES SOURCES. La décision et les résultats de comparaison sont conservés plus bas.**

La condition actuelle s'arrete un cycle avant l'echeance, puis une seconde boucle utilise Step pour terminer la frame. Lorsque ce dernier chemin est pris en mode dynarec, il peut utiliser RunOnePhase et les recettes compilees par phase, distinctes des blocs par instructions. Le raccordement peut demander directement l'echeance reelle a RunInstructionsWhile, dont les sorties atomiques completent une instruction comme Step. Les branches interpreteur et cassette restent celles du code existant.

Les etats complets devront correspondre aux deux anciens parcours avant de garder ce remplacement. Les compilations CompilePhase et les entrees RunOnePhase sont comptees temporairement pour distinguer ces chemins des seuls blocs d'instructions captures. Aucun changement de Common/Dynarec ni d'horloge materielle n'est propose dans ce lot.

### Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/BbcMicro.ModelA.Board.cs`

#### Avant
> **CODE AVANT — référence historique, pas une correction à appliquer.**

```csharp
using BbcAudio = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Audio;
using BbcHardwareConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants;
using RetroMediaLab.Chips.Network.Motorola.M6800.Chip6854.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Enums;
using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Services;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;
using TapeConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.TapeConstants;
using BbcTapeFunctions = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Functions.TapeFunctions;
using DiskConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.DiskConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

/// <summary>BBC Micro Model A motherboard and its installed expansions.</summary>
internal sealed partial class BbcMicroModelABoard : ICpuBus, IAcornMachine
{
    private readonly byte[] _ram;
    private readonly MemoryExtension _memoryExtension;
    private readonly byte[] _mos;
    private readonly SidewaysRoms _roms;
    private readonly Disks _disks;
    private readonly Winchester _winchester;
    private long _winchesterWakeTick = long.MaxValue;
    private readonly Econet _econet;
    private readonly bool _econetClockEnabled;
    private readonly Via6522 _via = new();
    private readonly Via6522? _userVia;
    private readonly UserPortPointer? _pointer;
    private long _pointerWakeTick = long.MaxValue;
    private readonly Adc7002? _adc;
    private long _adcWakeTick = long.MaxValue;
    private byte _fireInputs = Io.OpenInputs;
    private readonly Keyboard _keyboard = new();
    private readonly BbcAudio _audio = new();
    private readonly Acia6850 _acia = new(TapeConstants.CpuClock, TapeConstants.ExternalAciaClock);
    private readonly Serial _serial;
    private readonly Tape _tape;
    private bool _tapeClockRequired;
    private byte _latch = 255;
    private byte _soundDataBus = byte.MaxValue;
    private int _keyboardColumn;
    private long _ticks, _nextFrame;
    private readonly int _cyclesPerFrame;
    private readonly Func<bool> _framePending;
    private bool _break;
    internal Cpu6502 Cpu { get; }
    // Ces lignes conservent les niveaux par défaut du bus BBC : RDY/DBE hauts,
    // SO/RESET inactifs ; SYNC n'a pas de récepteur sur cet assemblage.
    public CpuBusControlSignals ControlSignals =>
        CpuBusControlSignals.None;
    public long? ProcessorClockHz => BbcMicroModelConstants.CpuFrequencyHz;
    internal Video Video { get; }
    public int? VideoHeight => Video.OutputHeight;
    public EmulationVideoScanMode VideoScanMode => Video.ScanMode;
    public bool SupportsPointerCapture => _pointer is not null;
    public bool Irq => _interruptSources != BbcInterruptSources.None;
    public bool Nmi => _nmiSources != BbcNmiSources.None;
    public Action<ReadOnlyMemory<byte>>? NetworkFrameTransmitted { get => _econet.FrameTransmitted; set => _econet.FrameTransmitted = value; }
    public Action<int>? NetworkPoll { get; set; }
    public bool ReceiveNetworkFrame(ReadOnlySpan<byte> frame, bool validFcs = true) => _econet.Receive(frame, validFcs);
    public void SetNetworkLine(bool clockPresent, bool clearToSend = true, bool idle = true) => _econet.SetLine(clockPresent, clearToSend, idle);
    public int FloppyDriveCount => StorageConstants.DriveCount;
    public int HardDiskDriveCount => StorageConstants.HardDiskCount;
    public void AttachFloppy(int index, IEmulationDiskImage? image) => _disks.Attach(index, image);
    public bool FloppyActive(int index) => _disks.Active(index);
    public bool FloppyMotor(int index) => _disks.Motor(index);
    public bool FloppyReading(int index) => _disks.Reading(index);
    public bool FloppyWriting(int index) => _disks.Writing(index);
    public long FloppySeekSteps(int index) => _disks.SeekSteps(index);
    public long FloppyReadBytes(int index) => _disks.ReadBytes(index);
    public long FloppyWrittenBytes(int index) => _disks.WrittenBytes(index);
    public void ConfigureFloppySpeed(int index, int percent) => _disks.SetSpeed(index, percent);
    public void AttachHardDisk(int unit, IEmulationDiskImage? image) => _winchester.Attach(unit, image);
    public bool HardDiskActive(int unit) => _winchester.Active(unit);
    public bool HardDiskMotor(int unit) => _winchester.Motor(unit);
    public bool HardDiskWriting(int unit) => _winchester.Writing(unit);
    public long HardDiskSeekCount(int unit) => _winchester.SeekCount(unit);
    public long HardDiskReadBlocks(int unit) => _winchester.ReadBlocks(unit);
    public long HardDiskWrittenBlocks(int unit) => _winchester.WrittenBlocks(unit);
    public void ConfigureHardDisk(int unit, int latencyMilliseconds, int speedPercent, int? writeLatencyMilliseconds = null) => _winchester.Configure(unit, latencyMilliseconds, speedPercent, writeLatencyMilliseconds);
    public IEmulatorTapeTransport TapeTransport => _tape;
    public void InsertTape(EmulationTapeSignal signal, bool writable = false) => _tape.Insert(signal, writable);
    public bool TapeHasChanges => _tape.HasChanges;
    public EmulationTapeSignal RecordedTape => _tape.RecordedSignal;
    public void MarkTapeSaved() => _tape.MarkSaved();
    public void RefreshTapeIndex(EmulationTapeSignal signal) => _tape.RefreshIndex(signal);
    public void ConfigureTape(EmulationTapeSettings settings) => _tape.Configure(settings);
    public void EjectTape() => _tape.Eject();

    internal BbcMicroModelABoard(ReadOnlySpan<byte> mos, ReadOnlySpan<byte> basic, int memoryBytes = (int)BbcMicroModelConstants.SixteenKibibytes, ReadOnlySpan<byte> characters = default, bool diskInterface = false, IReadOnlyDictionary<int, byte[]>? optionRoms = null, bool wd1770 = false, bool winchesterInterface = false, bool econetInterface = false, int econetStation = 1, int econetCyclesPerByte = Mc6854.DefaultCyclesPerByte, MemoryExtensionSettings? memoryExtension = null, SidewaysExpansionSettings? sidewaysExpansion = null, bool expandedIo = false, EmulationVideoStandard videoStandard = EmulationVideoStandard.Pal, bool userPortPointer = false, bool? analogInterface = null)
    {
        if (mos.Length != BbcMicroFirmwareConstants.BankSize || basic.Length != BbcMicroFirmwareConstants.BankSize) throw new ArgumentException("MOS et BASIC doivent chacun contenir 16 384 octets.");
        if (memoryBytes != BbcMicroModelConstants.SixteenKibibytes && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        memoryExtension ??= new(MemoryExtensionConstants.None);
        if (memoryExtension.Enabled && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        _ram = new byte[memoryBytes];
        _memoryExtension = new(memoryExtension);
        _deferredReadCycles = !memoryExtension.Enabled && !econetInterface;
        _mos = mos.ToArray();
        _roms = new SidewaysRoms(basic, optionRoms, sidewaysExpansion);
        _disks = new Disks(diskInterface, wd1770);
        _winchester = new Winchester(winchesterInterface, () => _ticks)
        {
            NextClockEventChanged = next => _winchesterWakeTick = next ?? long.MaxValue
        };
        _econetClockEnabled = econetInterface;
        _econet = new Econet(econetInterface, econetStation, econetCyclesPerByte);
        if (videoStandard is not (EmulationVideoStandard.Pal or EmulationVideoStandard.Ntsc)) throw new ArgumentOutOfRangeException(nameof(videoStandard));
        _cyclesPerFrame = videoStandard == EmulationVideoStandard.Ntsc ? BbcMicroModelConstants.NtscCyclesPerFrame : BbcMicroModelConstants.CyclesPerFrame;
        _nextFrame = _cyclesPerFrame;
        _framePending = () => _ticks < _nextFrame - 1;
        Video = new Video(_ram, characters, videoStandard == EmulationVideoStandard.Ntsc ? BbcHardwareConstants.VideoConstants.NtscHeight : BbcHardwareConstants.VideoConstants.Height, teletextHighBankOnly: false);
        Video.VSyncChanged = _via.SetCa1;
        _serial = new Serial(_acia);
        _tape = new Tape(_serial)
        {
            ClockRequiredChanged = required => _tapeClockRequired = required
        };
        _via.ReadPortA = () => (_latch & 8) == 0 ? _keyboard.Read(_via.OutputA) : byte.MaxValue;
        _userVia = expandedIo ? new Via6522() : null;
        _userVia?.SetPb6(true);
        if (userPortPointer)
        {
            if (_userVia is null) throw new ArgumentException(nameof(userPortPointer));
            _pointer = new UserPortPointer(false, _userVia.SetCb1, _userVia.SetCb2)
            {
                NextSignalChanged = next => _pointerWakeTick = next ?? long.MaxValue
            };
            _userVia.ReadPortB = () => _pointer.PortB;
            _pointer.Pb6Changed = _userVia.SetPb6;
            _userVia.SetPb6((_pointer.PortB & 0x40) != 0);
        }
        _adc = (analogInterface ?? expandedIo) ? new Adc7002(_via.SetCb1) : null;
        if (_adc is not null) _adc.NextClockEventChanged = next => _adcWakeTick = next ?? long.MaxValue;
        UpdateAnalogInputs(EmulationInputSnapshot.Empty.Controllers);
        _via.ReadPortB = () => (_adc is null ? null : (byte?)_fireInputs) ?? Io.OpenInputs;
        // Les boutons analogiques occupent PB4/PB5 ; PB6 reste haut.
        _via.SetPb6(true);
        _via.WritePortB = WriteLatch;
        _via.PortAPinsChanged = value =>
        {
            _soundDataBus = value;
            _audio.SetBus(value, (_latch & Io.SoundWriteEnableMask) == 0);
        };
        Cpu = new Cpu6502(this);
        ConnectInterrupts();
        Reset(true);
    }
    public void Reset(bool cold)
    {
        CompleteViaBusCycle();
        if (cold)
        {
            Array.Clear(_ram);
            _via.Reset();
            _userVia?.Reset();
            _pointer?.SynchronizePins();
            _adc?.AdvanceTo(_ticks);
            _adc?.Reset();
            Video.Reset();
            _via.SetCa1(Video.VSync);
            _audio.Reset();
            _tape.ResetHardware();
            _roms.Reset();
            _latch = byte.MaxValue;
            _soundDataBus = byte.MaxValue;
            _audio.SetBus(_soundDataBus, writeEnabled: false);
        }
        _memoryExtension.Reset(cold);
        _disks.Reset();
        _winchester.Reset();
        _econet.Reset();
        Cpu.Reset();
    }
    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _keyboard.SetInput(snapshot.Keys, snapshot.HostCharacters);
        UpdateAnalogInputs(snapshot.Controllers);
        _pointer?.SetInput(snapshot.Pointer, _ticks);
        if (_keyboard.BreakPressed && !_break) Reset(false);
        _break = _keyboard.BreakPressed;
    }
    /// <summary>Change le raccordement vidéo sans réinitialiser les registres, la RAM ou le programme exécuté.</summary>
    public void SetOption(string key, string value)
    {
        if (TryConfigure6502Execution(key, value)) return;
        if (key != EmulatorConstants.VideoOutput
            || !EmulatorConstants.VideoOutputs.Contains(value, StringComparer.Ordinal))
            throw new ArgumentOutOfRangeException(nameof(key));
        Video.Monochrome = value == EmulatorConstants.MonochromeOutput;
    }
    public byte[] RunFrame()
    {
        // Les commandes hôtes sont sérialisées entre les frames : le mode de chargement
        // ne change pas dans cette boucle. La lecture matérielle n'a aucun appel MOS à intercepter.
        if (_tape.Settings.Mode == EmulationTapePlaybackMode.Direct)
        {
            while (_ticks < _nextFrame) { if (!BbcTapeFunctions.TryDirectLoad(Cpu, this, _tape)) Cpu.Step(); }
        }
        else if (Cpu.UseDynarec)
        {
            Cpu.RunInstructionsWhile(_framePending);
            while (_ticks < _nextFrame) Cpu.Step();
        }
        else while (_ticks < _nextFrame) Cpu.Step();
        CompleteViaBusCycle();
        _nextFrame += _cyclesPerFrame;
        return Video.Render();
    }
    /// <summary>La carte remet ses échantillons au cœur ; le Common possède la sortie audio physique.</summary>
    public short[] DrainAudio() => _audio.DrainSamples();
    public void Tick()
    {
        CompleteViaBusCycle();
        _ticks++;
        if ((_ticks & 127) == 0) NetworkPoll?.Invoke(128);
        _audio.Tick();
        if (_tapeClockRequired) _tape.Tick();
        else _serial.Tick();
        if (_ticks >= _adcWakeTick) _adc!.AdvanceTo(_ticks);
        if (_ticks >= _pointerWakeTick) _pointer!.AdvanceTo(_ticks);
        _disks.Tick();
        if (_ticks >= _winchesterWakeTick) _winchesterWakeTick = _winchester.AdvanceTo(_ticks);
        if (_econetClockEnabled) _econet.Tick();
        Video.Tick();
        ClockVia();
        if ((_ticks & Io.ViaPhaseMask) == Io.ViaTrailingPhase)
        {
            if ((_latch & 8) != 0) _keyboardColumn = (_keyboardColumn + 1) & 15;
            else _keyboardColumn = _via.OutputA & 15;
            _via.SetKeyboardLine(_keyboard.ColumnPressed(_keyboardColumn));
        }
    }
    private byte ReadBus(ushort address)
    {
        if (address < MemoryExtensionConstants.RamEnd) return _memoryExtension.Read(address, _ram);
        if (address < 0xc000) return _roms.Read(address);
        if (address < 0xfc00 || address >= 0xff00) return _mos[address & 0x3fff];
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) return _winchester.Read(address);
        if (address < 0xfe00) return 255;
        if (address < 0xfe08) return (address & 1) != 0 ? Video.ReadRegister() : (byte)0;
        if (address < 0xfe10) return _acia.Read((address & 1) != 0);
        if (address < 0xfe18) return _tape.ReadUla();
        if (address < 0xfe20) return _econet.ReadStation();
        if (address < 0xfe28) { _econet.EnableNmi(); return 0xfe; }
        if (address is >= 0xfe40 and < 0xfe60) return _via.Read(address & 15);
        if (address is >= Io.UserViaStart and < Io.UserViaEnd) return _userVia?.Read(address & Io.UserViaRegisterMask) ?? Io.UnconnectedBus;
        if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            return _adc?.Read(address & Io.RegisterMask) ?? Io.UnconnectedBus;
        }
        if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) return _disks.Read(address);
        if (address is >= 0xfea0 and < 0xfec0) return _econet.Read(address);
        return 0xfe;
    }
    private void WriteBus(ushort address, byte value)
    {
        if (address < MemoryExtensionConstants.RamEnd)
        {
            _memoryExtension.Write(address, value, _ram);
            return;
        }
        if (address < MemoryExtensionConstants.RamEnd + BbcMicroFirmwareConstants.BankSize) { _roms.Write(address, value); return; }
        if (_memoryExtension.Control(address)) return;
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) { _winchester.Write(address, value); return; }
        if (address is >= 0xfe00 and < 0xfe08)
        {
            if ((address & 1) == 0) Video.Select(value); else Video.WriteRegister(value);
        }
        else if (address is >= 0xfe08 and < 0xfe10) _acia.Write((address & 1) != 0, value);
        else if (address is >= 0xfe10 and < 0xfe18) _tape.WriteUla(value);
        else if (address is >= 0xfe18 and < 0xfe20) _econet.DisableNmi();
        else if (address is >= 0xfe20 and < 0xfe30) Video.WriteUla(address, value);
        else if (address is >= DiskConstants.RomSelectStart and < DiskConstants.RomSelectEnd)
        {
            _roms.Select(value);
        }
        else if (address is >= 0xfe40 and < 0xfe60) _via.Write(address & 15, value);
        else if (address is >= Io.UserViaStart and < Io.UserViaEnd) _userVia?.Write(address & Io.UserViaRegisterMask, value);
        else if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            _adc?.Write(address & Io.RegisterMask, value);
        }
        else if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) _disks.Write(address, value);
        else if (address is >= 0xfea0 and < 0xfec0) _econet.Write(address, value);
    }
    /// <summary>PB0–PB2 désignent la sortie du verrou ; PB3 fournit le niveau à mémoriser.</summary>
    private void WriteLatch(byte value)
    {
        var mask = 1 << (value & 7);
        _latch = (value & 8) != 0 ? (byte)(_latch | mask) : (byte)(_latch & ~mask);
        // IC32 sortie 0 : validation active basse du PSG sur le bus lent PA0–PA7.
        _audio.SetBus(_soundDataBus, (_latch & Io.SoundWriteEnableMask) == 0);
        Video.ScreenWrap = ((_latch >> 4) & 3) switch { 0 => 0x4000, 1 => 0x6000, 2 => 0x3000, _ => 0x5800 };
    }
    private void UpdateAnalogInputs(IReadOnlyList<EmulationControllerState> controllers)
    {
        _fireInputs = Io.OpenInputs;
        if (_adc is null) return;
        _adc.AdvanceTo(_ticks);
        var fireMask = 1u << EmulationSdk.InputProcessing.ControllerButtonIndex(EmulationControllerCommandIds.A);
        for (var index = 0; index < Io.ControllerCount; index++)
        {
            var controller = index < controllers.Count ? controllers[index] : EmulationControllerState.Empty;
            _adc.SetChannel(index * Io.AxesPerController, (ushort)(short.MaxValue - controller.LeftX));
            _adc.SetChannel(index * Io.AxesPerController + 1, (ushort)(short.MaxValue - controller.LeftY));
            if ((controller.Buttons & fireMask) != 0) _fireInputs &= (byte)~(Io.FirstFireLine << index);
        }
    }
}

```

#### Nouveau code complet
> **NON CONSERVÉ — NE PAS APPLIQUER : cette proposition a été retirée de la version à 53,44 FPS.**

```csharp
using BbcAudio = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Audio;
using BbcHardwareConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants;
using RetroMediaLab.Chips.Network.Motorola.M6800.Chip6854.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Enums;
using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Services;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;
using TapeConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.TapeConstants;
using BbcTapeFunctions = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Functions.TapeFunctions;
using DiskConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.DiskConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

/// <summary>BBC Micro Model A motherboard and its installed expansions.</summary>
internal sealed partial class BbcMicroModelABoard : ICpuBus, IAcornMachine
{
    private readonly byte[] _ram;
    private readonly MemoryExtension _memoryExtension;
    private readonly byte[] _mos;
    private readonly SidewaysRoms _roms;
    private readonly Disks _disks;
    private readonly Winchester _winchester;
    private long _winchesterWakeTick = long.MaxValue;
    private readonly Econet _econet;
    private readonly bool _econetClockEnabled;
    private readonly Via6522 _via = new();
    private readonly Via6522? _userVia;
    private readonly UserPortPointer? _pointer;
    private long _pointerWakeTick = long.MaxValue;
    private readonly Adc7002? _adc;
    private long _adcWakeTick = long.MaxValue;
    private byte _fireInputs = Io.OpenInputs;
    private readonly Keyboard _keyboard = new();
    private readonly BbcAudio _audio = new();
    private readonly Acia6850 _acia = new(TapeConstants.CpuClock, TapeConstants.ExternalAciaClock);
    private readonly Serial _serial;
    private readonly Tape _tape;
    private bool _tapeClockRequired;
    private byte _latch = 255;
    private byte _soundDataBus = byte.MaxValue;
    private int _keyboardColumn;
    private long _ticks, _nextFrame;
    private readonly int _cyclesPerFrame;
    private readonly Func<bool> _framePending;
    private bool _break;
    internal Cpu6502 Cpu { get; }
    // Ces lignes conservent les niveaux par défaut du bus BBC : RDY/DBE hauts,
    // SO/RESET inactifs ; SYNC n'a pas de récepteur sur cet assemblage.
    public CpuBusControlSignals ControlSignals =>
        CpuBusControlSignals.None;
    public long? ProcessorClockHz => BbcMicroModelConstants.CpuFrequencyHz;
    internal Video Video { get; }
    public int? VideoHeight => Video.OutputHeight;
    public EmulationVideoScanMode VideoScanMode => Video.ScanMode;
    public bool SupportsPointerCapture => _pointer is not null;
    public bool Irq => _interruptSources != BbcInterruptSources.None;
    public bool Nmi => _nmiSources != BbcNmiSources.None;
    public Action<ReadOnlyMemory<byte>>? NetworkFrameTransmitted { get => _econet.FrameTransmitted; set => _econet.FrameTransmitted = value; }
    public Action<int>? NetworkPoll { get; set; }
    public bool ReceiveNetworkFrame(ReadOnlySpan<byte> frame, bool validFcs = true) => _econet.Receive(frame, validFcs);
    public void SetNetworkLine(bool clockPresent, bool clearToSend = true, bool idle = true) => _econet.SetLine(clockPresent, clearToSend, idle);
    public int FloppyDriveCount => StorageConstants.DriveCount;
    public int HardDiskDriveCount => StorageConstants.HardDiskCount;
    public void AttachFloppy(int index, IEmulationDiskImage? image) => _disks.Attach(index, image);
    public bool FloppyActive(int index) => _disks.Active(index);
    public bool FloppyMotor(int index) => _disks.Motor(index);
    public bool FloppyReading(int index) => _disks.Reading(index);
    public bool FloppyWriting(int index) => _disks.Writing(index);
    public long FloppySeekSteps(int index) => _disks.SeekSteps(index);
    public long FloppyReadBytes(int index) => _disks.ReadBytes(index);
    public long FloppyWrittenBytes(int index) => _disks.WrittenBytes(index);
    public void ConfigureFloppySpeed(int index, int percent) => _disks.SetSpeed(index, percent);
    public void AttachHardDisk(int unit, IEmulationDiskImage? image) => _winchester.Attach(unit, image);
    public bool HardDiskActive(int unit) => _winchester.Active(unit);
    public bool HardDiskMotor(int unit) => _winchester.Motor(unit);
    public bool HardDiskWriting(int unit) => _winchester.Writing(unit);
    public long HardDiskSeekCount(int unit) => _winchester.SeekCount(unit);
    public long HardDiskReadBlocks(int unit) => _winchester.ReadBlocks(unit);
    public long HardDiskWrittenBlocks(int unit) => _winchester.WrittenBlocks(unit);
    public void ConfigureHardDisk(int unit, int latencyMilliseconds, int speedPercent, int? writeLatencyMilliseconds = null) => _winchester.Configure(unit, latencyMilliseconds, speedPercent, writeLatencyMilliseconds);
    public IEmulatorTapeTransport TapeTransport => _tape;
    public void InsertTape(EmulationTapeSignal signal, bool writable = false) => _tape.Insert(signal, writable);
    public bool TapeHasChanges => _tape.HasChanges;
    public EmulationTapeSignal RecordedTape => _tape.RecordedSignal;
    public void MarkTapeSaved() => _tape.MarkSaved();
    public void RefreshTapeIndex(EmulationTapeSignal signal) => _tape.RefreshIndex(signal);
    public void ConfigureTape(EmulationTapeSettings settings) => _tape.Configure(settings);
    public void EjectTape() => _tape.Eject();

    internal BbcMicroModelABoard(ReadOnlySpan<byte> mos, ReadOnlySpan<byte> basic, int memoryBytes = (int)BbcMicroModelConstants.SixteenKibibytes, ReadOnlySpan<byte> characters = default, bool diskInterface = false, IReadOnlyDictionary<int, byte[]>? optionRoms = null, bool wd1770 = false, bool winchesterInterface = false, bool econetInterface = false, int econetStation = 1, int econetCyclesPerByte = Mc6854.DefaultCyclesPerByte, MemoryExtensionSettings? memoryExtension = null, SidewaysExpansionSettings? sidewaysExpansion = null, bool expandedIo = false, EmulationVideoStandard videoStandard = EmulationVideoStandard.Pal, bool userPortPointer = false, bool? analogInterface = null)
    {
        if (mos.Length != BbcMicroFirmwareConstants.BankSize || basic.Length != BbcMicroFirmwareConstants.BankSize) throw new ArgumentException("MOS et BASIC doivent chacun contenir 16 384 octets.");
        if (memoryBytes != BbcMicroModelConstants.SixteenKibibytes && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        memoryExtension ??= new(MemoryExtensionConstants.None);
        if (memoryExtension.Enabled && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        _ram = new byte[memoryBytes];
        _memoryExtension = new(memoryExtension);
        _deferredReadCycles = !memoryExtension.Enabled && !econetInterface;
        _mos = mos.ToArray();
        _roms = new SidewaysRoms(basic, optionRoms, sidewaysExpansion);
        _disks = new Disks(diskInterface, wd1770);
        _winchester = new Winchester(winchesterInterface, () => _ticks)
        {
            NextClockEventChanged = next => _winchesterWakeTick = next ?? long.MaxValue
        };
        _econetClockEnabled = econetInterface;
        _econet = new Econet(econetInterface, econetStation, econetCyclesPerByte);
        if (videoStandard is not (EmulationVideoStandard.Pal or EmulationVideoStandard.Ntsc)) throw new ArgumentOutOfRangeException(nameof(videoStandard));
        _cyclesPerFrame = videoStandard == EmulationVideoStandard.Ntsc ? BbcMicroModelConstants.NtscCyclesPerFrame : BbcMicroModelConstants.CyclesPerFrame;
        _nextFrame = _cyclesPerFrame;
        _framePending = () => _ticks < _nextFrame;
        Video = new Video(_ram, characters, videoStandard == EmulationVideoStandard.Ntsc ? BbcHardwareConstants.VideoConstants.NtscHeight : BbcHardwareConstants.VideoConstants.Height, teletextHighBankOnly: false);
        Video.VSyncChanged = _via.SetCa1;
        _serial = new Serial(_acia);
        _tape = new Tape(_serial)
        {
            ClockRequiredChanged = required => _tapeClockRequired = required
        };
        _via.ReadPortA = () => (_latch & 8) == 0 ? _keyboard.Read(_via.OutputA) : byte.MaxValue;
        _userVia = expandedIo ? new Via6522() : null;
        _userVia?.SetPb6(true);
        if (userPortPointer)
        {
            if (_userVia is null) throw new ArgumentException(nameof(userPortPointer));
            _pointer = new UserPortPointer(false, _userVia.SetCb1, _userVia.SetCb2)
            {
                NextSignalChanged = next => _pointerWakeTick = next ?? long.MaxValue
            };
            _userVia.ReadPortB = () => _pointer.PortB;
            _pointer.Pb6Changed = _userVia.SetPb6;
            _userVia.SetPb6((_pointer.PortB & 0x40) != 0);
        }
        _adc = (analogInterface ?? expandedIo) ? new Adc7002(_via.SetCb1) : null;
        if (_adc is not null) _adc.NextClockEventChanged = next => _adcWakeTick = next ?? long.MaxValue;
        UpdateAnalogInputs(EmulationInputSnapshot.Empty.Controllers);
        _via.ReadPortB = () => (_adc is null ? null : (byte?)_fireInputs) ?? Io.OpenInputs;
        // Les boutons analogiques occupent PB4/PB5 ; PB6 reste haut.
        _via.SetPb6(true);
        _via.WritePortB = WriteLatch;
        _via.PortAPinsChanged = value =>
        {
            _soundDataBus = value;
            _audio.SetBus(value, (_latch & Io.SoundWriteEnableMask) == 0);
        };
        Cpu = new Cpu6502(this);
        ConnectInterrupts();
        Reset(true);
    }
    public void Reset(bool cold)
    {
        CompleteViaBusCycle();
        if (cold)
        {
            Array.Clear(_ram);
            _via.Reset();
            _userVia?.Reset();
            _pointer?.SynchronizePins();
            _adc?.AdvanceTo(_ticks);
            _adc?.Reset();
            Video.Reset();
            _via.SetCa1(Video.VSync);
            _audio.Reset();
            _tape.ResetHardware();
            _roms.Reset();
            _latch = byte.MaxValue;
            _soundDataBus = byte.MaxValue;
            _audio.SetBus(_soundDataBus, writeEnabled: false);
        }
        _memoryExtension.Reset(cold);
        _disks.Reset();
        _winchester.Reset();
        _econet.Reset();
        Cpu.Reset();
    }
    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _keyboard.SetInput(snapshot.Keys, snapshot.HostCharacters);
        UpdateAnalogInputs(snapshot.Controllers);
        _pointer?.SetInput(snapshot.Pointer, _ticks);
        if (_keyboard.BreakPressed && !_break) Reset(false);
        _break = _keyboard.BreakPressed;
    }
    /// <summary>Change le raccordement vidéo sans réinitialiser les registres, la RAM ou le programme exécuté.</summary>
    public void SetOption(string key, string value)
    {
        if (TryConfigure6502Execution(key, value)) return;
        if (key != EmulatorConstants.VideoOutput
            || !EmulatorConstants.VideoOutputs.Contains(value, StringComparer.Ordinal))
            throw new ArgumentOutOfRangeException(nameof(key));
        Video.Monochrome = value == EmulatorConstants.MonochromeOutput;
    }
    public byte[] RunFrame()
    {
        // Les commandes hôtes sont sérialisées entre les frames : le mode de chargement
        // ne change pas dans cette boucle. La lecture matérielle n'a aucun appel MOS à intercepter.
        if (_tape.Settings.Mode == EmulationTapePlaybackMode.Direct)
        {
            while (_ticks < _nextFrame) { if (!BbcTapeFunctions.TryDirectLoad(Cpu, this, _tape)) Cpu.Step(); }
        }
        else if (Cpu.UseDynarec)
        {
            Cpu.RunInstructionsWhile(_framePending);
        }
        else while (_ticks < _nextFrame) Cpu.Step();
        CompleteViaBusCycle();
        _nextFrame += _cyclesPerFrame;
        return Video.Render();
    }
    /// <summary>La carte remet ses échantillons au cœur ; le Common possède la sortie audio physique.</summary>
    public short[] DrainAudio() => _audio.DrainSamples();
    public void Tick()
    {
        CompleteViaBusCycle();
        _ticks++;
        if ((_ticks & 127) == 0) NetworkPoll?.Invoke(128);
        _audio.Tick();
        if (_tapeClockRequired) _tape.Tick();
        else _serial.Tick();
        if (_ticks >= _adcWakeTick) _adc!.AdvanceTo(_ticks);
        if (_ticks >= _pointerWakeTick) _pointer!.AdvanceTo(_ticks);
        _disks.Tick();
        if (_ticks >= _winchesterWakeTick) _winchesterWakeTick = _winchester.AdvanceTo(_ticks);
        if (_econetClockEnabled) _econet.Tick();
        Video.Tick();
        ClockVia();
        if ((_ticks & Io.ViaPhaseMask) == Io.ViaTrailingPhase)
        {
            if ((_latch & 8) != 0) _keyboardColumn = (_keyboardColumn + 1) & 15;
            else _keyboardColumn = _via.OutputA & 15;
            _via.SetKeyboardLine(_keyboard.ColumnPressed(_keyboardColumn));
        }
    }
    private byte ReadBus(ushort address)
    {
        if (address < MemoryExtensionConstants.RamEnd) return _memoryExtension.Read(address, _ram);
        if (address < 0xc000) return _roms.Read(address);
        if (address < 0xfc00 || address >= 0xff00) return _mos[address & 0x3fff];
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) return _winchester.Read(address);
        if (address < 0xfe00) return 255;
        if (address < 0xfe08) return (address & 1) != 0 ? Video.ReadRegister() : (byte)0;
        if (address < 0xfe10) return _acia.Read((address & 1) != 0);
        if (address < 0xfe18) return _tape.ReadUla();
        if (address < 0xfe20) return _econet.ReadStation();
        if (address < 0xfe28) { _econet.EnableNmi(); return 0xfe; }
        if (address is >= 0xfe40 and < 0xfe60) return _via.Read(address & 15);
        if (address is >= Io.UserViaStart and < Io.UserViaEnd) return _userVia?.Read(address & Io.UserViaRegisterMask) ?? Io.UnconnectedBus;
        if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            return _adc?.Read(address & Io.RegisterMask) ?? Io.UnconnectedBus;
        }
        if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) return _disks.Read(address);
        if (address is >= 0xfea0 and < 0xfec0) return _econet.Read(address);
        return 0xfe;
    }
    private void WriteBus(ushort address, byte value)
    {
        if (address < MemoryExtensionConstants.RamEnd)
        {
            _memoryExtension.Write(address, value, _ram);
            return;
        }
        if (address < MemoryExtensionConstants.RamEnd + BbcMicroFirmwareConstants.BankSize) { _roms.Write(address, value); return; }
        if (_memoryExtension.Control(address)) return;
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) { _winchester.Write(address, value); return; }
        if (address is >= 0xfe00 and < 0xfe08)
        {
            if ((address & 1) == 0) Video.Select(value); else Video.WriteRegister(value);
        }
        else if (address is >= 0xfe08 and < 0xfe10) _acia.Write((address & 1) != 0, value);
        else if (address is >= 0xfe10 and < 0xfe18) _tape.WriteUla(value);
        else if (address is >= 0xfe18 and < 0xfe20) _econet.DisableNmi();
        else if (address is >= 0xfe20 and < 0xfe30) Video.WriteUla(address, value);
        else if (address is >= DiskConstants.RomSelectStart and < DiskConstants.RomSelectEnd)
        {
            _roms.Select(value);
        }
        else if (address is >= 0xfe40 and < 0xfe60) _via.Write(address & 15, value);
        else if (address is >= Io.UserViaStart and < Io.UserViaEnd) _userVia?.Write(address & Io.UserViaRegisterMask, value);
        else if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            _adc?.Write(address & Io.RegisterMask, value);
        }
        else if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) _disks.Write(address, value);
        else if (address is >= 0xfea0 and < 0xfec0) _econet.Write(address, value);
    }
    /// <summary>PB0–PB2 désignent la sortie du verrou ; PB3 fournit le niveau à mémoriser.</summary>
    private void WriteLatch(byte value)
    {
        var mask = 1 << (value & 7);
        _latch = (value & 8) != 0 ? (byte)(_latch | mask) : (byte)(_latch & ~mask);
        // IC32 sortie 0 : validation active basse du PSG sur le bus lent PA0–PA7.
        _audio.SetBus(_soundDataBus, (_latch & Io.SoundWriteEnableMask) == 0);
        Video.ScreenWrap = ((_latch >> 4) & 3) switch { 0 => 0x4000, 1 => 0x6000, 2 => 0x3000, _ => 0x5800 };
    }
    private void UpdateAnalogInputs(IReadOnlyList<EmulationControllerState> controllers)
    {
        _fireInputs = Io.OpenInputs;
        if (_adc is null) return;
        _adc.AdvanceTo(_ticks);
        var fireMask = 1u << EmulationSdk.InputProcessing.ControllerButtonIndex(EmulationControllerCommandIds.A);
        for (var index = 0; index < Io.ControllerCount; index++)
        {
            var controller = index < controllers.Count ? controllers[index] : EmulationControllerState.Empty;
            _adc.SetChannel(index * Io.AxesPerController, (ushort)(short.MaxValue - controller.LeftX));
            _adc.SetChannel(index * Io.AxesPerController + 1, (ushort)(short.MaxValue - controller.LeftY));
            if ((controller.Buttons & fireMask) != 0) _fireInputs &= (byte)~(Io.FirstFireLine << index);
        }
    }
}

```


### Decision sur la fin de frame : retrait avant mesure FPS

Les 64 captures ont les memes registres, cycles, interruptions, video et PCM. Une capture native differe uniquement par Cpu.BranchIrqSample et Cpu.BranchNmiSample : false dans l'ancien dernier passage par phase, null apres le branchement natif direct. Le sequenceur remet ces champs a null au decodage de l'opcode suivant ou a l'entree d'interruption ; la difference n'a donc pas modifie les captures suivantes. Le controle strict d'etat complet conserve cependant cet ecart dans `Optimisation.Frame.Oracle.Comparison.json` ; il n'est pas presente comme 64 etats integralement identiques.

La variante supprime 23 entrees RunOnePhase sur les 16 frames RealTime du controle natif, contre 0 pour le candidat. Ce changement n'est pas conserve sans gain mesure. Le code de la board est restaure avant le controle suivant de comptabilite des cycles. Les compteurs temporaires de phase sont reutilises pour ce controle puis seront retires.

## Lot actuel : blocs 6502 de 16 instructions, cache 32 Mio

La carte Model A fournit deja TryReadCode hors E/S, TryGetDirectReadPage pour RAM et MOS, SupportsDeferredReadCycles et RunInstructionsWhile avec echeance de trame. Conserver ces raccordements et les controles d interruption. Le CPU avait un plafond fixe de huit instructions, des frontieres historiques locales et un repli interprete pour rejoindre un bloc couvrant le PC. Raccorder les entrees Common, conserver les registres SSA par des phi aux entrees internes et une garde de budget autonome. Cache existant : 32 Mio, conserve. Aucune modification du moteur Common dans ce lot.

### Plafond 6502 par défaut à seize instructions

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Constants/Mos.6502.Compilation.Constants.cs`

Code remplacé :
~~~csharp
    internal const int MaximumBlockInstructions = 8;
~~~

Nouveau code :
~~~csharp
    internal const int DefaultBlockInstructions = 16;
~~~

### Budget de bloc adapté au plafond par défaut

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Constants/Mos.6502.Compilation.Constants.cs`

Code remplacé :
~~~csharp
    internal const uint MaximumBlockCycles = 64;
~~~

Nouveau code :
~~~csharp
    internal const uint MaximumBlockCycles = DefaultBlockInstructions * MaximumPhaseCycles;
~~~

### Plafond configurable par instance sans changer son état invité

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Control.cs`

Code remplacé :
~~~csharp
    private Func<bool>? _portableClockPending;
~~~

Nouveau code :
~~~csharp
    private Func<bool>? _portableClockPending;
    private int _nativeBlockInstructionLimit = Constants.Cpu6502CompilationConstants.DefaultBlockInstructions;

    /// <summary>Maximum instructions per native region; zero uses the single-instruction path.</summary>
    public int NativeBlockInstructionLimit
    {
        get => _nativeBlockInstructionLimit;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ObjectDisposedException.ThrowIf(_portableDisposed, this);
            if (value == _nativeBlockInstructionLimit) return;
            ReleaseExecutionResources();
            _nativeBlockInstructionLimit = value;
        }
    }
~~~

### Retirer les inventaires historiques de jonction

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Capture.cs`

Code remplacé :
~~~csharp
        private readonly HashSet<ushort> _instructionBlockStarts = [];
        private readonly HashSet<ushort> _directInstructionCoverage = [];

~~~

Nouveau code :
~~~csharp

~~~

### Capturer selon le plafond de cette instance

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Capture.cs`

Code remplacé :
~~~csharp
            var instructions = new List<CapturedInstruction>(Cpu6502CompilationConstants.MaximumBlockInstructions);
~~~

Nouveau code :
~~~csharp
            int limit = Math.Max(1, _cpu._nativeBlockInstructionLimit);
            var instructions = new List<CapturedInstruction>(limit);
~~~

### Respecter le plafond sélectionné

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Capture.cs`

Code remplacé :
~~~csharp
instructions.Count < Cpu6502CompilationConstants.MaximumBlockInstructions
~~~

Nouveau code :
~~~csharp
instructions.Count < limit
~~~

### Couper devant une entrée Common encore disponible

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Capture.cs`

Code remplacé :
~~~csharp
                if (instructions.Count != 0 && _instructionBlockStarts.Contains(address))
                    break;
~~~

Nouveau code :
~~~csharp
                if (instructions.Count != 0 && _runtime!.HasEntry(new(address,
                        key.Mode, key.Variant, key.MemoryView, key.Continuation)))
                    break;
~~~

### Ne plus conserver de frontière après éviction

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Capture.cs`

Code remplacé :
~~~csharp
            _instructionBlockStarts.Add(checked((ushort)key.Pc));

~~~

Nouveau code :
~~~csharp

~~~

### La disponibilité du code reste dans Common

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Capture.cs`

Code remplacé :
~~~csharp
            if (directReads)
                for (int i = 0; i < emitter.EmittedInstructions; i++)
                    _directInstructionCoverage.Add(instructions[i].Address);

~~~

Nouveau code :
~~~csharp

~~~

### Supprimer la jonction par instructions interprétées

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Frontend.cs`

Code remplacé :
~~~csharp
            if (_cpu._portableAtomicInstructions)
            {
                int rejoined = 0;
                while (rejoined < Cpu6502CompilationConstants.MaximumBlockInstructions
                    && _cpu.AtInstructionBoundary && _cpu.CanDeferReadCycles
                    && !_instructionBlockStarts.Contains(_cpu._pc)
                    && _directInstructionCoverage.Contains(_cpu._pc))
                {
                    if (_canContinue?.Invoke() != true) return Dynarec.ExitReason.Stop;
                    InterpretInstruction();
                    rejoined++;
                }
                if (rejoined != 0 && _canContinue?.Invoke() != true)
                    return Dynarec.ExitReason.Stop;
            }

~~~

Nouveau code :
~~~csharp

~~~

### Ne plus réinitialiser les inventaires supprimés

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Frontend.cs`

Code remplacé :
~~~csharp
            _instructionBlockStarts.Clear();
            _directInstructionCoverage.Clear();

~~~

Nouveau code :
~~~csharp

~~~

### Mettre à jour l invalidation des services

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`

Code remplacé :
~~~csharp
            _instructionBlockStarts.Clear();
            _directInstructionCoverage.Clear();

~~~

Nouveau code :
~~~csharp

~~~

### Budget propre à la région réellement capturée

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Phases.cs`

Code remplacé :
~~~csharp
            private readonly uint _cycles;
~~~

Nouveau code :
~~~csharp
            private readonly uint _cycles;
            private readonly uint _blockCycles;
~~~

### Réserver suffisamment de cycles pour seize instructions

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Phases.cs`

Code remplacé :
~~~csharp
                _instructions = instructions;
~~~

Nouveau code :
~~~csharp
                _instructions = instructions;
                _blockCycles = instructions is null ? Cpu6502CompilationConstants.MaximumPhaseCycles
                    : checked((uint)instructions.Length * Cpu6502CompilationConstants.MaximumPhaseCycles);
~~~

### Garde de budget du bloc courant

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Phases.cs`

Code remplacé :
~~~csharp
immediate: Cpu6502CompilationConstants.MaximumBlockCycles,
~~~

Nouveau code :
~~~csharp
immediate: _blockCycles,
~~~

### Entrée secondaire sur le chemin par phases

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Phases.cs`

Code remplacé :
~~~csharp
                            Checkpoint(instruction.Address, _completedCycles);
                            _checkpointCycleBase = _completedCycles;
~~~

Nouveau code :
~~~csharp
                            EnterCapturedInstruction(instruction, reusable: true);
~~~

### Limiter les phases au budget de leur région

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Phases.cs`

Code remplacé :
~~~csharp
totalCycles >= (_instructions is null ? Cpu6502CompilationConstants.MaximumPhaseCycles : Cpu6502CompilationConstants.MaximumBlockCycles)
~~~

Nouveau code :
~~~csharp
totalCycles >= _blockCycles
~~~

### Entrées directes avec conservation des registres du parcours principal

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Direct.Reads.cs`

Code remplacé :
~~~csharp
                    Checkpoint(instruction.Address, _completedCycles);
                    _checkpointCycleBase = _completedCycles;
~~~

Nouveau code :
~~~csharp
                    EnterCapturedInstruction(instruction, reusable: EmittedInstructions != 0);
~~~

### Identifier explicitement les constantes du frontend

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Control.cs`

Code remplacé :
~~~csharp
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
~~~

Nouveau code :
~~~csharp
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
~~~

### Utiliser le nom explicite des constantes

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Control.cs`

Code remplacé :
~~~csharp
Constants.Cpu6502CompilationConstants.DefaultBlockInstructions
~~~

Nouveau code :
~~~csharp
Cpu6502CompilationConstants.DefaultBlockInstructions
~~~

### Nouveau fichier : entrees internes du 6502

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Entries.cs`

~~~csharp
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class PhaseEmitter
        {
            private void EnterCapturedInstruction(CapturedInstruction instruction, bool reusable)
            {
                Checkpoint(instruction.Address, _completedCycles);
                _checkpointCycleBase = _completedCycles;
                if (!reusable) return;

                var location = new Dynarec.TranslationLocation(instruction.Address,
                    _key.Mode, _key.Variant, _key.MemoryView, _key.Continuation);
                int incoming = _b.CreateBlock();
                int body = _b.CreateBlock();
                _b.Jump(incoming);
                _b.SelectBlock(incoming);
                _b.Jump(body);

                int entry = _b.CreateBlock();
                _b.AddEntry(location, entry);
                _b.SelectBlock(entry);
                _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None,
                    Dynarec.Value.None, immediate: _blockCycles,
                    auxiliary: _b.AddExit(location, [], false));

                Dynarec.Value[]? restored = null;
                if (_directRegisters is not null)
                {
                    restored = new Dynarec.Value[_directRegisters.Length];
                    for (int i = 0; i < restored.Length; i++)
                        restored[i] = LoadState(Cpu6502CompilationConstants.Offset(
                            (Cpu6502CompilationConstants.Word)i), Dynarec.DataType.I32);
                }
                _b.Jump(body);
                _b.SelectBlock(body);
                if (restored is not null)
                    for (int i = 0; i < restored.Length; i++)
                        _directRegisters![i] = _b.Phi(Dynarec.DataType.I32,
                            [new(incoming, _directRegisters[i]), new(entry, restored[i])]);
            }
        }
    }
}
~~~

### La carte Model A choisit explicitement le plafond seize

Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/BbcMicro.ModelA.Board.cs`

Code remplacé :
~~~csharp
        Cpu = new Cpu6502(this);
~~~

Nouveau code :
~~~csharp
        Cpu = new Cpu6502(this) { NativeBlockInstructionLimit = 16 };
~~~

### État du raccordement

Appliqué : plafond par instance de 16 par défaut et sélection explicite de la carte Model A ; cache existant de 32 Mio conservé ; capture arrêtée sur une entrée Common compatible encore disponible ; racines internes indépendantes avec garde de budget et phi pour les registres du chemin direct ; jonction interprétée historique retirée. Les accès RAM/ROM directs, les refus d'accès E/S, les interruptions et l'échéance _framePending de la carte sont conservés. Le format de sauvegarde invité n'est pas modifié.

Compilation du banc BBC Model A en Debug : zéro erreur, zéro avertissement. Aucune nouvelle mesure FPS ni exécution fonctionnelle du nouveau lot à ce stade. Le banc et les états existants sont conservés pour les essais demandés ensuite.

### Invocation du banc FPS avec ses compteurs existants

Le banc refuse le passage dynarec si `_diagnosticNativeInstructions` n'est pas compilé. Le premier lancement s'est arrêté avant la mesure dynarec ; le premier interpréteur avait donné 52,985 FPS. L'émulation n'a pas levé cette erreur : c'est une exigence du banc. Refaire les six mesures avec les mêmes builds portant le symbole de diagnostic prévu par Native.Counters.props.

Ancienne invocation sans compteur :
~~~powershell
dotnet build "artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.ModelA.Fps.Reference.csproj" --configuration Debug --no-restore
~~~
Invocation corrigée, à appliquer aussi à DebugOptimized et Release :
~~~powershell
dotnet build "artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.ModelA.Fps.Reference.csproj" --configuration Debug --no-restore "-p:CustomBeforeMicrosoftCommonTargets=F:\GW GUI\artifacts\Tests_Machines\Acorn\BBC Micro Model A\Benchmarks\Native.Counters.props" --output "F:\GW GUI\artifacts\Tests_Machines\Acorn\BBC Micro Model A\Current\Debug"
~~~
Aucun changement de code d'émulation pour satisfaire cette vérification ; le fichier de compteurs existant est conservé.
### Campagne FPS Blocs 16 terminée

Builds Current Debug, DebugOptimized et Release avec Native.Counters.props ; chauffe 10 s puis mesure 30 s. Même sauvegarde Elite, même image initiale et mêmes empreintes ROM/média sur les six passages. Les trois dynarecs ont terminé des instructions 6502 natives selon le compteur existant.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 53.268 | 53.964 |
| DebugOptimized | 317.660 | 277.672 |
| Release | 320.705 | 278.451 |

Ces mesures remplacent le statut précédent « aucune mesure à ce stade » pour ce lot. La ligne Blocs 16 du référentiel FPS est remplie. Le dynarec reste sous l'interpréteur en DebugOptimized et Release ; aucune correction supplémentaire appliquée pendant la campagne. Banc, compteurs, builds et états conservés.