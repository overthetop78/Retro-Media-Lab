using RetroMediaLab.Chips.Audio.YueXin.YX5200.Enums;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

public readonly record struct Yx5200MediaAddress(Yx5200MediaDevice Device, Yx5200MediaKind Kind, ushort Folder, ushort Index);
