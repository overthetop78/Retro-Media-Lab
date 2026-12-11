using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private byte cdc_reg_r(byte address)
    {
        unchecked
        {
            byte data = default;
            switch (address)
            {
                case RegisterCommand:
                    data = ReadCommand();
                    break;
                case RegisterInterface:
                {
                    if ((sub_cycles > cdc.cycles[IrqCycleIndex]))
                    {
                        cdc.ifstat |= unchecked((byte)(DecoderInterrupt));
                        cdc.irq &= unchecked((byte)((~DecoderInterrupt)));
                    }

                    data = cdc.ifstat;
                    break;
                }

                case RegisterByteCountLow:
                {
                    data = cdc.dbc.Low;
                    break;
                }

                case RegisterByteCountHigh:
                {
                    data = cdc.dbc.High;
                    break;
                }

                case RegisterHeader0:
                {
                    data = new ArrayPointer<byte>(cdc.head, (int)((unchecked((int)(cdc.ctrl[Control1Index])) & Control1HeaderSelect)) * SectorHeaderSize)[(int)(0)];
                    break;
                }

                case RegisterHeader1:
                {
                    data = new ArrayPointer<byte>(cdc.head, (int)((unchecked((int)(cdc.ctrl[Control1Index])) & Control1HeaderSelect)) * SectorHeaderSize)[(int)(1)];
                    break;
                }

                case RegisterHeader2:
                {
                    data = new ArrayPointer<byte>(cdc.head, (int)((unchecked((int)(cdc.ctrl[Control1Index])) & Control1HeaderSelect)) * SectorHeaderSize)[(int)(2)];
                    break;
                }

                case RegisterHeader3:
                {
                    data = new ArrayPointer<byte>(cdc.head, (int)((unchecked((int)(cdc.ctrl[Control1Index])) & Control1HeaderSelect)) * SectorHeaderSize)[(int)(3)];
                    break;
                }

                case RegisterPointerReadLow:
                {
                    data = cdc.pt.Low;
                    break;
                }

                case RegisterPointerReadHigh:
                {
                    data = cdc.pt.High;
                    break;
                }

                case RegisterWriteAddressReadLow:
                {
                    data = cdc.wa.Low;
                    break;
                }

                case RegisterWriteAddressReadHigh:
                {
                    data = cdc.wa.High;
                    break;
                }

                case RegisterStatus0:
                {
                    data = cdc.stat[StatusDecodeIndex];
                    break;
                }

                case RegisterStatus1:
                {
                    data = cdc.stat[StatusHeaderErrorIndex];
                    break;
                }

                case RegisterStatus2:
                {
                    data = cdc.stat[StatusModeIndex];
                    break;
                }

                case RegisterStatus3:
                {
                    data = cdc.stat[StatusValidationIndex];
                    cdc.stat[StatusValidationIndex] = unchecked((byte)(StatusNotValidated));
                    cdc.ifstat |= unchecked((byte)(DecoderInterrupt));
                    cdc.irq &= unchecked((byte)((~DecoderInterrupt)));
                    break;
                }

                default:
                {
                    data = unchecked((byte)(HostUndrivenData));
                    break;
                }
            }

            return data;
        }
    }
}
