using System.Buffers.Binary;
using System.Diagnostics;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.HollyInterruptId;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyMapleDma
{
    private readonly Holly _holly;

    internal HollyMapleDma(Holly holly) => _holly = holly;

    private void WriteMshtcl(uint address, uint data)
    {
        if ((data & 1) != 0)
            DdtPendingReset = false;
    }

    private void WriteMdst(uint address, uint data)
    {
        if ((data & 1) != 0)
        {
            if ((_holly.SB_MDEN & 1) != 0)
            {
                _holly.SB_MDST = 1;
                DoDma();
            }
        }
    }

    private void WriteMden(uint address, uint data)
    {
        _holly.SB_MDEN = data & 1;
        if ((data & 1) == 0 && _holly.SB_MDST != 0)
        {
            Trace.TraceInformation(HollyDiagnostics.MapleDMAAbort);
            if (_schedulerId >= 0) _holly.Host.Request(_schedulerId, -1);
            _holly.SB_MDST = 0;
            SdckbOccupied = false;
            ClearDmaReplies();
        }
    }

    private bool CheckMdapro(uint address)
    {
        uint area = (address >> 26) & 7;
        uint bottom = (((_holly.SB_MDAPRO >> 8) & HollyBusConstants.ProtectionAreaMask) << 20) | HollyBusConstants.DmaRamProtectionBase;
        uint top = ((_holly.SB_MDAPRO & HollyBusConstants.ProtectionAreaMask) << 20) | HollyBusConstants.DmaRamProtectionLastBurst;
        if (area != 3 || address < bottom || (address & HollyBusConstants.PhysicalBurstAddressMask) > top)
        {
            Trace.TraceInformation($"{HollyDiagnostics.MAPLEERRORInvalidAddress}{address:x8}{HollyDiagnostics.SBMDAPRO}{(_holly.SB_MDAPRO >> 8) & HollyBusConstants.ProtectionAreaMask:x}{HollyDiagnostics.Space}{_holly.SB_MDAPRO & HollyBusConstants.ProtectionAreaMask:x}");
            return false;
        }
        return true;
    }

    private void WriteMdstar(uint address, uint data)
    {
        _holly.SB_MDSTAR = data & HollyBusConstants.PhysicalBurstAddressMask;
        if ((_holly.SB_MDSTAR >> 26) != 3)
            _holly.Interrupts.RaiseInterrupt(MapleInvalidAddress);
    }

    private void WriteMdapro(uint address, uint data)
    {
        if ((data >> 16) == HollyBusConstants.MapleProtectionSignature)
            _holly.SB_MDAPRO = data & HollyBusConstants.ProtectionRangeMask;
    }

    internal void Init()
    {
        _holly.Registers.SetWriteHandler<uint>(SB_MDST_addr, WriteMdst);
        _holly.Registers.SetWriteHandler<uint>(SB_MDEN_addr, WriteMden);
        _holly.Registers.SetWriteHandler<uint>(SB_MSHTCL_addr, WriteMshtcl);
        _holly.Registers.SetWriteOnly<uint>(SB_MDAPRO_addr, WriteMdapro);
        _holly.Registers.SetWriteHandler<uint>(SB_MDSTAR_addr, WriteMdstar);

        _schedulerId = _holly.Host.Register(0, Schedule);
    }

    internal void Reset(bool hard)
    {
        if (_schedulerId >= 0) _holly.Host.Request(_schedulerId, -1);
        DdtPendingReset = false;
        SdckbOccupied = false;
        _holly.SB_MDTSEL = 0;
        _holly.SB_MDEN = 0;
        _holly.SB_MDST = 0;
        _holly.SB_MSYS = HollyBusConstants.MapleSystemResetValue;
        _holly.SB_MSHTCL = 0;
        _holly.SB_MDAPRO = HollyBusConstants.DefaultProtectionRange;
        _holly.SB_MMSEL = 1;
        ClearDmaReplies();
    }

    internal void Term()
    {
        if (_schedulerId >= 0)
            _holly.Host.Unregister(_schedulerId);
        _schedulerId = -1;
    }

}
