using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using Arm7JitConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7JitConstants;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private static readonly object PortableGate = new();
    private static PortableFrontend? _portableFrontend;
    private static bool _portableRunning;
    private static bool _portableTermPending;
    private static bool _useDynarec = true;

    internal static bool UseDynarec
    {
        get => _useDynarec;
        set { lock (PortableGate) _useDynarec = value; }
    }

    private static void RunSelected(uint samples)
    {
        lock (PortableGate)
        {
            if (_portableRunning) throw new InvalidOperationException(Arm7JitConstants.StateError);
            _portableRunning = true;
            PortableFrontend? frontend = null;
            try
            {
                bool native = _useDynarec && Native.Platform.IsSupported;
                if (native)
                {
                    frontend = _portableFrontend ??= new PortableFrontend();
                    frontend.BeginBatch();
                }
                for (uint sample = 0; sample < samples && !_portableTermPending; sample++)
                {
                    if (native)
                    {
                        if (Enabled)
                        {
                            Reg[(int)Arm7Register.CYCL_CNT].I = unchecked(Reg[(int)Arm7Register.CYCL_CNT].I + ArmCyclesPerSample);
                            while (unchecked((int)Reg[(int)Arm7Register.CYCL_CNT].I) > 0 && !_portableTermPending)
                            {
                                if (Reg[(int)Arm7Register.INTR_PEND].I != 0)
                                    CPUFiq();
                                uint address = ArmNextPC;
                                Reg[15].I = unchecked(address + Arm7JitConstants.PcOperandAdvance);
                                uint opcode = CPUReadMemoryQuick(address);
                                ArmNextPC = unchecked(ArmNextPC + Arm7JitConstants.InstructionBytes);
                                frontend!.ExecuteBody(opcode, address);
                            }
                        }
                    }
                    else
                    {
                        RunInterpreter(ArmCyclesPerSample);
                    }
                    if (!_portableTermPending)
                        AicaInterface.TimeStep();
                }
            }
            finally
            {
                try { frontend?.EndBatch(); }
                finally
                {
                    _portableRunning = false;
                    if (_portableTermPending)
                        ClosePortableFrontend();
                }
            }
        }
    }

    private static void InvalidatePortableCode()
    {
        lock (PortableGate)
            _portableFrontend?.Invalidate();
    }

    private static void ClosePortableFrontend()
    {
        try { _portableFrontend?.Dispose(); }
        finally
        {
            _portableFrontend = null;
            _portableTermPending = false;
            PortableWord(Arm7JitConstants.PointWord) = (uint)Arm7JitConstants.Point.None;
        }
    }

    private static void TermPortable()
    {
        lock (PortableGate)
        {
            if (_portableRunning)
            {
                _portableTermPending = true;
                _portableFrontend?.RequestStop();
                return;
            }
            ClosePortableFrontend();
        }
    }
}
