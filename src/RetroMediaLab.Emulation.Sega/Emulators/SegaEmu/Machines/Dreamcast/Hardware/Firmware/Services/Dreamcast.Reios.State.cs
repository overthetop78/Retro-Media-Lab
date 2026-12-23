using System.IO;
using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed unsafe partial class DreamcastReios
{
    internal void Serialize(BinaryWriter writer) => writer.Write(_bootSectors);

    internal void Deserialize(BinaryReader reader)
    {
        uint sectors = reader.ReadUInt32();
        uint ramSize = _owner.Sh4.Platform.RamSize;
        if (ramSize < BootProgramOffset ||
            sectors > (ramSize - BootProgramOffset) / IEmulationGdRomDisc.DataSectorSize)
            throw new InvalidDataException();
        _bootSectors = sectors;
    }
}
