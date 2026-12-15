namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void RebaseStopwatch(uint cycles)
    {
        unchecked
        {
            int ticks = unchecked((int)(((cycles - unchecked((uint)(Stopwatch))) / unchecked((uint)((384 * 4))))));
            _registers[((12 >> 1))].Word = unchecked((ushort)(((unchecked((int)(_registers[((12 >> 1))].Word)) + ticks) & 4095)));
            Stopwatch += unchecked((int)((unchecked((uint)((ticks * (384 * 4)))) - cycles)));
        }
    }
}
