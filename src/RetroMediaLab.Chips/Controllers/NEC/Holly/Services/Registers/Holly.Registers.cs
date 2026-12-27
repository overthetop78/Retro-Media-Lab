namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

internal sealed partial class HollyRegisters
{
    internal HollyRegisters(Holly holly) => _holly = holly;

    internal void Reset() => System.Array.Clear(Registers);
    internal void Terminate() { }
}
