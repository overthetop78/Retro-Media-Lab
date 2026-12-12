using RetroMediaLab.Chips.IO.Yamaha.YM6046;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class SegaInput
{
    private sealed class IoPort : IYm6046Port
    {
        public Action<byte, byte> data_w = null!;
        public Func<byte> data_r = null!;
        public Func<byte> Read => data_r;
        public Action<byte, byte> Write => data_w;
    }
    private readonly IoPort[] port = [new(), new(), new()];
    private byte versionPins => _bus.VersionPins;

    private bool IsBiosMapped() => _bus.BootRomMapped;

    private void sms_cart_switch(byte mode) => _bus.SwitchSmsCartridge(mode);
    public void InitializeIo() => io_init();
    public void ResetIo() => io_reset();
    public void Write68K(uint offset, uint data) => _megaDriveIo!.Write(offset, data);
    public uint Read68K(uint offset) => _megaDriveIo!.Read(offset);
    public void WriteZ80(uint offset, uint data, uint cycles) => io_z80_write(offset, data, cycles);
    public uint ReadZ80(uint offset) => io_z80_read(offset);
    public void WriteGameGear(uint offset, uint data) => io_gg_write(offset, data);
    public uint ReadGameGear(uint offset) => io_gg_read(offset);
    private Func<byte>? _extensionRead;
    private Action<byte, byte>? _extensionWrite;
    public bool HasExtensionPort { get; init; }
    public void ConnectExtensionPort(Func<byte>? read, Action<byte, byte>? write)
    {
        if (!HasExtensionPort)
            throw new InvalidOperationException(SegaInputDiagnostics.ExtensionPortUnavailable);

        _extensionRead = read;
        _extensionWrite = write;
        port[2].data_r = read ?? dummy_read;
        port[2].data_w = write ?? dummy_write;
        _megaDriveIo?.BindPort(2, port[2]);
    }
    public void dummy_write(byte data, byte mask)
    {
        unchecked
        {

        }
    }
    public byte dummy_read()
    {
        unchecked
        {
            return unchecked((byte)(127));
        }
    }
}
