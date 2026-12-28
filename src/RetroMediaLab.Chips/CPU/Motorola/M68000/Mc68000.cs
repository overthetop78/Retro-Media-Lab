namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

public sealed class Mc68000 : IDisposable
{
    private readonly C68kInterface _processor = new();

    public Mc68000(M68000MemoryBus bus)
    {
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(bus.ReadByte);
        ArgumentNullException.ThrowIfNull(bus.ReadWord);
        ArgumentNullException.ThrowIfNull(bus.WriteByte);
        ArgumentNullException.ThrowIfNull(bus.WriteWord);
        bool initialized = false;
        try
        {
            if (_processor.Initialize() != 0)
                throw new InvalidOperationException(M68000InterfaceConstants.InitializationFailed);
            _processor.SetReadByte(bus.ReadByte);
            _processor.SetReadWord(bus.ReadWord);
            _processor.SetWriteByte(bus.WriteByte);
            _processor.SetWriteWord(bus.WriteWord);
            _processor.SetReadWindow(bus.ReadWindow);
            initialized = true;
        }
        finally
        {
            if (!initialized) _processor.Deinitialize();
        }
    }

    public bool UseDynarec { get => _processor.UseDynarec; set => _processor.UseDynarec = value; }
    public void Reset() => _processor.Reset();
    public int Execute(int cycles) => _processor.Execute(cycles);
    public void Synchronize() => _processor.Sync();
    public void SetInterruptLevel(int level) => _processor.SetInterruptLevel(level);
    public void SetFetch(uint lowAddress, uint highAddress, byte[] memory) =>
        _processor.SetFetch(lowAddress, highAddress, memory);
    public void NotifyWrite(uint address, uint bytes) => _processor.WriteNotify(address, bytes);
    public void ReleaseExecutionResources() => _processor.ReleaseExecutionResources();
    public void Dispose() => _processor.Deinitialize();
}
