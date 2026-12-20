using System.Runtime.CompilerServices;
using static RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrRegisters;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed unsafe partial class PvrRegisterBank
{
    internal ref T PvrReg<T>(uint address) where T : unmanaged =>
        ref Unsafe.As<byte, T>(ref RegisterBytes[address & RegisterMask]);

    internal ref uint ID_Reg => ref PvrReg<uint>(ID_addr);
    internal ref uint REVISION => ref PvrReg<uint>(REVISION_addr);
    internal ref uint SOFTRESET => ref PvrReg<uint>(SOFTRESET_addr);
    internal ref uint STARTRENDER => ref PvrReg<uint>(STARTRENDER_addr);
    internal ref uint TEST_SELECT => ref PvrReg<uint>(TEST_SELECT_addr);
    internal ref uint PARAM_BASE => ref PvrReg<uint>(PARAM_BASE_addr);
    internal ref uint REGION_BASE => ref PvrReg<uint>(REGION_BASE_addr);
    internal ref uint SPAN_SORT_CFG => ref PvrReg<uint>(SPAN_SORT_CFG_addr);
    internal ref VO_BORDER_COL_type VO_BORDER_COL => ref PvrReg<VO_BORDER_COL_type>(VO_BORDER_COL_addr);
    internal ref FB_R_CTRL_type FB_R_CTRL => ref PvrReg<FB_R_CTRL_type>(FB_R_CTRL_addr);
    internal ref FB_W_CTRL_type FB_W_CTRL => ref PvrReg<FB_W_CTRL_type>(FB_W_CTRL_addr);
    internal ref FB_W_LINESTRIDE_type FB_W_LINESTRIDE => ref PvrReg<FB_W_LINESTRIDE_type>(FB_W_LINESTRIDE_addr);
    internal ref uint FB_R_SOF1 => ref PvrReg<uint>(FB_R_SOF1_addr);
    internal ref uint FB_R_SOF2 => ref PvrReg<uint>(FB_R_SOF2_addr);
    internal ref FB_R_SIZE_type FB_R_SIZE => ref PvrReg<FB_R_SIZE_type>(FB_R_SIZE_addr);
    internal ref uint FB_W_SOF1 => ref PvrReg<uint>(FB_W_SOF1_addr);
    internal ref uint FB_W_SOF2 => ref PvrReg<uint>(FB_W_SOF2_addr);
    internal ref FB_X_CLIP_type FB_X_CLIP => ref PvrReg<FB_X_CLIP_type>(FB_X_CLIP_addr);
    internal ref FB_Y_CLIP_type FB_Y_CLIP => ref PvrReg<FB_Y_CLIP_type>(FB_Y_CLIP_addr);
    internal ref FPU_SHAD_SCALE_type FPU_SHAD_SCALE => ref PvrReg<FPU_SHAD_SCALE_type>(FPU_SHAD_SCALE_addr);
    internal ref float FPU_CULL_VAL => ref PvrReg<float>(FPU_CULL_VAL_addr);
    internal ref uint FPU_PARAM_CFG => ref PvrReg<uint>(FPU_PARAM_CFG_addr);
    internal ref uint HALF_OFFSET => ref PvrReg<uint>(HALF_OFFSET_addr);
    internal ref uint FPU_PERP_VAL => ref PvrReg<uint>(FPU_PERP_VAL_addr);
    internal ref ISP_BACKGND_D_type ISP_BACKGND_D => ref PvrReg<ISP_BACKGND_D_type>(ISP_BACKGND_D_addr);
    internal ref ISP_BACKGND_T_type ISP_BACKGND_T => ref PvrReg<ISP_BACKGND_T_type>(ISP_BACKGND_T_addr);
    internal ref uint ISP_FEED_CFG => ref PvrReg<uint>(ISP_FEED_CFG_addr);
    internal ref uint SDRAM_REFRESH => ref PvrReg<uint>(SDRAM_REFRESH_addr);
    internal ref uint SDRAM_ARB_CFG => ref PvrReg<uint>(SDRAM_ARB_CFG_addr);
    internal ref uint SDRAM_CFG => ref PvrReg<uint>(SDRAM_CFG_addr);
    internal ref RGBColor FOG_COL_RAM => ref PvrReg<RGBColor>(FOG_COL_RAM_addr);
    internal ref RGBColor FOG_COL_VERT => ref PvrReg<RGBColor>(FOG_COL_VERT_addr);
    internal ref FOG_DENSITY_type FOG_DENSITY => ref PvrReg<FOG_DENSITY_type>(FOG_DENSITY_addr);
    internal ref RGBAColor FOG_CLAMP_MAX => ref PvrReg<RGBAColor>(FOG_CLAMP_MAX_addr);
    internal ref RGBAColor FOG_CLAMP_MIN => ref PvrReg<RGBAColor>(FOG_CLAMP_MIN_addr);
    internal ref uint SPG_TRIGGER_POS => ref PvrReg<uint>(SPG_TRIGGER_POS_addr);
    internal ref SPG_HBLANK_INT_type SPG_HBLANK_INT => ref PvrReg<SPG_HBLANK_INT_type>(SPG_HBLANK_INT_addr);
    internal ref SPG_VBLANK_INT_type SPG_VBLANK_INT => ref PvrReg<SPG_VBLANK_INT_type>(SPG_VBLANK_INT_addr);
    internal ref SPG_CONTROL_type SPG_CONTROL => ref PvrReg<SPG_CONTROL_type>(SPG_CONTROL_addr);
    internal ref SPG_HBLANK_type SPG_HBLANK => ref PvrReg<SPG_HBLANK_type>(SPG_HBLANK_addr);
    internal ref SPG_LOAD_type SPG_LOAD => ref PvrReg<SPG_LOAD_type>(SPG_LOAD_addr);
    internal ref SPG_VBLANK_type SPG_VBLANK => ref PvrReg<SPG_VBLANK_type>(SPG_VBLANK_addr);
    internal ref SPG_WIDTH_type SPG_WIDTH => ref PvrReg<SPG_WIDTH_type>(SPG_WIDTH_addr);
    internal ref uint TEXT_CONTROL => ref PvrReg<uint>(TEXT_CONTROL_addr);
    internal ref VO_CONTROL_type VO_CONTROL => ref PvrReg<VO_CONTROL_type>(VO_CONTROL_addr);
    internal ref VO_STARTX_type VO_STARTX => ref PvrReg<VO_STARTX_type>(VO_STARTX_addr);
    internal ref VO_STARTY_type VO_STARTY => ref PvrReg<VO_STARTY_type>(VO_STARTY_addr);
    internal ref SCALER_CTL_type SCALER_CTL => ref PvrReg<SCALER_CTL_type>(SCALER_CTL_addr);
    internal ref uint PAL_RAM_CTRL => ref PvrReg<uint>(PAL_RAM_CTRL_addr);
    internal ref SPG_STATUS_type SPG_STATUS => ref PvrReg<SPG_STATUS_type>(SPG_STATUS_addr);
    internal ref uint FB_BURSTCTRL => ref PvrReg<uint>(FB_BURSTCTRL_addr);
    internal ref uint FB_C_SOF => ref PvrReg<uint>(FB_C_SOF_addr);
    internal ref uint Y_COEFF => ref PvrReg<uint>(Y_COEFF_addr);
    internal ref uint PT_ALPHA_REF => ref PvrReg<uint>(PT_ALPHA_REF_addr);
    internal ref uint TA_OL_BASE => ref PvrReg<uint>(TA_OL_BASE_addr);
    internal ref uint TA_ISP_BASE => ref PvrReg<uint>(TA_ISP_BASE_addr);
    internal ref uint TA_OL_LIMIT => ref PvrReg<uint>(TA_OL_LIMIT_addr);
    internal ref uint TA_ISP_LIMIT => ref PvrReg<uint>(TA_ISP_LIMIT_addr);
    internal ref uint TA_NEXT_OPB => ref PvrReg<uint>(TA_NEXT_OPB_addr);
    internal ref uint TA_ITP_CURRENT => ref PvrReg<uint>(TA_ITP_CURRENT_addr);
    internal ref TA_GLOB_TILE_CLIP_type TA_GLOB_TILE_CLIP => ref PvrReg<TA_GLOB_TILE_CLIP_type>(TA_GLOB_TILE_CLIP_addr);
    internal ref uint TA_ALLOC_CTRL => ref PvrReg<uint>(TA_ALLOC_CTRL_addr);
    internal ref uint TA_LIST_INIT => ref PvrReg<uint>(TA_LIST_INIT_addr);
    internal ref uint TA_YUV_TEX_BASE => ref PvrReg<uint>(TA_YUV_TEX_BASE_addr);
    internal ref TA_YUV_TEX_CTRL_type TA_YUV_TEX_CTRL => ref PvrReg<TA_YUV_TEX_CTRL_type>(TA_YUV_TEX_CTRL_addr);
    internal ref uint TA_YUV_TEX_CNT => ref PvrReg<uint>(TA_YUV_TEX_CNT_addr);
    internal ref uint TA_LIST_CONT => ref PvrReg<uint>(TA_LIST_CONT_addr);
    internal ref uint TA_NEXT_OPB_INIT => ref PvrReg<uint>(TA_NEXT_OPB_INIT_addr);

    internal uint* FOG_TABLE => (uint*)Unsafe.AsPointer(ref PvrReg<uint>(FOG_TABLE_START_addr));

    internal uint* TA_OL_POINTERS => (uint*)Unsafe.AsPointer(ref PvrReg<uint>(TA_OL_POINTERS_START_addr));

    internal uint* PALETTE_RAM => (uint*)Unsafe.AsPointer(ref PvrReg<uint>(PALETTE_RAM_START_addr));
}
