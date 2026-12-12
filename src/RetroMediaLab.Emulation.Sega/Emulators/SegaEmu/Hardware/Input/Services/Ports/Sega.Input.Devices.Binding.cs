using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class SegaInput
{
    private uint InputCycles => SystemHardware.IsSixteenBit(system_hw) ? mainCycles : z80Cycles;

    public void gamepad_reset(int index)
    {
        gamepad[index].Reset(); wayPlay.Reset(); flipflop[index >> 2].Reset();
    }
    public void gamepad_refresh(int index) => gamepad[index].Refresh();
    public void gamepad_end_frame(int index, uint cycles) => gamepad[index].EndFrame(cycles);
    public byte gamepad_read(int index)
    {
        Gamepad device = gamepad[index];
        return device.Read(input.pad[index], device.Latency == 0 ? 0 : InputCycles);
    }
    public void gamepad_write(int index, byte data, byte mask)
    {
        Gamepad device = gamepad[index];
        uint cycles = (mask & Gamepad.Th) == 0 && device.State == 0 ? InputCycles : 0;
        device.Write(data, mask, (SegaInputDeviceType)input.dev[index], cycles);
    }
    public byte gamepad_1_read() => gamepad_read(0);
    public byte gamepad_2_read() => gamepad_read(4);
    public void gamepad_1_write(byte data, byte mask) => gamepad_write(0, data, mask);
    public void gamepad_2_write(byte data, byte mask) => gamepad_write(4, data, mask);
    public byte wayplay_1_read() => wayPlay.ReadPrimary(gamepad, input.dev, input.pad, InputCycles);
    public byte wayplay_2_read() => wayPlay.ReadSecondary();
    public void wayplay_1_write(byte data, byte mask) => wayPlay.WritePrimary(gamepad, input.dev, data, mask, InputCycles);
    public void wayplay_2_write(byte data, byte mask) => wayPlay.WriteSecondary(data, mask);
    private byte ReadMasterTap(int index) => input.dev[index] == (byte)SegaInputDeviceType.None ? dummy_read() : gamepad_read(index);
    public byte mastertap_1_read() => ReadMasterTap(flipflop[0].SelectedController);
    public byte mastertap_2_read() => ReadMasterTap(flipflop[1].SelectedController + 4);
    public void mastertap_1_write(byte data, byte mask) => flipflop[0].Write(data, mask);
    public void mastertap_2_write(byte data, byte mask) => flipflop[1].Write(data, mask);

    public void activator_reset(int index) => activator[index].Reset();
    public byte activator_read(int index) => activator[index].Read(input.pad[index << 2]);
    public void activator_write(int index, byte data, byte mask) => activator[index].Write(data, mask);
    public byte activator_1_read() => activator_read(0);
    public byte activator_2_read() => activator_read(1);
    public void activator_1_write(byte data, byte mask) => activator_write(0, data, mask);
    public void activator_2_write(byte data, byte mask) => activator_write(1, data, mask);

    public void paddle_reset(int port) { input.analog[port * 2] = Paddle.Center; paddle[port >> 2].Reset(); }
    public byte paddle_read(int port) => paddle[port >> 2].Read(input.pad[port], input.analog[port * 2], region_code < 128);
    public void paddle_write(int index, byte data, byte mask) => paddle[index].Write(data, mask);
    public byte paddle_1_read() => paddle_read(0);
    public byte paddle_2_read() => paddle_read(4);
    public void paddle_1_write(byte data, byte mask) => paddle_write(0, data, mask);
    public void paddle_2_write(byte data, byte mask) => paddle_write(1, data, mask);

    public void sportspad_reset(int port) { input.analog[port * 2] = input.analog[port * 2 + 1] = SportsPad.Center; sportspad[port >> 2].Reset(); }
    public byte sportspad_read(int port) => sportspad[port >> 2].Read(input.pad[port], input.analog[port * 2], input.analog[port * 2 + 1]);
    public void sportspad_write(int index, byte data, byte mask) => sportspad[index].Write(data, mask);
    public byte sportspad_1_read() => sportspad_read(0);
    public byte sportspad_2_read() => sportspad_read(4);
    public void sportspad_1_write(byte data, byte mask) => sportspad_write(0, data, mask);
    public void sportspad_2_write(byte data, byte mask) => sportspad_write(1, data, mask);

    public byte smash_read(int port) => Smash.Read(input.pad[port]);
    public byte smash_1_read() => smash_read(0);
    public byte smash_2_read() => smash_read(4);
    public void teamplayer_init(int port) => teamplayer[port].Initialize(port, input.dev);
    public void teamplayer_reset(int port) => teamplayer[port].Reset();
    public uint teamplayer_read(int port) => teamplayer[port].Read(port, input.dev, input.pad);
    public void teamplayer_write(int port, byte data, byte mask) => teamplayer[port].Write(data, mask);
    public byte teamplayer_1_read() => (byte)teamplayer_read(0);
    public byte teamplayer_2_read() => (byte)teamplayer_read(1);
    public void teamplayer_1_write(byte data, byte mask) => teamplayer_write(0, data, mask);
    public void teamplayer_2_write(byte data, byte mask) => teamplayer_write(1, data, mask);

    public void mouse_reset(int port) { input.analog[port * 2] = input.analog[port * 2 + 1] = 0; mice[port >> 2].Reset(); }
    internal byte ReadMouse(int port) => mice[port >> 2].Read(input.pad[port], input.analog[port * 2], input.analog[port * 2 + 1]);
    internal void WriteMouse(int port, byte data, byte mask) => mice[port >> 2].Write(data, mask);
    private byte Mouse1Read() => ReadMouse(0);
    private byte Mouse2Read() => ReadMouse(4);
    private void Mouse1Write(byte data, byte mask) => WriteMouse(0, data, mask);
    private void Mouse2Write(byte data, byte mask) => WriteMouse(4, data, mask);
    public void graphic_board_reset(int port) { input.analog[port * 2] = input.analog[port * 2 + 1] = GraphicBoard.Center; boards[port >> 2].Reset(); }
    internal byte ReadGraphicBoard(int port) => boards[port >> 2].Read(input.pad[port], input.analog[port * 2], input.analog[port * 2 + 1]);
    internal void WriteGraphicBoard(int port, byte data, byte mask) => boards[port >> 2].Write(data, mask);
    private byte GraphicBoard1Read() => ReadGraphicBoard(0);
    private byte GraphicBoard2Read() => ReadGraphicBoard(4);
    private void GraphicBoard1Write(byte data, byte mask) => WriteGraphicBoard(0, data, mask);
    private void GraphicBoard2Write(byte data, byte mask) => WriteGraphicBoard(4, data, mask);

    public void terebi_oekaki_reset() { input.analog[0] = input.analog[1] = TerebiOekaki.Center; tablet.Reset(); }
    public ushort terebi_oekaki_read() => tablet.Read(input.pad[0], input.analog[0], input.analog[1]);
    public void terebi_oekaki_write(byte data) => tablet.Write(data);
    public void xe_1ap_reset(int port) { input.analog[port * 2] = input.analog[port * 2 + 1] = input.analog[(port + 1) * 2] = Xe1Ap.Center; xe_1ap[port >> 2].Reset(); }
    public byte xe_1ap_read(int index) { int port = index << 2; return xe_1ap[index].Read(input.pad[port], input.analog[port * 2], input.analog[port * 2 + 1], input.analog[(port + 1) * 2]); }
    public void xe_1ap_write(int index, byte data, byte mask) => xe_1ap[index].Write(data, mask);
    public byte xe_1ap_1_read() => xe_1ap_read(0);
    public byte xe_1ap_2_read() => xe_1ap_read(1);
    public void xe_1ap_1_write(byte data, byte mask) => xe_1ap_write(0, data, mask);
    public void xe_1ap_2_write(byte data, byte mask) => xe_1ap_write(1, data, mask);
}
