using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Enums;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Models;
using Z80PinEncoding = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80PinEncoding;
using Z80BusLines = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80BusLines;
using Z80BusStepAction = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Enums.Z80BusStepAction;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;

/// <summary>Données constantes des chronogrammes Zilog 03-0027-02 p.3–5,
/// NEC p.4-10–4-12. La phase et l'exécution restent au séquenceur unique.</summary>
internal sealed class Z80BusWaveforms
{
    internal readonly Z80BusStep[][] Cycles;

    internal Z80BusWaveforms(Z80BusTiming t)
    {
        Cycles = new Z80BusStep[6][];
        foreach (var cycle in Enum.GetValues<Z80BusCycle>())
        {
            bool fetch = cycle == Z80BusCycle.OpcodeFetch;
            bool ack = cycle == Z80BusCycle.InterruptAcknowledge;
            bool io = cycle is Z80BusCycle.IoRead or Z80BusCycle.IoWrite;
            bool write = cycle is Z80BusCycle.MemoryWrite or Z80BusCycle.IoWrite;
            var steps = new Z80BusStep[ack ? 13 : fetch || io ? 9 : 7];
            Cycles[(int)cycle] = steps;
            steps[0] = Step(Z80BusStepAction.BeginAddress, (Z80BusLines.Address, 0, t.Address),
                (Z80BusLines.M1, fetch || ack ? 0 : 1, fetch || ack ? t.M1Assert : t.M1Release));
            if (ack)
            {
                steps[5] = Step(Z80BusStepAction.None, (Z80BusLines.Io, 0, t.IoAssertFalling));
                steps[7] = Step(Z80BusStepAction.Wait);
                steps[8] = Step(Z80BusStepAction.Sample | Z80BusStepAction.RefreshAddress, (Z80BusLines.Io, 1, t.IoRelease),
                    (Z80BusLines.M1, 1, t.M1Release), (Z80BusLines.Address, 0, t.Address), (Z80BusLines.Refresh, 0, t.RefreshAssert));
                steps[9] = Step(Z80BusStepAction.None, (Z80BusLines.Memory, 0, t.MemoryAssert));
                steps[11] = Step(Z80BusStepAction.None, (Z80BusLines.Memory, 1, t.MemoryRelease));
                steps[12] = Step(Z80BusStepAction.Complete, (Z80BusLines.Refresh, 1, t.RefreshRelease));
            }
            else if (io)
            {
                if (write) steps[1] = Step(Z80BusStepAction.WriteData, (Z80BusLines.Data, 0, t.Data));
                steps[2] = Step(Z80BusStepAction.None, (Z80BusLines.Io, 0, t.IoAssertRising),
                    (write ? Z80BusLines.Write : Z80BusLines.Read, 0, write ? t.WriteAssertRising : t.ReadAssertRising));
                steps[5] = Step(Z80BusStepAction.Wait);
                steps[7] = Step(write ? Z80BusStepAction.None : Z80BusStepAction.Sample, (Z80BusLines.Io, 1, t.IoReleaseFalling),
                    (write ? Z80BusLines.Write : Z80BusLines.Read, 1, write ? t.WriteRelease : t.ReadReleaseFalling));
                steps[8] = write ? Step(Z80BusStepAction.CompleteWrite, (Z80BusLines.Data, -1, t.DataFloat)) : Step(Z80BusStepAction.Complete);
            }
            else
            {
                steps[1] = write
                    ? Step(Z80BusStepAction.WriteData, (Z80BusLines.Memory, 0, t.MemoryAssert), (Z80BusLines.Data, 0, t.Data))
                    : Step(Z80BusStepAction.None, (Z80BusLines.Memory, 0, t.MemoryAssert), (Z80BusLines.Read, 0, t.ReadAssertFalling));
                steps[3] = write ? Step(Z80BusStepAction.Wait, (Z80BusLines.Write, 0, t.WriteAssertFalling)) : Step(Z80BusStepAction.Wait);
                if (fetch)
                {
                    steps[4] = Step(Z80BusStepAction.Sample | Z80BusStepAction.RefreshAddress, (Z80BusLines.Read, 1, t.ReadRelease),
                        (Z80BusLines.Memory, 1, t.MemoryRelease), (Z80BusLines.M1, 1, t.M1Release),
                        (Z80BusLines.Address, 0, t.Address), (Z80BusLines.Refresh, 0, t.RefreshAssert));
                    steps[5] = Step(Z80BusStepAction.None, (Z80BusLines.Memory, 0, t.MemoryAssert));
                    steps[7] = Step(Z80BusStepAction.None, (Z80BusLines.Memory, 1, t.MemoryRelease));
                    steps[8] = Step(Z80BusStepAction.Complete, (Z80BusLines.Refresh, 1, t.RefreshRelease));
                }
                else
                {
                    steps[5] = Step(write ? Z80BusStepAction.None : Z80BusStepAction.Sample, (Z80BusLines.Memory, 1, t.MemoryRelease),
                        (write ? Z80BusLines.Write : Z80BusLines.Read, 1, write ? t.WriteRelease : t.ReadReleaseFalling));
                    steps[6] = write ? Step(Z80BusStepAction.CompleteWrite, (Z80BusLines.Data, -1, t.DataFloat)) : Step(Z80BusStepAction.Complete);
                }
            }
        }
    }

    private static Z80BusStep Step(Z80BusStepAction action, params (int Line, int Value, long Delay)[] outputs)
    {
        ulong mask = 0, targets = 0;
        uint lines = 0;
        var delays = new long[Z80BusLines.Count];
        foreach (var (line, value, delay) in outputs)
        {
            ulong bits = line == Z80BusLines.Address ? (ulong)(ushort)value | Z80PinEncoding.AddressDriven
                : line == Z80BusLines.Data ? value < 0 ? 0 : ((ulong)(byte)value << Z80PinEncoding.DataShift) | Z80PinEncoding.DataDriven
                : value != 0 ? Z80PinEncoding.Masks[line] : Z80PinEncoding.DrivenMasks[line];
            mask |= Z80PinEncoding.Masks[line]; targets |= bits; lines |= 1u << line; delays[line] = delay;
        }
        return new(mask, targets, lines, delays, action);
    }
}
