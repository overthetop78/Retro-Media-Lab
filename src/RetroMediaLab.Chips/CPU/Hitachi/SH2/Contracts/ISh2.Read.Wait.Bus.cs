namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

/// <summary>Optional readiness of selected CPU and DMA reads, before any read or register change.</summary>
public interface ISh2ReadWaitBus
{
    /// <summary>Stable for the lifetime of the connected CPU; false removes readiness queries from execution.</summary>
    bool ReadWaitEnabled { get; }
    /// <summary>Pure readiness query. Width is 1, 2 or 4 bytes; true defers the access.</summary>
    bool ShouldWaitForRead(uint address, int bytes);
}
