using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private void cdc_reg_w(byte address, byte data)
    {
        AdvanceDecoder(sub_cycles);
        unchecked
        {
            switch (address)
            {
                case RegisterCommand:
                    TryWriteStatus(data);
                    break;
                case RegisterInterface:
                {
                    byte prev_irq = cdc.irq;
                    cdc.irq = unchecked((byte)((((~unchecked((int)(cdc.ifstat))) & unchecked((int)(data))) & InterruptMask)));
                    if (cdc.irq != 0 && prev_irq == 0)
                        _bus.RequestInterrupt();

                    if ((!((unchecked((int)(data)) & IfctrlDataOutput) != 0)))
                    {
                        cdc.ifstat |= unchecked((byte)(DataTransferIdle));
                        cdc.dma_w = (cdc.halted_dma_w = null);
                    }

                    cdc.ifctrl = data;
                    if (_hostState is not null)
                    {
                        if ((data & IfctrlStatusOutput) == 0) _hostState.StatusHead = _hostState.StatusCount = 0;
                        RefreshStatusHandshake();
                        HostSignalsChanged?.Invoke();
                    }
                    break;
                }

                case RegisterByteCountLow:
                    cdc.dbc.Low = data;
                    break;
                case RegisterByteCountHigh:
                    cdc.dbc.High = unchecked((byte)((unchecked((int)(data)) & ByteCountHighMask)));
                    break;
                case RegisterDataAddressLow:
                    cdc.dac.Low = data;
                    break;
                case RegisterDataAddressHigh:
                    cdc.dac.High = data;
                    break;
                case RegisterTransferTrigger:
                {
                    if (((unchecked((int)(cdc.ifctrl)) & IfctrlDataOutput) != 0))
                    {
                        cdc.ifstat &= unchecked((byte)((~DataTransferIdle)));
                        cdc_dma_init(true);
                        cdc.cycles[DmaCycleIndex] = sub_cycles;
                    }

                    break;
                }

                case RegisterAcknowledge:
                {
                    cdc.ifstat |= unchecked((byte)(DataTransferInterrupt));
                    cdc.irq &= unchecked((byte)((~DataTransferInterrupt)));
                    break;
                }

                case RegisterWriteAddressLow:
                    cdc.wa.Low = data;
                    break;
                case RegisterWriteAddressHigh:
                    cdc.wa.High = data;
                    break;
                case RegisterControl0:
                {
                    data = PrepareBufferControl(data);
                    if ((data & Control0Decode) == 0)
                    {
                        _decoder.Active = false;
                        _decoder.Mode = Lc8951DecoderMode.Disabled;
                        cdc.stat[StatusValidationIndex] |= StatusNotValidated;
                        cdc.ifstat |= DecoderInterrupt;
                        cdc.irq &= DecoderInterruptClear;
                    }

                    cdc.ctrl[Control0Index] = data;
                    break;
                }

                case RegisterControl1:
                {
                    cdc.ctrl[Control1Index] = data;
                    break;
                }

                case RegisterPointerLow:
                    cdc.pt.Low = data;
                    break;
                case RegisterPointerHigh:
                    cdc.pt.High = data;
                    break;
                case RegisterControl2:
                    WriteControl2(data);
                    break;
                case RegisterReset:
                    cdc_reset();
                    break;
                default:
                    break;
            }
        }
    }
}
