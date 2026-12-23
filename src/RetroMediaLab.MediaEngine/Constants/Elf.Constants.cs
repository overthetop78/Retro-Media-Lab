namespace RetroMediaLab.MediaEngine.Constants;

internal static class ElfConstants
{
    internal static ReadOnlySpan<byte> Signature => "\u007fELF"u8;
    internal const int ClassOffset = 4;
    internal const int EncodingOffset = 5;
    internal const int IdentificationVersionOffset = 6;
    internal const int VersionOffset = 20;
    internal const int EntryPointOffset = 24;
    internal const int MachineOffset = 18;
    internal const byte Class32 = 1;
    internal const byte Class64 = 2;
    internal const byte LittleEndian = 1;
    internal const byte BigEndian = 2;
    internal const uint LoadableSegment = 1;
    internal const byte CurrentVersion = 1;
    internal const ushort ExtendedProgramCount = 0xffff;
    internal const int HeaderSize32 = 52;
    internal const int HeaderSize64 = 64;
    internal const int ProgramEntrySize32 = 32;
    internal const int ProgramEntrySize64 = 56;
    internal const int SectionEntrySize32 = 40;
    internal const int SectionEntrySize64 = 64;
    internal const int ProgramOffset32 = 28;
    internal const int ProgramOffset64 = 32;
    internal const int SectionOffset32 = 32;
    internal const int SectionOffset64 = 40;
    internal const int HeaderSizeOffset32 = 40;
    internal const int HeaderSizeOffset64 = 52;
    internal const int ProgramEntrySizeOffset32 = 42;
    internal const int ProgramEntrySizeOffset64 = 54;
    internal const int ProgramCountOffset32 = 44;
    internal const int ProgramCountOffset64 = 56;
    internal const int SectionEntrySizeOffset32 = 46;
    internal const int SectionEntrySizeOffset64 = 58;
    internal const int SectionCountOffset32 = 48;
    internal const int SectionCountOffset64 = 60;
    internal const int SectionNamesIndexOffset32 = 50;
    internal const int SectionNamesIndexOffset64 = 62;
    internal const int SegmentOffset32 = 4;
    internal const int SegmentOffset64 = 8;
    internal const int SegmentAddress32 = 8;
    internal const int SegmentAddress64 = 16;
    internal const int SegmentFileSize32 = 16;
    internal const int SegmentFileSize64 = 32;
    internal const int SegmentMemorySize32 = 20;
    internal const int SegmentMemorySize64 = 40;
}
