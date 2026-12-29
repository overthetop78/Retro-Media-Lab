using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Contracts;

internal readonly record struct ColorTvGame6Settings(ColorTvGame6Revision Revision, M5881xSwitches Switches);
