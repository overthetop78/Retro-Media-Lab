using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed unsafe partial class DreamcastIsoFileSystem
{
    private readonly GdRomMedia.DiscReader _disc;
    private readonly uint _baseFad;

    internal partial Directory GetRoot();

    internal abstract class Entry(DreamcastIsoFileSystem fileSystem)
    {
        protected DreamcastIsoFileSystem FileSystem { get; } = fileSystem;
        internal abstract bool IsDirectory { get; }
        internal string Name { get; set; } = string.Empty;
        internal uint StartFad { get; set; }
        internal uint Length { get; set; }
    }

    internal sealed partial class Directory(DreamcastIsoFileSystem fileSystem) : Entry(fileSystem)
    {
        internal byte[] Data { get; set; } = [];
        private uint _index;

        internal override bool IsDirectory => true;
        internal partial Entry? GetEntry(string name);
        internal partial List<Entry> List();

        private partial void Reset();
        private partial Entry? NextEntry();
    }

    internal sealed partial class File(DreamcastIsoFileSystem fileSystem) : Entry(fileSystem)
    {
        internal override bool IsDirectory => false;
        internal uint Size => Length;
        internal partial uint Read(Span<byte> buffer, uint offset = 0);
    }
}
