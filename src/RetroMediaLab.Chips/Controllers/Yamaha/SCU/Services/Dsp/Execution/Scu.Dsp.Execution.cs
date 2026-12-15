namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void ExecuteSlice(uint cycles)
    {
        unchecked
        {
            ulong total = (ulong)cycles + _dspClockRemainder;
            uint timing = (uint)(total / DspClockDivider);
            _dspClockRemainder = (uint)(total % DspClockDivider);
            int dmaCycles = (int)cycles;
            if (_dspHardware.ProgControlPort.EX != 0)
            {
                if (_dspExecutionMode != ScuDspExecutionMode.Interpreter)
                    ExecuteDspCompiled(timing, ref dmaCycles);
                else
                    ExecuteDspInterpreter(timing, ref dmaCycles);
            }

            if (dmaCycles > 0)
                ScuDmaTickAll((uint)dmaCycles);
        }
    }
}
