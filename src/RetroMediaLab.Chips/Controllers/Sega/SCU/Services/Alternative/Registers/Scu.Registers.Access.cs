using RetroMediaLab.Chips.Controllers.Sega.SMPC;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Controllers.Sega.SCU.ScuRegisters;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;


internal sealed partial class Scu
{

    public uint Read32(uint addr)
    {
        switch (addr)
        {
            case DspProgramControlPort: return _regs.ppaf;
            case DspProgramRamDataport: return _regs.ppd;
            case DspDataRamAddressPort: return _regs.pda;
            case DspDataRamDataPort: return _regs.pdd;
            case Level0DmaEnableRegister: return _regs.d0en;
            case Level1DmaEnableRegister: return _regs.d1en;
            case Level2DmaEnableRegister: return _regs.d2en;
            case Level0DmaAddValueRegister: return _regs.d0ad;
            case Level1DmaAddValueRegister: return _regs.d1ad;
            case Level2DmaAddValueRegister: return _regs.d2ad;
            case Level0DmaReadAddress: return _regs.d0r;
            case Level1DmaReadAddress: return _regs.d1r;
            case Level2DmaReadAddress: return _regs.d2r;
            case Level0DmaWriteAddress: return _regs.d0w;
            case Level1DmaWriteAddress: return _regs.d1w;
            case Level2DmaWriteAddress: return _regs.d2w;
            case Level0DmaModeRegister: return _regs.d0md;
            case Level1DmaModeRegister: return _regs.d1md;
            case Level2DmaModeRegister: return _regs.d2md;
            case Level0DmaTransferByteNumber: return _regs.d0c;
            case Level1DmaTransferByteNumber: return _regs.d1c;
            case Level2DmaTransferByteNumber: return _regs.d2c;
            case InterruptStatusRegister: return _regs.ist;
            case InterruptMaskRegister: return _regs.ims;

            default: return ReadBackingRegister(addr);
        }
    }

    public void Write32(uint addr, uint data)
    {

        switch (addr)
        {
            case DspProgramControlPort:
            {
                if (ScuRegisters.Ppaf.GetT0(_regs.ppaf) == ScuRegisters.Ppaf.D0BusDmaExecution.DmaIsExecuting)
                {
                    Trace.TraceWarning("SCU DSP - D0 Bus DMA execution");
                }

                if (ScuRegisters.Ppaf.GetEx(_regs.ppaf) == ScuRegisters.Ppaf.ProgramExecuteControl.ProgramExecutionBegins)
                {
                    Trace.TraceWarning("SCU DSP - Program execution");
                    _regs.ppaf = 0;
                    SetInterruptStatusRegister(ScuInterruptSources.DspEnd);
                }

                break;
            }
            case DspProgramRamDataport:
            {
                var index = ScuRegisters.Ppaf.GetP(_regs.ppaf);

                BinaryPrimitives.WriteUInt32BigEndian(_programRam.AsSpan((int)index * 4), data);
                ++index;
                _regs.ppaf = ScuRegisters.Ppaf.SetP(_regs.ppaf, index);
                _regs.ppd = data;
                return;
            }
            case DspDataRamAddressPort:
            {
                _regs.pda = data;
                return;
            }
            case DspDataRamDataPort:
            {
                _regs.pdd = data;
                return;
            }
            case Level0DmaEnableRegister:
            {
                _regs.d0en = data;
                if (ScuRegisters.Dxen.GetDxen(_regs.d0en) == ScuRegisters.Dxen.DmaEnable.Enabled)
                {
                    var dma0Config = ConfigureDmaTransfer(DmaLevel.Level0);
                    AddDmaToQueue(dma0Config);
                }
                return;

            }
            case Level1DmaEnableRegister:
            {
                _regs.d1en = data;
                if (ScuRegisters.Dxen.GetDxen(_regs.d1en) == ScuRegisters.Dxen.DmaEnable.Enabled)
                {
                    var dma1Config = ConfigureDmaTransfer(DmaLevel.Level1);
                    AddDmaToQueue(dma1Config);
                }
                return;
            }
            case Level2DmaEnableRegister:
            {
                _regs.d2en = data;
                if (ScuRegisters.Dxen.GetDxen(_regs.d2en) == ScuRegisters.Dxen.DmaEnable.Enabled)
                {
                    var dma2Config = ConfigureDmaTransfer(DmaLevel.Level2);
                    AddDmaToQueue(dma2Config);
                }
                return;
            }
            case Level0DmaAddValueRegister: _regs.d0ad = data; return;
            case Level1DmaAddValueRegister: _regs.d1ad = data; return;
            case Level2DmaAddValueRegister: _regs.d2ad = data; return;
            case Level0DmaReadAddress: _regs.d0r = data; return;
            case Level1DmaReadAddress: _regs.d1r = data; return;
            case Level2DmaReadAddress: _regs.d2r = data; return;
            case Level0DmaWriteAddress: _regs.d0w = data; return;
            case Level1DmaWriteAddress: _regs.d1w = data; return;
            case Level2DmaWriteAddress: _regs.d2w = data; return;
            case Level0DmaModeRegister: _regs.d0md = data; return;
            case Level1DmaModeRegister: _regs.d1md = data; return;
            case Level2DmaModeRegister: _regs.d2md = data; return;
            case Level0DmaTransferByteNumber: _regs.d0c = data; return;
            case Level1DmaTransferByteNumber: _regs.d1c = data; return;
            case Level2DmaTransferByteNumber: _regs.d2c = data; return;
            case InterruptStatusRegister: _regs.ist = data; return;
            case InterruptMaskRegister: _regs.ims = data; return;
            case Timer0CompareRegister: _regs.t0c = data; return;
            case Timer1SetDataRegister: _regs.t1s = data; return;
            case Timer1ModeRegister:
                _regs.t1md = data;
                if (IsTimer1Enabled()) { Trace.TraceWarning("Timer 1 enabled"); }
                return;
            case DmaStatusRegister:

                break;
            default: break;
        }

        WriteBackingRegister(addr, data);
    }

    private uint ReadBackingRegister(uint address)
        => BinaryPrimitives.ReadUInt32BigEndian(_connections.BackingRegisters.Span[(int)(address & ScuMemoryMask)..]);

    private void WriteBackingRegister(uint address, uint value)
        => BinaryPrimitives.WriteUInt32BigEndian(_connections.BackingRegisters.Span[(int)(address & ScuMemoryMask)..], value);
}
