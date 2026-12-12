namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralHardwareIdentity
{
    public ushort? VendorId { get; init; }

    public ushort? ProductId { get; init; }

    public ushort? HardwareRevision { get; init; }

    public string? HardwareReference { get; init; }

    public string? InterfaceId { get; init; }
}
