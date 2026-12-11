using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.Common.Registers;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed partial class Holly
{


    public int G1EventId => G1.SchedulerId;
    public int MapleEventId => MapleDma.SchedulerId;
    public int G2EventId => G2.SchedulerId;

    internal IHollyHost Host { get; private set; } = null!;
    internal IMapleBus Maple { get; private set; } = null!;
    internal IHollyPvrDevice Graphics { get; private set; } = null!;

    internal uint CyclesForTransfer(uint size, uint unitsPerSecond) =>
        (uint)((ulong)Host.Frequency * size / unitsPerSecond);

    internal HollyRegisters Registers { get; }

    internal ref uint Register32(uint address) => ref Registers.Registers[(address - SB_BASE) / sizeof(uint)];

    internal ref uint SB_C2DSTAT => ref Register32(SB_C2DSTAT_addr);
    internal ref uint SB_C2DLEN => ref Register32(SB_C2DLEN_addr);
    internal ref uint SB_C2DST => ref Register32(SB_C2DST_addr);
    internal ref uint SB_SDSTAW => ref Register32(SB_SDSTAW_addr);
    internal ref uint SB_SDBAAW => ref Register32(SB_SDBAAW_addr);
    internal ref uint SB_SDWLT => ref Register32(SB_SDWLT_addr);
    internal ref uint SB_SDLAS => ref Register32(SB_SDLAS_addr);
    internal ref uint SB_SDST => ref Register32(SB_SDST_addr);
    internal ref uint SB_SDDIV => ref Register32(SB_SDDIV_addr);
    internal ref uint SB_DBREQM => ref Register32(SB_DBREQM_addr);
    internal ref uint SB_BAVLWC => ref Register32(SB_BAVLWC_addr);
    internal ref uint SB_C2DPRYC => ref Register32(SB_C2DPRYC_addr);
    internal ref uint SB_C2DMAXL => ref Register32(SB_C2DMAXL_addr);
    internal ref uint SB_TFREM => ref Register32(SB_TFREM_addr);
    internal ref uint SB_LMMODE0 => ref Register32(SB_LMMODE0_addr);
    internal ref uint SB_LMMODE1 => ref Register32(SB_LMMODE1_addr);
    internal ref uint SB_SFRES => ref Register32(SB_SFRES_addr);
    internal ref uint SB_SBREV => ref Register32(SB_SBREV_addr);
    internal ref uint SB_RBSPLT => ref Register32(SB_RBSPLT_addr);
    internal ref uint SB_ISTNRM => ref Register32(SB_ISTNRM_addr);
    internal ref uint SB_ISTEXT => ref Register32(SB_ISTEXT_addr);
    internal ref uint SB_ISTERR => ref Register32(SB_ISTERR_addr);
    internal ref uint SB_IML2NRM => ref Register32(SB_IML2NRM_addr);
    internal ref uint SB_IML2EXT => ref Register32(SB_IML2EXT_addr);
    internal ref uint SB_IML2ERR => ref Register32(SB_IML2ERR_addr);
    internal ref uint SB_IML4NRM => ref Register32(SB_IML4NRM_addr);
    internal ref uint SB_IML4EXT => ref Register32(SB_IML4EXT_addr);
    internal ref uint SB_IML4ERR => ref Register32(SB_IML4ERR_addr);
    internal ref uint SB_IML6NRM => ref Register32(SB_IML6NRM_addr);
    internal ref uint SB_IML6EXT => ref Register32(SB_IML6EXT_addr);
    internal ref uint SB_IML6ERR => ref Register32(SB_IML6ERR_addr);
    internal ref uint SB_PDTNRM => ref Register32(SB_PDTNRM_addr);
    internal ref uint SB_PDTEXT => ref Register32(SB_PDTEXT_addr);
    internal ref uint SB_G2DTNRM => ref Register32(SB_G2DTNRM_addr);
    internal ref uint SB_G2DTEXT => ref Register32(SB_G2DTEXT_addr);
    internal ref uint SB_MDSTAR => ref Register32(SB_MDSTAR_addr);
    internal ref uint SB_MDTSEL => ref Register32(SB_MDTSEL_addr);
    internal ref uint SB_MDEN => ref Register32(SB_MDEN_addr);
    internal ref uint SB_MDST => ref Register32(SB_MDST_addr);
    internal ref uint SB_MSYS => ref Register32(SB_MSYS_addr);
    internal ref uint SB_MST => ref Register32(SB_MST_addr);
    internal ref uint SB_MSHTCL => ref Register32(SB_MSHTCL_addr);
    internal ref uint SB_MDAPRO => ref Register32(SB_MDAPRO_addr);
    internal ref uint SB_MMSEL => ref Register32(SB_MMSEL_addr);
    internal ref uint SB_MTXDAD => ref Register32(SB_MTXDAD_addr);
    internal ref uint SB_MRXDAD => ref Register32(SB_MRXDAD_addr);
    internal ref uint SB_MRXDBD => ref Register32(SB_MRXDBD_addr);
    internal ref uint SB_GDSTAR => ref Register32(SB_GDSTAR_addr);
    internal ref uint SB_GDLEN => ref Register32(SB_GDLEN_addr);
    internal ref uint SB_GDDIR => ref Register32(SB_GDDIR_addr);
    internal ref uint SB_GDEN => ref Register32(SB_GDEN_addr);
    internal ref uint SB_GDST => ref Register32(SB_GDST_addr);
    internal ref uint SB_G1RRC => ref Register32(SB_G1RRC_addr);
    internal ref uint SB_G1RWC => ref Register32(SB_G1RWC_addr);
    internal ref uint SB_G1FRC => ref Register32(SB_G1FRC_addr);
    internal ref uint SB_G1FWC => ref Register32(SB_G1FWC_addr);
    internal ref uint SB_G1CRC => ref Register32(SB_G1CRC_addr);
    internal ref uint SB_G1CWC => ref Register32(SB_G1CWC_addr);
    internal ref uint SB_G1GDRC => ref Register32(SB_G1GDRC_addr);
    internal ref uint SB_G1GDWC => ref Register32(SB_G1GDWC_addr);
    internal ref uint SB_G1SYSM => ref Register32(SB_G1SYSM_addr);
    internal ref uint SB_G1CRDYC => ref Register32(SB_G1CRDYC_addr);
    internal ref uint SB_GDAPRO => ref Register32(SB_GDAPRO_addr);
    internal ref uint SB_GDSTARD => ref Register32(SB_GDSTARD_addr);
    internal ref uint SB_GDLEND => ref Register32(SB_GDLEND_addr);
    internal ref uint SB_ADSTAG => ref Register32(SB_ADSTAG_addr);
    internal ref uint SB_ADSTAR => ref Register32(SB_ADSTAR_addr);
    internal ref uint SB_ADLEN => ref Register32(SB_ADLEN_addr);
    internal ref uint SB_ADDIR => ref Register32(SB_ADDIR_addr);
    internal ref uint SB_ADTSEL => ref Register32(SB_ADTSEL_addr);
    internal ref uint SB_ADEN => ref Register32(SB_ADEN_addr);
    internal ref uint SB_ADST => ref Register32(SB_ADST_addr);
    internal ref uint SB_ADSUSP => ref Register32(SB_ADSUSP_addr);
    internal ref uint SB_E1STAG => ref Register32(SB_E1STAG_addr);
    internal ref uint SB_E1STAR => ref Register32(SB_E1STAR_addr);
    internal ref uint SB_E1LEN => ref Register32(SB_E1LEN_addr);
    internal ref uint SB_E1DIR => ref Register32(SB_E1DIR_addr);
    internal ref uint SB_E1TSEL => ref Register32(SB_E1TSEL_addr);
    internal ref uint SB_E1EN => ref Register32(SB_E1EN_addr);
    internal ref uint SB_E1ST => ref Register32(SB_E1ST_addr);
    internal ref uint SB_E1SUSP => ref Register32(SB_E1SUSP_addr);
    internal ref uint SB_E2STAG => ref Register32(SB_E2STAG_addr);
    internal ref uint SB_E2STAR => ref Register32(SB_E2STAR_addr);
    internal ref uint SB_E2LEN => ref Register32(SB_E2LEN_addr);
    internal ref uint SB_E2DIR => ref Register32(SB_E2DIR_addr);
    internal ref uint SB_E2TSEL => ref Register32(SB_E2TSEL_addr);
    internal ref uint SB_E2EN => ref Register32(SB_E2EN_addr);
    internal ref uint SB_E2ST => ref Register32(SB_E2ST_addr);
    internal ref uint SB_E2SUSP => ref Register32(SB_E2SUSP_addr);
    internal ref uint SB_DDSTAG => ref Register32(SB_DDSTAG_addr);
    internal ref uint SB_DDSTAR => ref Register32(SB_DDSTAR_addr);
    internal ref uint SB_DDLEN => ref Register32(SB_DDLEN_addr);
    internal ref uint SB_DDDIR => ref Register32(SB_DDDIR_addr);
    internal ref uint SB_DDTSEL => ref Register32(SB_DDTSEL_addr);
    internal ref uint SB_DDEN => ref Register32(SB_DDEN_addr);
    internal ref uint SB_DDST => ref Register32(SB_DDST_addr);
    internal ref uint SB_DDSUSP => ref Register32(SB_DDSUSP_addr);
    internal ref uint SB_G2ID => ref Register32(SB_G2ID_addr);
    internal ref uint SB_G2DSTO => ref Register32(SB_G2DSTO_addr);
    internal ref uint SB_G2TRTO => ref Register32(SB_G2TRTO_addr);
    internal ref uint SB_G2MDMTO => ref Register32(SB_G2MDMTO_addr);
    internal ref uint SB_G2MDMW => ref Register32(SB_G2MDMW_addr);
    internal ref uint SB_G2APRO => ref Register32(SB_G2APRO_addr);
    internal ref uint SB_ADSTAGD => ref Register32(SB_ADSTAGD_addr);
    internal ref uint SB_ADSTARD => ref Register32(SB_ADSTARD_addr);
    internal ref uint SB_ADLEND => ref Register32(SB_ADLEND_addr);
    internal ref uint SB_E1STAGD => ref Register32(SB_E1STAGD_addr);
    internal ref uint SB_E1STARD => ref Register32(SB_E1STARD_addr);
    internal ref uint SB_E1LEND => ref Register32(SB_E1LEND_addr);
    internal ref uint SB_E2STAGD => ref Register32(SB_E2STAGD_addr);
    internal ref uint SB_E2STARD => ref Register32(SB_E2STARD_addr);
    internal ref uint SB_E2LEND => ref Register32(SB_E2LEND_addr);
    internal ref uint SB_DDSTAGD => ref Register32(SB_DDSTAGD_addr);
    internal ref uint SB_DDSTARD => ref Register32(SB_DDSTARD_addr);
    internal ref uint SB_DDLEND => ref Register32(SB_DDLEND_addr);
    internal ref uint SB_PDSTAP => ref Register32(SB_PDSTAP_addr);
    internal ref uint SB_PDSTAR => ref Register32(SB_PDSTAR_addr);
    internal ref uint SB_PDLEN => ref Register32(SB_PDLEN_addr);
    internal ref uint SB_PDDIR => ref Register32(SB_PDDIR_addr);
    internal ref uint SB_PDTSEL => ref Register32(SB_PDTSEL_addr);
    internal ref uint SB_PDEN => ref Register32(SB_PDEN_addr);
    internal ref uint SB_PDST => ref Register32(SB_PDST_addr);
    internal ref uint SB_PDAPRO => ref Register32(SB_PDAPRO_addr);
    internal ref uint SB_PDSTAPD => ref Register32(SB_PDSTAPD_addr);
    internal ref uint SB_PDSTARD => ref Register32(SB_PDSTARD_addr);
    internal ref uint SB_PDLEND => ref Register32(SB_PDLEND_addr);

    internal uint SB_ISTNRM1;
}
