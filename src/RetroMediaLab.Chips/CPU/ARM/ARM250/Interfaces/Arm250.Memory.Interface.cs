
namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces;
/// <summary>Accès matériel au bloc, emprunté à son composant propriétaire ; aucune instance ni liaison inter-puces possédée.</summary>
public interface IArm250Memory
{
    uint Control { get; }

    bool BootRomMapped { get; }

    int RamBytes { get; }

    int PageShift { get; }

    bool VideoDmaEnabled { get; }

    bool SoundDmaEnabled { get; }

    bool CursorEnabled { get; }

    bool SoundInterrupt { get; }

    uint VideoPointer { get; }

    uint SoundPointer { get; }

    Action<bool>? SoundInterruptChanged { get; set; }

    void Reset(bool cold);
    void ObserveCpuAddress(uint address);
    bool TryReadLogicalWord(uint address, bool user, out uint value);
    bool TryReadLogicalByte(uint address, bool user, out byte value);
    bool TryWriteLogicalWord(uint address, uint value, bool user);
    bool TryWriteLogicalByte(uint address, byte value, bool user);
    uint ReadPhysicalWord(uint physical);
    byte ReadPhysicalByte(uint physical);
    void WritePhysicalWord(uint physical, uint value);
    void WritePhysicalByte(uint physical, byte value);
    uint ReadRomWord(uint address);
    byte ReadRomByte(uint address);
    int RomCycles(uint address, bool sequential);
    void WriteCam(uint address);
    void WriteRegister(uint address);
    void BeginVideoFrame();
    void BeginCursorFrame();
    void ReadVideoBurst(Span<uint> words);
    void ReadCursorBurst(Span<uint> words);
    void ReadSoundBurst(Span<uint> words);
    int ContextSize { get; }
    byte[] SaveContext();
    bool CanLoadContext(ReadOnlySpan<byte> state);
    void LoadContext(ReadOnlySpan<byte> state);
}
