using RetroMediaLab.Chips.Controllers.Sega.SMPC;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Controllers.Sega.SCU.ScuRegisters;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;


internal sealed partial class Scu
{

    public uint GetTimer0CompareValue()
    { return ScuRegisters.T0c.GetT0c(_regs.t0c); }

    public bool IsTimer1Enabled()
    {
        return ScuRegisters.T1md.GetTenb(_regs.t1md) == ScuRegisters.T1md.TimerEnable.TimerOperationOn;
    }

    public void OnVblankIn()
    {
        GenerateInterrupt(ScuInterruptSources.VBlankIn);
        SendStartFactor(ScuRegisters.Dxmd.StartingFactorSelect.VBlankIn);
    }
    public void OnVblankOut()
    {
        GenerateInterrupt(ScuInterruptSources.VBlankOut);
        SendStartFactor(ScuRegisters.Dxmd.StartingFactorSelect.VBlankOut);
    }
    public void OnHblankIn()
    {
        GenerateInterrupt(ScuInterruptSources.HBlankIn);
        SendStartFactor(ScuRegisters.Dxmd.StartingFactorSelect.HBlankIn);
    }
    public void OnTimer0()
    {
        GenerateInterrupt(ScuInterruptSources.Timer0);
        SendStartFactor(ScuRegisters.Dxmd.StartingFactorSelect.Timer0);
    }
}
