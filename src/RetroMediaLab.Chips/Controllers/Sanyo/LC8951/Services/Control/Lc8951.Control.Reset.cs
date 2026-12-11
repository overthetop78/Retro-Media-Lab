using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private void ClearState()
    {
        _signalGeneration++;
        _hostState?.Reset();
        _serialState?.Reset();
        ResetDecoderState();
        cdc.ifstat = default;
        cdc.ifctrl = default;
        cdc.dbc = default;
        cdc.dac = default;
        cdc.pt = default;
        cdc.wa = default;
        cdc.ctrl.AsSpan().Clear();
        cdc.head.AsSpan().Clear();
        cdc.stat.AsSpan().Clear();
        cdc.cycles.AsSpan().Clear();
        cdc.ram.AsSpan().Clear();
        cdc.irq = default;
        cdc.dma_w = cdc.halted_dma_w = null;
    }

    private void cdc_reset()
    {
        _signalGeneration++;
        unchecked
        {
            cdc.ifstat = unchecked((byte)(InterfaceResetStatus));
            cdc.ifctrl = unchecked((byte)(0));
            cdc.ctrl[Control0Index] = unchecked((byte)(0));
            cdc.ctrl[Control1Index] = unchecked((byte)(0));
            cdc.stat[StatusDecodeIndex] = unchecked((byte)(0));
            cdc.stat[StatusHeaderErrorIndex] = unchecked((byte)(0));
            cdc.stat[StatusModeIndex] = unchecked((byte)(0));
            cdc.stat[StatusValidationIndex] = unchecked((byte)(StatusNotValidated));
            new ArrayPointer<byte>(cdc.head, (int)(0) * 4)[(int)(0)] = unchecked((byte)(0));
            new ArrayPointer<byte>(cdc.head, (int)(0) * 4)[(int)(1)] = unchecked((byte)(0));
            new ArrayPointer<byte>(cdc.head, (int)(0) * 4)[(int)(2)] = unchecked((byte)(0));
            new ArrayPointer<byte>(cdc.head, (int)(0) * 4)[(int)(3)] = unchecked((byte)(1));
            new ArrayPointer<byte>(cdc.head, (int)(1) * 4)[(int)(0)] = unchecked((byte)(0));
            new ArrayPointer<byte>(cdc.head, (int)(1) * 4)[(int)(1)] = unchecked((byte)(0));
            new ArrayPointer<byte>(cdc.head, (int)(1) * 4)[(int)(2)] = unchecked((byte)(0));
            new ArrayPointer<byte>(cdc.head, (int)(1) * 4)[(int)(3)] = unchecked((byte)(0));
            cdc.cycles[DmaCycleIndex] = (cdc.cycles[IrqCycleIndex] = 0);
            cdc.dma_w = (cdc.halted_dma_w = null);
            cdc.irq = unchecked((byte)(0));
            _hostState?.Reset();
            _serialState?.Reset();
            ResetDecoderState();

            _bus.ResetHostInterface();
            HostSignalsChanged?.Invoke();
        }
    }
}
