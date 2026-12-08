using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Interfaces;

public interface ISh7095ExternalBus
{
    bool BusAvailable { get; }
    /// <summary>Next signal change when the bus is unavailable. Uses the SH7095 clock domain.</summary>
    ulong NextSignalEvent { get; }
    /// <summary>CS0 width selected by mode pins, in bytes (1, 2 or 4).</summary>
    int Area0Width { get; }
    /// <summary>Pure timing query. Does not read data or change the device. Excludes BSC-generated cycles.</summary>
    int AdditionalWaitStates(in Sh7095BusCycle cycle);
    /// <summary>One completed beat. Refresh and mode-set are commands, not ordinary data reads.
    /// DmaSingleRead couples the addressed read to the DACK device input; DmaSingleWrite
    /// couples DACK device output to the addressed write in this same beat. The host owns
    /// both ends of that physical data bus. DmaChannel identifies the acknowledged device.
    /// This completion callback does not replace the electrical DACK edge timeline.</summary>
    Sh7095BusResponse Transfer(in Sh7095BusCycle cycle);
}
