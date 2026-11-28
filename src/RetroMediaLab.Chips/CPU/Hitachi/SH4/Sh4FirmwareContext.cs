using System.IO;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public readonly struct Sh4FirmwareContext
{
    private readonly Sh4Context _context;

    private Sh4FirmwareContext(Sh4Context context) => _context = context;

    public static Sh4FirmwareContext Active => new(Sh4Context.Active);

    public Sh4FirmwareMemory AddressSpace => new(_context.AddressSpace);

    public Span<uint> Registers => _context.Registers;
    public ref uint ProgramCounter => ref _context.ProgramCounter;
    public ref uint ProcedureRegister => ref _context.ProcedureRegister;
    public ref uint Gbr => ref _context.Gbr;
    public ref uint Ssr => ref _context.Ssr;
    public ref uint Spc => ref _context.Spc;
    public ref uint Sgr => ref _context.Sgr;
    public ref uint Dbr => ref _context.Dbr;
    public ref uint Vbr => ref _context.Vbr;
    public ref uint Fpul => ref _context.Fpul;

    public void SetBootStatus(uint status, bool t, uint fpscr)
    {
        _context.StatusRegister.Status = status;
        _context.StatusRegister.T = t;
        _context.OldStatusRegister.Status = status;
        _context.Fpscr.Full = fpscr;
        _context.OldFpscr.Full = fpscr;
    }

    public bool MmuEnabled => _context.Mmu.Enabled;

    public byte ReadMemory8(uint address) => _context.ReadMemory8(address);
    public ushort ReadMemory16(uint address) => _context.ReadMemory16(address);
    public uint ReadMemory32(uint address) => _context.ReadMemory32(address);
    public void WriteMemory8(uint address, byte value) => _context.WriteMemory8(address, value);
    public void WriteMemory16(uint address, ushort value) => _context.WriteMemory16(address, value);
    public void WriteMemory32(uint address, uint value) => _context.WriteMemory32(address, value);

    public delegate int TimerCallback(int tag, int scheduledCycles, int jitter, nint argument);

    public int RegisterTimer(int tag, TimerCallback callback) => _context.Scheduler.Register(tag, callback.Invoke);
    public void UnregisterTimer(int id) => _context.Scheduler.Unregister(id);
    public void RequestTimer(int id, int cycles) => _context.Scheduler.Request(id, cycles);
    public void SerializeTimer(BinaryWriter writer, int id) => _context.Scheduler.Serialize(writer, id);
    public void DeserializeTimer(BinaryReader reader, int id) => _context.Scheduler.Deserialize(reader, id);
}

public readonly unsafe struct Sh4FirmwareMemory
{
    private readonly Sh4AddressSpace _memory;

    internal Sh4FirmwareMemory(Sh4AddressSpace memory) => _memory = memory;

    public Span<byte> GetMemory(uint address, uint size) => _memory.GetMemory(address, size);
    public byte* GetMemoryPointer(uint address, uint size) => _memory.GetMemoryPointer(address, size);
    public byte* GetWritableMemoryPointer(uint address, uint size) => _memory.GetWritableMemoryPointer(address, size);
    public byte Read8WithoutMmu(uint address) => _memory.Read8WithoutMmu(address);
    public void Write8WithoutMmu(uint address, byte value) => _memory.Write8WithoutMmu(address, value);
    public void Write16WithoutMmu(uint address, ushort value) => _memory.Write16WithoutMmu(address, value);
    public void Write32WithoutMmu(uint address, uint value) => _memory.Write32WithoutMmu(address, value);
    public void WriteBlockWithoutMmu(uint address, uint* source, uint size) =>
        _memory.WriteBlockWithoutMmu(address, source, size);
}
