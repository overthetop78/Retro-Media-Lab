namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private int PCD { get => _executionState.Registers.pc.Data; set => _executionState.Registers.pc.Data = value; }
    private int PC { get => _executionState.Registers.pc.Word; set => _executionState.Registers.pc.Word = value; }
    private int SPD { get => _executionState.Registers.sp.Data; set => _executionState.Registers.sp.Data = value; }
    private int SP { get => _executionState.Registers.sp.Word; set => _executionState.Registers.sp.Word = value; }
    private int AFD { get => _executionState.Registers.af.Data; set => _executionState.Registers.af.Data = value; }
    private int AF { get => _executionState.Registers.af.Word; set => _executionState.Registers.af.Word = value; }
    private int A { get => _executionState.Registers.af.High; set => _executionState.Registers.af.High = value; }
    private int F { get => _executionState.Registers.af.Low; set => _executionState.Registers.af.Low = value; }
    private int BCD { get => _executionState.Registers.bc.Data; set => _executionState.Registers.bc.Data = value; }
    private int BC { get => _executionState.Registers.bc.Word; set => _executionState.Registers.bc.Word = value; }
    private int B { get => _executionState.Registers.bc.High; set => _executionState.Registers.bc.High = value; }
    private int C { get => _executionState.Registers.bc.Low; set => _executionState.Registers.bc.Low = value; }
    private int DED { get => _executionState.Registers.de.Data; set => _executionState.Registers.de.Data = value; }
    private int DE { get => _executionState.Registers.de.Word; set => _executionState.Registers.de.Word = value; }
    private int D { get => _executionState.Registers.de.High; set => _executionState.Registers.de.High = value; }
    private int E { get => _executionState.Registers.de.Low; set => _executionState.Registers.de.Low = value; }
    private int HLD { get => _executionState.Registers.hl.Data; set => _executionState.Registers.hl.Data = value; }
    private int HL { get => _executionState.Registers.hl.Word; set => _executionState.Registers.hl.Word = value; }
    private int H { get => _executionState.Registers.hl.High; set => _executionState.Registers.hl.High = value; }
    private int L { get => _executionState.Registers.hl.Low; set => _executionState.Registers.hl.Low = value; }
    private int IXD { get => _executionState.Registers.ix.Data; set => _executionState.Registers.ix.Data = value; }
    private int IX { get => _executionState.Registers.ix.Word; set => _executionState.Registers.ix.Word = value; }
    private int HX { get => _executionState.Registers.ix.High; set => _executionState.Registers.ix.High = value; }
    private int LX { get => _executionState.Registers.ix.Low; set => _executionState.Registers.ix.Low = value; }
    private int IYD { get => _executionState.Registers.iy.Data; set => _executionState.Registers.iy.Data = value; }
    private int IY { get => _executionState.Registers.iy.Word; set => _executionState.Registers.iy.Word = value; }
    private int HY { get => _executionState.Registers.iy.High; set => _executionState.Registers.iy.High = value; }
    private int LY { get => _executionState.Registers.iy.Low; set => _executionState.Registers.iy.Low = value; }
    private int WZ { get => _executionState.Registers.wz.Word; set => _executionState.Registers.wz.Word = value; }
    private int WZ_H { get => _executionState.Registers.wz.High; set => _executionState.Registers.wz.High = value; }
    private int WZ_L { get => _executionState.Registers.wz.Low; set => _executionState.Registers.wz.Low = value; }
    private int I { get => _executionState.Registers.i; set => _executionState.Registers.i = value & 255; }
    private int R { get => _executionState.Registers.r; set => _executionState.Registers.r = value & 255; }
    private int R2 { get => _executionState.Registers.r2; set => _executionState.Registers.r2 = value & 255; }
    private int IM { get => _executionState.Registers.im; set => _executionState.Registers.im = value & 255; }
    private int IFF1 { get => _executionState.Registers.iff1; set => _executionState.Registers.iff1 = value & 255; }
    private int IFF2 { get => _executionState.Registers.iff2; set => _executionState.Registers.iff2 = value & 255; }
    private int HALT { get => _executionState.Registers.halt; set => _executionState.Registers.halt = value & 255; }
}
