using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.MEMC.Common.Services;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.MEMC.VL86C110.Services;

/// <summary>VLSI VL86C110, contrôleur MEMC monté comme composant distinct.</summary>
public sealed class Vl86C110(int ramBytes, ReadOnlyMemory<byte> rom) : MemcCore(ramBytes, rom);
