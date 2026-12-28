using System.Runtime.CompilerServices;
using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    // ExecuteOpcode extracts both indices from four-bit fields. References
    // must alias when m == n, including across post-incrementing loads.
    private void ADD(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn += rm;

    } }

    private void ADDC(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint a = unchecked((uint)(rn));
  uint b = unchecked((uint)(a + rm));
  rn = unchecked((uint)(b + SR.T));
  SR.T = B(a > b || b > rn);

    } }

    private void ADDI(uint i, int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(rn + (sbyte)i));
    } }

    private void ADDV(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint a = unchecked((uint)(rn)); uint b = unchecked((uint)(rm)); uint result = unchecked((uint)(unchecked(a + b)));
  SR.T = B(B(((~(a ^ b)) & (a ^ result) & 0x80000000u) != 0)); rn = unchecked((uint)(result));
    } }

    private void AND(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn &= rm;

    } }

    private void ANDI(uint i)
    { unchecked {
  _registers.First &= i;

    } }

    private void ANDM(uint i)
    { unchecked {
  byte b = unchecked((byte)(readByte(GBR + _registers.First)));
  writeByte(GBR + _registers.First, b & i);

    } }

    private void BF(uint d)
    { unchecked {
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  if(SR.T == 0) {
    branch(PC + 4 + (sbyte)d * 2, Sh2ExecutionConstants.TakenBranchExtraClocks);
  }

    } }

    private void BFS(uint d)
    { unchecked {
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  if(SR.T == 0) {
    delaySlot(PC + 4 + (sbyte)d * 2);
  }

    } }

    private void BRA(uint d)
    { unchecked {
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  delaySlot(PC + 4 + (((int)d << 20) >> 20) * 2);
    } }

    private void BRAF(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  delaySlot(PC + 4 + rm);

    } }

    private void BSR(uint d)
    { unchecked {
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  PR = PC;
  delaySlot(PC + 4 + (((int)d << 20) >> 20) * 2);

    } }

    private void BSRF(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  PR = PC;
  delaySlot(PC + 4 + rm);

    } }

    private void BT(uint d)
    { unchecked {
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  if(SR.T == 1) {
    branch(PC + 4 + (sbyte)d * 2, Sh2ExecutionConstants.TakenBranchExtraClocks);
  }

    } }

    private void BTS(uint d)
    { unchecked {
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  if(SR.T == 1) {
    delaySlot(PC + 4 + (sbyte)d * 2);
  }

    } }

    private void CLRMAC()
    { unchecked {
  MAC = 0;

    } }

    private void CLRT()
    { unchecked {
  SR.T = B(0);

    } }

    private void CMPEQ(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B(rn == rm);

    } }

    private void CMPGE(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B((int)rn >= (int)rm);

    } }

    private void CMPGT(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B((int)rn > (int)rm);

    } }

    private void CMPHI(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B(rn > rm);

    } }

    private void CMPHS(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B(rn >= rm);

    } }

    private void CMPIM(uint i)
    { unchecked {
  SR.T = B(_registers.First == unchecked((uint)(sbyte)i));

    } }

    private void CMPPL(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B((int)rn > 0);

    } }

    private void CMPPZ(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B((int)rn >= 0);

    } }

    private void CMPSTR(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint t = unchecked((uint)(rn ^ rm)); SR.T = B(B((t & 0xff000000u) == 0 || (t & 0xff0000u) == 0 || (t & 0xff00u) == 0 || (t & 255) == 0));
    } }

    private void DIV0S(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.Q = B(rn >> 31);
  SR.M = B(rm >> 31);
  SR.T = B(SR.Q != SR.M);

    } }

    private void DIV0U()
    { unchecked {
  SR.Q = B(0);
  SR.M = B(0);
  SR.T = B(0);

    } }

    private void DIV1(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint q = unchecked((uint)(SR.Q));
  SR.Q = B(rn >> 31);
  long r = unchecked((uint)(rn << 1)) | SR.T;
  if(q == SR.M) {
    r -= rm;
  } else {
    r += rm;
  }
  rn = unchecked((uint)(r));
  SR.Q = B((SR.Q ^ SR.M) ^ (r >> 32 & 1));
  SR.T = B(1 - (SR.Q ^ SR.M));

    } }

    private void DMULS(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  MAC = (long)(int)rn * (int)rm;

    } }

    private void DMULU(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  MAC = (long)rn * (long)rm;

    } }

    private void DT(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  PollingEpoch++;
  SR.T = B(--rn == 0);
  // PicoDrive BUSY_LOOP_HACKS: coalesce DT Rn / BF $-2 while retaining count, T and clocks.
  if (AccelerateIdleLoops && !ObserveInstructions && rn > 1 && _bus.Fetch16(PC - 2) == 0x8bfd) {
    int clocks = Sh2ExecutionConstants.DtLoopClocks + _bus.WaitStates(PC - 4, false) + _bus.WaitStates(PC - 2, false);
    uint loops = IdleIterations(rn - 1, clocks);
    if (loops != 0) { rn -= loops; PollingEpoch += loops; PPC = PC; step((int)(loops * clocks)); }
  }

    } }

    private void EXTSB(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)((sbyte)rm));

    } }

    private void EXTSW(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)((short)rm));

    } }

    private void EXTUB(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)((byte)rm));

    } }

    private void EXTUW(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)((ushort)rm));

    } }

    private void ILLEGAL()
    { unchecked {
  illegalInstruction();

    } }

    private void JMP(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  delaySlot(rm + 4);

    } }

    private void JSR(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  PR = PC;
  delaySlot(rm + 4);

    } }

    private void LDCSR(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  SR = rm;
  ID = 1;

    } }

    private void LDCGBR(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  GBR = rm;
  ID = 1;

    } }

    private void LDCVBR(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  VBR = rm;
  ID = 1;

    } }

    private void LDCMSR(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  SR = readLong(rm);
  rm += 4;
  ID = 1;

    } }

    private void LDCMGBR(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  GBR = readLong(rm);
  rm += 4;
  ID = 1;

    } }

    private void LDCMVBR(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  VBR = readLong(rm);
  rm += 4;
  ID = 1;

    } }

    private void LDSMACH(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  MACH = unchecked((uint)(rm));
  ID = 1;

    } }

    private void LDSMACL(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  MACL = unchecked((uint)(rm));
  ID = 1;

    } }

    private void LDSPR(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  PR = rm;
  ID = 1;

    } }

    private void LDSMMACH(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  MACH = unchecked((uint)(readLong(rm)));
  rm += 4;
  ID = 1;

    } }

    private void LDSMMACL(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  MACL = unchecked((uint)(readLong(rm)));
  rm += 4;
  ID = 1;

    } }

    private void LDSMPR(int m)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  PR = readLong(rm);
  rm += 4;
  ID = 1;

    } }

    private void MACW(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  short a = unchecked((short)((short)readWord(rn))); rn += 2;
  short b = unchecked((short)((short)readWord(rm))); rm += 2;
  if(SR.S == 0) MAC += (long)a * b;
  else { long p = (int)MACL + (long)a * b; if(p > int.MaxValue || p < int.MinValue) MACH |= 1; MACL = unchecked((uint)(unchecked((uint)Math.Clamp(p, int.MinValue, int.MaxValue)))); }
    } }

    private void MACL_(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  int a = (int)readLong(rn); rn += 4;
  int b = (int)readLong(rm); rm += 4;
  MAC = unchecked(MAC + (long)a * b);
  if(SR.S != 0) MAC = Math.Clamp(MAC, -(1L << 47), (1L << 47) - 1);
    } }

    private void MOV(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(rm));

    } }

    private void MOVBL(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)((sbyte)readByte(rm)));

    } }

    private void MOVBL0(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)((sbyte)readByte(rm + _registers.First)));

    } }

    private void MOVBL4(int m, uint d)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  _registers.First = unchecked((uint)((sbyte)readByte(rm + d)));

    } }

    private void MOVBLG(uint d)
    { unchecked {
  _registers.First = unchecked((uint)((sbyte)readByte(GBR + d)));

    } }

    private void MOVBM(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint t = unchecked((uint)(rm));
  rn -= 1;
  writeByte(rn, t);

    } }

    private void MOVBP(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)((sbyte)readByte(rm)));
  if(n != m) rm += 1;

    } }

    private void MOVBS(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  writeByte(rn, rm);

    } }

    private void MOVBS0(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  writeByte(rn + _registers.First, rm);

    } }

    private void MOVBS4(uint d, int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  writeByte(rn + d, _registers.First);

    } }

    private void MOVBSG(uint d)
    { unchecked {
  writeByte(GBR + d, _registers.First);

    } }

    private void MOVWL(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)((short)readWord(rm)));

    } }

    private void MOVWL0(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)((short)readWord(rm + _registers.First)));

    } }

    private void MOVWL4(int m, uint d)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  _registers.First = unchecked((uint)((short)readWord(rm + d * 2)));

    } }

    private void MOVWLG(uint d)
    { unchecked {
  _registers.First = unchecked((uint)((short)readWord(GBR + d * 2)));

    } }

    private void MOVWM(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint t = unchecked((uint)(rm));
  rn -= 2;
  writeWord(rn, t);

    } }

    private void MOVWP(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)((short)readWord(rm)));
  if(n != m) rm += 2;

    } }

    private void MOVWS(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  writeWord(rn, rm);

    } }

    private void MOVWS0(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  writeWord(rn + _registers.First, rm);

    } }

    private void MOVWS4(uint d, int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  writeWord(rn + d * 2, _registers.First);

    } }

    private void MOVWSG(uint d)
    { unchecked {
  writeWord(GBR + d * 2, _registers.First);

    } }

    private void MOVLL(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(readLong(rm)));

    } }

    private void MOVLL0(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(readLong(rm + _registers.First)));

    } }

    private void MOVLL4(int m, uint d, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(readLong(rm + d * 4)));

    } }

    private void MOVLLG(uint d)
    { unchecked {
  _registers.First = unchecked((uint)(readLong(GBR + d * 4)));

    } }

    private void MOVLM(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint t = unchecked((uint)(rm));
  rn -= 4;
  writeLong(rn, t);

    } }

    private void MOVLP(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(readLong(rm)));
  if(n != m) rm += 4;

    } }

    private void MOVLS(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  writeLong(rn, rm);

    } }

    private void MOVLS0(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  writeLong(rn + _registers.First, rm);

    } }

    private void MOVLS4(int m, uint d, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  writeLong(rn + d * 4, rm);

    } }

    private void MOVLSG(uint d)
    { unchecked {
  writeLong(GBR + d * 4, _registers.First);

    } }

    private void MOVI(uint i, int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)((sbyte)i));

    } }

    private void MOVWI(uint d, int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint pc = unchecked((uint)(inDelaySlot() ? PPC - 2 : PC));
  rn = unchecked((uint)((short)readWord(pc + d * 2)));

    } }

    private void MOVLI(uint d, int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint pc = unchecked((uint)(inDelaySlot() ? PPC - 2 : PC));
  rn = unchecked((uint)(readLong((pc & ~3) + d * 4)));

    } }

    private void MOVA(uint d)
    { unchecked {
  uint pc = unchecked((uint)(inDelaySlot() ? PPC - 2 : PC));
  _registers.First = unchecked((uint)((pc & ~3) + d * 4));

    } }

    private void MOVT(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(SR.T));

    } }

    private void MULL(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  MACL = unchecked((uint)(rn * rm));

    } }

    private void MULS(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  MACL = unchecked((uint)((short)rn * (short)rm));

    } }

    private void MULU(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  MACL = unchecked((uint)((ushort)rn * (ushort)rm));

    } }

    private void NEG(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(0 - rm));

    } }

    private void NEGC(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint t = unchecked((uint)(0 - rm));
  rn = unchecked((uint)(t - SR.T));
  SR.T = B(0 < t || t < rn);

    } }

    private void NOP()
    { unchecked {

    } }

    private void NOT(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(~rm));

    } }

    private void OR(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn |= rm;

    } }

    private void ORI(uint i)
    { unchecked {
  _registers.First |= i;

    } }

    private void ORM(uint i)
    { unchecked {
  byte b = unchecked((byte)(readByte(GBR + _registers.First)));
  writeByte(GBR + _registers.First, b | i);

    } }

    private void ROTCL(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint c = unchecked((uint)(rn >> 31));
  rn = unchecked((uint)(rn << 1 | SR.T));
  SR.T = B(c);

    } }

    private void ROTCR(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint c = unchecked((uint)(rn & 1));
  rn = unchecked((uint)(rn >> 1 | SR.T << 31));
  SR.T = B(c);

    } }

    private void ROTL(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B(rn >> 31);
  rn = unchecked((uint)(rn << 1 | rn >> 31));

    } }

    private void ROTR(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B(rn & 1);
  rn = unchecked((uint)(rn >> 1 | rn << 31));

    } }

    private void RTE()
    { unchecked {
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  delaySlot(readLong(SP + 0) + 4);
  SR  = readLong(SP + 4);
  SP += 8;

    } }

    private void RTS()
    { unchecked {
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  delaySlot(PR + 4);

    } }

    private void SETT()
    { unchecked {
  SR.T = B(1);

    } }

    private void SHAL(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B(rn >> 31);
  rn <<= 1;

    } }

    private void SHAR(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B(rn & 1);
  rn = unchecked((uint)((int)rn >> 1));

    } }

    private void SHLL(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B(rn >> 31);
  rn <<= 1;

    } }

    private void SHLL2(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn <<= 2;

    } }

    private void SHLL8(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn <<= 8;

    } }

    private void SHLL16(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn <<= 16;

    } }

    private void SHLR(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B(rn & 1);
  rn >>= 1;

    } }

    private void SHLR2(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn >>= 2;

    } }

    private void SHLR8(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn >>= 8;

    } }

    private void SHLR16(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn >>= 16;

    } }

    private void SLEEP()
    { unchecked {
  Sleeping = true;
  if (_bus is ISh2PowerControlBus power)
  {
      step(2);
      SynchronizeBusClock();
      power.EnterSleepInstruction();
      YieldExecution();
  }
    } }

    private void STCSR(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(SR));
  ID = 1;

    } }

    private void STCGBR(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(GBR));
  ID = 1;

    } }

    private void STCVBR(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(VBR));
  ID = 1;

    } }

    private void STCMSR(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn -= 4;
  writeLong(rn, SR);
  ID = 1;

    } }

    private void STCMGBR(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn -= 4;
  writeLong(rn, GBR);
  ID = 1;

    } }

    private void STCMVBR(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn -= 4;
  writeLong(rn, VBR);
  ID = 1;

    } }

    private void STSMACH(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(MACH));
  ID = 1;

    } }

    private void STSMACL(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(MACL));
  ID = 1;

    } }

    private void STSPR(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(PR));
  ID = 1;

    } }

    private void STSMMACH(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn -= 4;
  writeLong(rn, MACH);
  ID = 1;

    } }

    private void STSMMACL(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn -= 4;
  writeLong(rn, MACL);
  ID = 1;

    } }

    private void STSMPR(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn -= 4;
  writeLong(rn, PR);
  ID = 1;

    } }

    private void SUB(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn -= rm;

    } }

    private void SUBC(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint a = unchecked((uint)(rn));
  uint b = unchecked((uint)(a - rm));
  rn = unchecked((uint)(b - SR.T));
  SR.T = B(a < b || b < rn);

    } }

    private void SUBV(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint a = unchecked((uint)(rn)); uint b = unchecked((uint)(rm)); uint result = unchecked((uint)(unchecked(a - b)));
  SR.T = B(B((((a ^ b)) & (a ^ result) & 0x80000000u) != 0)); rn = unchecked((uint)(result));
    } }

    private void SWAPB(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(rm & ~0xffff | rm >> 8 & 0x00ff | rm << 8 & 0xff00));

    } }

    private void SWAPW(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(rm << 16 | rm >> 16));

    } }

    private void TAS(int n)
    { unchecked {
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  uint data = unchecked((uint)(readByte(rn)));
  SR.T = B(B(data == 0));
  writeByte(rn, data | 0x80);
    } }

    private void TRAPA(uint i)
    { unchecked {
  if(inDelaySlot()) { illegalSlotInstruction(); return; }
  push(SR);
  push(PC - 2);
  branch(readLong(VBR + i * 4) + 4);

    } }

    private void TST(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  SR.T = B((rn & rm) == 0);

    } }

    private void TSTI(uint i)
    { unchecked {
  SR.T = B((_registers.First & i) == 0);

    } }

    private void TSTM(uint i)
    { unchecked {
  byte b = unchecked((byte)(readByte(GBR + _registers.First)));
  SR.T = B((b & i) == 0);

    } }

    private void XOR(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn ^= rm;

    } }

    private void XORI(uint i)
    { unchecked {
  _registers.First ^= i;

    } }

    private void XORM(uint i)
    { unchecked {
  byte b = unchecked((byte)(readByte(GBR + _registers.First)));
  writeByte(GBR + _registers.First, b ^ i);

    } }

    private void XTRCT(int m, int n)
    { unchecked {
  ref uint rm = ref Unsafe.Add(ref _registers.First, m);
  ref uint rn = ref Unsafe.Add(ref _registers.First, n);
  rn = unchecked((uint)(rn >> 16 | rm << 16));

    } }
}
