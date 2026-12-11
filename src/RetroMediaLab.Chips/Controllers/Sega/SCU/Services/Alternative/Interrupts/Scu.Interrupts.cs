using RetroMediaLab.Chips.Controllers.Sega.SMPC;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Controllers.Sega.SCU.ScuRegisters;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;


internal sealed partial class Scu
{

    public void SetInterruptStatusRegister(ScuInterrupt i)
    { _regs.ist |= 1u << i.StatusBit; }

    public void ResetInterruptStatusRegister(ScuInterrupt i)
    { _regs.ist &= ~(1u << i.StatusBit); }

    public void GenerateInterrupt(ScuInterrupt i)
    {
        if (i.Level != 0)
        {
            if (!IsInterruptMasked(i))
            {
                SetInterruptStatusRegister(i);
                _connections.MasterInterrupt(i);
            }

            if (_connections.IsSlaveOn())
            {
                switch (i.Vector)
                {
                    case ScuInterruptSources.VectorNmi:
                    case ScuInterruptSources.VectorFrtInputCapture:
                    case ScuInterruptSources.VectorFrtInputCapture2: _connections.SlaveInterrupt(i); break;
                    case ScuInterruptSources.VectorVBlankIn: _connections.SlaveInterrupt(ScuInterruptSources.VBlankInSlave); break;
                    case ScuInterruptSources.VectorHBlankIn: _connections.SlaveInterrupt(ScuInterruptSources.HBlankInSlave); break;
                }
            }
        }
    }

    public bool IsInterruptMasked(ScuInterrupt i)
    {
        switch (i.Vector)
        {
            case ScuInterruptSources.VectorNmi: return true;
            case ScuInterruptSources.VectorSystemManager:
                if (_connections.IsStv()) { return true; }
                return ((_regs.ims >> i.MaskBit) & 1) != 0;
            case ScuInterruptSources.VectorVBlankIn:
            case ScuInterruptSources.VectorVBlankOut:
            case ScuInterruptSources.VectorHBlankIn:
            case ScuInterruptSources.VectorTimer0:
            case ScuInterruptSources.VectorTimer1:
            case ScuInterruptSources.VectorDspEnd:
            case ScuInterruptSources.VectorSoundRequest:
            case ScuInterruptSources.VectorPadInterrupt:
            case ScuInterruptSources.VectorLevel2DmaEnd:
            case ScuInterruptSources.VectorLevel1DmaEnd:
            case ScuInterruptSources.VectorLevel0DmaEnd:
            case ScuInterruptSources.VectorDmaIllegal:
            case ScuInterruptSources.VectorSpriteDrawEnd:
            case ScuInterruptSources.VectorExternal00:
            case ScuInterruptSources.VectorExternal01:
            case ScuInterruptSources.VectorExternal02:
            case ScuInterruptSources.VectorExternal03:
            case ScuInterruptSources.VectorExternal04:
            case ScuInterruptSources.VectorExternal05:
            case ScuInterruptSources.VectorExternal06:
            case ScuInterruptSources.VectorExternal07:
            case ScuInterruptSources.VectorExternal08:
            case ScuInterruptSources.VectorExternal09:
            case ScuInterruptSources.VectorExternal10:
            case ScuInterruptSources.VectorExternal11:
            case ScuInterruptSources.VectorExternal12:
            case ScuInterruptSources.VectorExternal13:
            case ScuInterruptSources.VectorExternal14:
            case ScuInterruptSources.VectorExternal15: return ((_regs.ims >> i.MaskBit) & 1) != 0;
            default: break;
        }
        return false;
    }

    public bool IsInterruptExecuting(ScuInterrupt i)
    {
        return ((_regs.ist >> i.StatusBit) & 1) != 0;
    }

    public void ClearInterruptFlag(ScuInterrupt i)
    {
        _regs.ist &= ~(1u << i.StatusBit);
    }

    private void SendDmaEndInterrupt(DmaLevel l)
    {
        switch (l)
        {
            case DmaLevel.Level0: GenerateInterrupt(ScuInterruptSources.Level0DmaEnd); break;
            case DmaLevel.Level1: GenerateInterrupt(ScuInterruptSources.Level1DmaEnd); break;
            case DmaLevel.Level2: GenerateInterrupt(ScuInterruptSources.Level2DmaEnd); break;
            case DmaLevel.LevelUnknown: break;
        }
    }
}
