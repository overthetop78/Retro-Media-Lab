using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Contracts;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Models;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Variants.NEC.UPD780C1.Models;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;

public sealed partial class CpuZ80
{
    /// <summary>Limites électriques du grade NEC µPD780C-1, choisies par le propriétaire.</summary>
    public static Z80BusTiming Upd780C1MaximumTiming => Upd780C1Profile.Timing;

    /// <summary>Crée la variante NEC µPD780C-1 avec son profil matériel immuable.</summary>
    public static CpuZ80 CreateUpd780C1(Z80Registers initialRegisters,
        Z80InterruptState initialInterrupts, byte initialInputData, Z80BusTiming? timing = null)
        => new(Upd780C1Profile.Hardware, timing ?? Upd780C1Profile.Timing,
            initialRegisters, initialInterrupts, initialInputData);
}
