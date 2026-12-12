using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
internal sealed partial class SegaInput
{
    public void io_z80_write(uint offset, uint data, uint cycles)
    {
        unchecked
        {
            if ((offset != 0)) {
            port[(int)(0)].data_w(unchecked((byte)(((data << 1) & unchecked((uint)(96))))), unchecked((byte)((((~data) << 5) & unchecked((uint)(96))))));
            port[(int)(1)].data_w(unchecked((byte)(((data >> 1) & unchecked((uint)(96))))), unchecked((byte)((((~data) << 3) & unchecked((uint)(96))))));
            if ((((!((unchecked((int)(io_reg[(int)(15)])) & 128) != 0)) && ((data & unchecked((uint)(128))) != 0)) || ((!((unchecked((int)(io_reg[(int)(15)])) & 32) != 0)) && ((data & unchecked((uint)(32))) != 0)))) {
            hvc_latch = unchecked((uint)((unchecked((int)(hctab[(int)((cycles % (uint)SystemHardware.CyclesPerLine))])) | 65536)));
            }
            if ((unchecked((int)(region_code)) == 0)) {
            data &= unchecked((uint)(15));
            }
            io_reg[(int)(15)] = unchecked((byte)(data));
            } else {
            io_reg[(int)(14)] = unchecked((byte)(data));
            sms_cart_switch(unchecked((byte)((~data))));
            }
        }
    }
    public uint io_z80_read(uint offset)
    {
        unchecked
        {
            uint data = unchecked((uint)((unchecked((int)(port[(int)(0)].data_r())) | (unchecked((int)(port[(int)(1)].data_r())) << 8))));
            uint ctrl = unchecked((uint)(io_reg[(int)(15)]));
            if ((offset != 0)) {
            data = (((((data >> 10) & unchecked((uint)(15))) | (data & unchecked((uint)(64)))) | ((data >> 7) & unchecked((uint)(128)))) | unchecked((uint)(io_reg[(int)(13)])));
            io_reg[(int)(13)] |= unchecked((byte)(16));
            if ((!((ctrl & unchecked((uint)(8))) != 0))) {
            data &= unchecked((uint)((~128)));
            data |= (ctrl & unchecked((uint)(128)));
            }
            if ((!((ctrl & unchecked((uint)(2))) != 0))) {
            data &= unchecked((uint)((~64)));
            data |= ((ctrl & unchecked((uint)(32))) << 1);
            }
            if ((!((ctrl & unchecked((uint)(4))) != 0))) {
            data &= unchecked((uint)((~8)));
            data |= ((ctrl & unchecked((uint)(64))) >> 3);
            }
            } else {
            data = ((data & unchecked((uint)(63))) | ((data >> 2) & unchecked((uint)(192))));
            if ((!((ctrl & unchecked((uint)(1))) != 0))) {
            data &= unchecked((uint)((~32)));
            data |= ((ctrl & unchecked((uint)(16))) << 1);
            }
            }
            return data;
        }
    }
    private void ResetMasterSystemRegisters()
    {

            io_reg[(int)(0)] = unchecked((byte)((128 | (unchecked((int)(region_code)) >> 1))));
            io_reg[(int)(1)] = unchecked((byte)(0));
            io_reg[(int)(2)] = unchecked((byte)(255));
            io_reg[(int)(3)] = unchecked((byte)(0));
            io_reg[(int)(4)] = unchecked((byte)(255));
            io_reg[(int)(5)] = unchecked((byte)(0));
            io_reg[(int)(6)] = unchecked((byte)(255));
            io_reg[(int)(13)] = unchecked((byte)(16));
            if ((unchecked((int)(system_hw)) != 129)) {
            io_reg[(int)(13)] |= unchecked((byte)(32));
            }
            if ((((unchecked((int)(system_hw)) & 32) != 0) || ((unchecked((int)(system_hw)) & 64) != 0))) {
            io_reg[(int)(14)] = unchecked((byte)((IsBiosMapped() ? 224 : 168)));
            } else {
            io_reg[(int)(14)] = unchecked((byte)(0));
            }
            if ((unchecked((int)(system_hw)) >= 32)) {
            io_reg[(int)(15)] = unchecked((byte)(255));
            } else {
            io_reg[(int)(15)] = unchecked((byte)(245));
            }

    }
}
