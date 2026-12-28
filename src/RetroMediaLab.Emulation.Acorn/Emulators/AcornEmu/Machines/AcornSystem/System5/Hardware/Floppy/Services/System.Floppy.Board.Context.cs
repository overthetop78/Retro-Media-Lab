using System.IO;
using System.Text.Json;
using SystemFloppyBoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Constants.SystemFloppyBoardConstants;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Interfaces;
using System.Numerics;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS00.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS00.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN7438.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN7438.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS393.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS393.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS93.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS93.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4020B.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4020B.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4013B.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4013B.Services;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Enums;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Services;

internal sealed partial class SystemFloppyBoard
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = SystemFloppyBoardConstants.StateVersion,
        Address = _address,
        BusValue = _busValue,
        DecodePins = _decodePins,
        BusAddressKnown = _busAddressKnown,
        NRead = _nRead,
        NWrite = _nWrite,
        CsHigh = _csHigh,
        DackHigh = _dackHigh,
        ControllerBusActive = _controllerBusActive,
        Ic2 = _ic2.SaveContext(),
        Ic12 = _ic12.SaveContext(),
        Ic3 = _ic3.SaveContext(),
        Ic5 = _ic5.SaveContext(),
        Ic6 = _ic6.SaveContext(),
        Ic4 = _ic4.SaveContext(),
        Ic7 = _ic7.SaveContext(),
        Ic14 = _ic14.SaveContext(),
        Ic8 = _ic8.SaveContext(),
        Ic9 = _ic9.SaveContext(),
        Ic10 = _ic10.SaveContext(),
        Ic11 = _ic11.SaveContext(),
        Deadlines = _deadlines,
        ActiveParts = _activeParts,
        Time = _time,
        Next = _next,
        PublishedNext = _publishedNext,
        NextPart = _nextPart,
        GroupStableSeparator = _groupStableSeparator,
        GroupDecoderDeadlines = _groupDecoderDeadlines,
        DriveLevels = _driveLevels,
        DriveKnown = _driveKnown,
        ControllerClockOrigin = _controllerClockOrigin,
        ControllerClockCount = _controllerClockCount,
        ControllerTimingPending = _controllerTimingPending,
        ControllerIdle = _controllerIdle,
        DividerCascadeDescribed = _dividerCascadeDescribed,
        SeparatorClockDescribed = _separatorClockDescribed,
        SeparatorCascadeDescribed = _separatorCascadeDescribed,
        SeparatorDeferred = _separatorDeferred,
        ReadDataHigh = _readDataHigh,
        SeparatorRestoring = _separatorRestoring,
        SeparatorQdHigh = _separatorQdHigh,
        GroupMaskedQb = _groupMaskedQb,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != SystemFloppyBoardConstants.StateVersion ||
            s.Ic2 is null || !_ic2.CanLoadContext(s.Ic2) ||
            s.Ic12 is null || !_ic12.CanLoadContext(s.Ic12) ||
            s.Ic3 is null || !_ic3.CanLoadContext(s.Ic3) ||
            s.Ic5 is null || !_ic5.CanLoadContext(s.Ic5) ||
            s.Ic6 is null || !_ic6.CanLoadContext(s.Ic6) ||
            s.Ic4 is null || !_ic4.CanLoadContext(s.Ic4) ||
            s.Ic7 is null || !_ic7.CanLoadContext(s.Ic7) ||
            s.Ic14 is null || !_ic14.CanLoadContext(s.Ic14) ||
            s.Ic8 is null || !_ic8.CanLoadContext(s.Ic8) ||
            s.Ic9 is null || !_ic9.CanLoadContext(s.Ic9) ||
            s.Ic10 is null || !_ic10.CanLoadContext(s.Ic10) ||
            s.Ic11 is null || !_ic11.CanLoadContext(s.Ic11) ||
            s.Deadlines is null || s.Deadlines.Length != _deadlines.Length ||
            s.GroupStableSeparator != _groupStableSeparator) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _address = s.Address;
        _busValue = s.BusValue;
        _decodePins = s.DecodePins;
        _busAddressKnown = s.BusAddressKnown;
        _nRead = s.NRead;
        _nWrite = s.NWrite;
        _csHigh = s.CsHigh;
        _dackHigh = s.DackHigh;
        _controllerBusActive = s.ControllerBusActive;
        _ic2.LoadContext(s.Ic2);
        _ic12.LoadContext(s.Ic12);
        _ic3.LoadContext(s.Ic3);
        _ic5.LoadContext(s.Ic5);
        _ic6.LoadContext(s.Ic6);
        _ic4.LoadContext(s.Ic4);
        _ic7.LoadContext(s.Ic7);
        _ic14.LoadContext(s.Ic14);
        _ic8.LoadContext(s.Ic8);
        _ic9.LoadContext(s.Ic9);
        _ic10.LoadContext(s.Ic10);
        _ic11.LoadContext(s.Ic11);
        s.Deadlines.CopyTo(_deadlines, 0);
        _activeParts = s.ActiveParts;
        _time = s.Time;
        _next = s.Next;
        _publishedNext = s.PublishedNext;
        _nextPart = s.NextPart;
        _groupDecoderDeadlines = s.GroupDecoderDeadlines;
        _driveLevels = s.DriveLevels;
        _driveKnown = s.DriveKnown;
        _controllerClockOrigin = s.ControllerClockOrigin;
        _controllerClockCount = s.ControllerClockCount;
        _controllerTimingPending = s.ControllerTimingPending;
        _controllerIdle = s.ControllerIdle;
        _dividerCascadeDescribed = s.DividerCascadeDescribed;
        _separatorClockDescribed = s.SeparatorClockDescribed;
        _separatorCascadeDescribed = s.SeparatorCascadeDescribed;
        _separatorDeferred = s.SeparatorDeferred;
        _readDataHigh = s.ReadDataHigh;
        _separatorRestoring = s.SeparatorRestoring;
        _separatorQdHigh = s.SeparatorQdHigh;
        _groupMaskedQb = s.GroupMaskedQb;
    }
}
