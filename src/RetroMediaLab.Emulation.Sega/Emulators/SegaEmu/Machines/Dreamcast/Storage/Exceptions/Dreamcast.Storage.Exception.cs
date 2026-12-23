using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastStorageException(string path, Exception? inner = null)
    : IOException(path, inner);
