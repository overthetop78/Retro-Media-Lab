using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Contracts;

internal readonly record struct ColorTvGame15Settings(ColorTvGame15Revision Revision, M5881xSwitches Switches);
