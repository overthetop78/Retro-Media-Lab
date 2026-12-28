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
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required ushort Address { get; init; }
        public required byte BusValue { get; init; }
        public required byte DecodePins { get; init; }
        public required bool BusAddressKnown { get; init; }
        public required bool NRead { get; init; }
        public required bool NWrite { get; init; }
        public required bool? CsHigh { get; init; }
        public required bool? DackHigh { get; init; }
        public required bool ControllerBusActive { get; init; }
        public required byte[] Ic2 { get; init; }
        public required byte[] Ic12 { get; init; }
        public required byte[] Ic3 { get; init; }
        public required byte[] Ic5 { get; init; }
        public required byte[] Ic6 { get; init; }
        public required byte[] Ic4 { get; init; }
        public required byte[] Ic7 { get; init; }
        public required byte[] Ic14 { get; init; }
        public required byte[] Ic8 { get; init; }
        public required byte[] Ic9 { get; init; }
        public required byte[] Ic10 { get; init; }
        public required byte[] Ic11 { get; init; }
        public required long[] Deadlines { get; init; }
        public required uint ActiveParts { get; init; }
        public required long Time { get; init; }
        public required long Next { get; init; }
        public required long PublishedNext { get; init; }
        public required int NextPart { get; init; }
        public required bool GroupStableSeparator { get; init; }
        public required bool GroupDecoderDeadlines { get; init; }
        public required byte DriveLevels { get; init; }
        public required byte DriveKnown { get; init; }
        public required long ControllerClockOrigin { get; init; }
        public required long ControllerClockCount { get; init; }
        public required bool ControllerTimingPending { get; init; }
        public required bool ControllerIdle { get; init; }
        public required bool DividerCascadeDescribed { get; init; }
        public required bool SeparatorClockDescribed { get; init; }
        public required bool SeparatorCascadeDescribed { get; init; }
        public required bool SeparatorDeferred { get; init; }
        public required bool ReadDataHigh { get; init; }
        public required bool SeparatorRestoring { get; init; }
        public required bool SeparatorQdHigh { get; init; }
        public required bool GroupMaskedQb { get; init; }
    }
}
