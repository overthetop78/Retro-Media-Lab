using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Port = RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Memory;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{
    uint Port.Control => _memory.Control;
    bool Port.BootRomMapped => _memory.BootRomMapped;
    int Port.RamBytes => _memory.RamBytes;
    int Port.PageShift => _memory.PageShift;
    bool Port.VideoDmaEnabled => _memory.VideoDmaEnabled;
    bool Port.SoundDmaEnabled => _memory.SoundDmaEnabled;
    bool Port.CursorEnabled => _memory.CursorEnabled;
    bool Port.SoundInterrupt => _memory.SoundInterrupt;
    uint Port.VideoPointer => _memory.VideoPointer;
    uint Port.SoundPointer => _memory.SoundPointer;
    Action<bool>? Port.SoundInterruptChanged { get => _memory.SoundInterruptChanged; set => _memory.SoundInterruptChanged = value; }
    void Port.Reset(bool cold) => _memory.Reset(cold);
    void Port.ObserveCpuAddress(uint address) => _memory.ObserveCpuAddress(address);
    bool Port.TryReadLogicalWord(uint address, bool user, out uint value) => _memory.TryReadLogicalWord(address, user, out value);
    bool Port.TryReadLogicalByte(uint address, bool user, out byte value) => _memory.TryReadLogicalByte(address, user, out value);
    bool Port.TryWriteLogicalWord(uint address, uint value, bool user) => _memory.TryWriteLogicalWord(address, value, user);
    bool Port.TryWriteLogicalByte(uint address, byte value, bool user) => _memory.TryWriteLogicalByte(address, value, user);
    uint Port.ReadPhysicalWord(uint physical) => _memory.ReadPhysicalWord(physical);
    byte Port.ReadPhysicalByte(uint physical) => _memory.ReadPhysicalByte(physical);
    void Port.WritePhysicalWord(uint physical, uint value) => _memory.WritePhysicalWord(physical, value);
    void Port.WritePhysicalByte(uint physical, byte value) => _memory.WritePhysicalByte(physical, value);
    uint Port.ReadRomWord(uint address) => _memory.ReadRomWord(address);
    byte Port.ReadRomByte(uint address) => _memory.ReadRomByte(address);
    int Port.RomCycles(uint address, bool sequential) => _memory.RomCycles(address, sequential);
    void Port.WriteCam(uint address) => _memory.WriteCam(address);
    void Port.WriteRegister(uint address) => _memory.WriteRegister(address);
    void Port.BeginVideoFrame() => _memory.BeginVideoFrame();
    void Port.BeginCursorFrame() => _memory.BeginCursorFrame();
    void Port.ReadVideoBurst(Span<uint> words) => _memory.ReadVideoBurst(words);
    void Port.ReadCursorBurst(Span<uint> words) => _memory.ReadCursorBurst(words);
    void Port.ReadSoundBurst(Span<uint> words) => _memory.ReadSoundBurst(words);
    int Port.ContextSize => _memory.ContextSize;
    byte[] Port.SaveContext() => _memory.SaveContext();
    bool Port.CanLoadContext(ReadOnlySpan<byte> state) => _memory.CanLoadContext(state);
    void Port.LoadContext(ReadOnlySpan<byte> state) => _memory.LoadContext(state);
}
