using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139 : IRtl8139
{
    private readonly Rtl8139State _state;

    public Rtl8139(ReadOnlySpan<byte> macAddress, IRtl8139Bus bus)
    {
        ArgumentNullException.ThrowIfNull(bus);
        if (macAddress.Length != 6)
            throw new ArgumentException("An Ethernet MAC address must contain six bytes.", nameof(macAddress));

        _state = Init(new Rtl8139NicConfig(macAddress.ToArray()), bus);
        try { Realize(_state); }
        catch { Destroy(_state); throw; }
    }

    public ReadOnlySpan<byte> PciConfiguration => _state.Pci.Config;
    public ulong ReadPort(ulong address, uint size) => ReadPort(_state, address, size);
    public void WritePort(ulong address, ulong value, uint size) => WritePort(_state, address, value, size);
    public void Reset() => Reset(_state);
    public bool CanReceive() => CanReceive(_state);
    public nint Receive(ReadOnlySpan<byte> frame) => Receive(_state, frame);
    public void Serialize(BinaryWriter writer) => Serialize(_state, writer);
    public bool Deserialize(BinaryReader reader, int version) => Deserialize(_state, reader, version);
    public void Dispose() => Destroy(_state);

    [Conditional("DEBUG_RTL8139")]
    private static void Log(string message) => Debug.WriteLine(message);

    private static void Unrealize(Rtl8139State state)
    {
        state.Bus.SetInterrupt(0);
        if (state.TimerSchedulerId >= 0)
            state.Bus.RequestEvent(state.TimerSchedulerId, -1);
    }

    internal static void Realize(Rtl8139State state)
    {
        Rtl8139PciDevice pci = state.Pci;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(pci.Config, Rtl8139PciDevice.VendorRealtek);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(pci.Config.AsSpan(2), Rtl8139PciDevice.DeviceRealtek8139);
        pci.Config[8] = 0x10;
        pci.Config[0x0b] = 2;
        pci.WriteMask[4] = 0x47; // IO, memory, bus master, parity response.
        pci.WriteMask[5] = 0x01; // SERR enable; FBTB is conditional on Config3.
        pci.WriteMask[0x3c] = 0xff;
        pci.Config[Rtl8139PciDevice.InterruptPin] = 1;
        pci.Config[Rtl8139PciDevice.CapabilityList] = 0xdc;
        state.BarIo.Size = 0x100;
        state.BarMemory.Size = 0x100;
        RegisterPciBar(state.Bus, pci, 0, Rtl8139PciDevice.BaseAddressSpaceIo, state.BarIo);
        RegisterPciBar(state.Bus, pci, 1, Rtl8139PciDevice.BaseAddressSpaceMemory, state.BarMemory);

        byte[] mac = state.Config.MacAddress;
        state.Eeprom.Contents[0] = 0x8129;
        state.Eeprom.Contents[1] = Rtl8139PciDevice.VendorRealtek;
        state.Eeprom.Contents[2] = Rtl8139PciDevice.DeviceRealtek8139;
        state.Eeprom.Contents[7] = (ushort)(mac[0] | mac[1] << 8);
        state.Eeprom.Contents[8] = (ushort)(mac[2] | mac[3] << 8);
        state.Eeprom.Contents[9] = (ushort)(mac[4] | mac[5] << 8);


    }

    internal static Rtl8139State Init(Rtl8139NicConfig config, IRtl8139Bus bus)
    {
        var state = new Rtl8139State(config, bus);
        state.SchedulerId = bus.RegisterEvent(() => ScheduledLinkChange(state));
        try
        {
            state.TimerSchedulerId = bus.RegisterEvent(() => TimerExpired(state));
            return state;
        }
        catch
        {
            bus.UnregisterEvent(state.SchedulerId);
            throw;
        }
    }

    internal static void Destroy(Rtl8139State state)
    {
        try
        {
            Unrealize(state);
        }
        finally
        {
            try { state.Bus.UnregisterEvent(state.SchedulerId); }
            finally { if (state.TimerSchedulerId >= 0) state.Bus.UnregisterEvent(state.TimerSchedulerId); }
        }
    }
}
