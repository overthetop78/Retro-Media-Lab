namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastGdRomHleContracts
{
    internal const uint SyscallGdRom = 0x00;

    internal enum EntryPoint
    {
        GDROM_REQ_CMD,
        GDROM_GET_CMD_STAT,
        GDROM_EXEC_SERVER,
        GDROM_INIT_SYSTEM,
        GDROM_GET_DRV_STAT,
        GDROM_G1_DMA_END,
        GDROM_REQ_DMA_TRANS,
        GDROM_CHECK_DMA_TRANS,
        GDROM_READ_ABORT,
        GDROM_RESET,
        GDROM_CHANGE_DATA_TYPE,
        GDROM_SET_PIO_CALLBACK,
        GDROM_REQ_PIO_TRANS,
        GDROM_CHECK_PIO_TRANS
    }

    internal enum Command : uint
    {
        GDCC_NONE = 0,
        GDCC_PIOREAD = 0x10,
        GDCC_DMAREAD,
        GDCC_GETTOC,
        GDCC_GETTOC2,
        GDCC_PLAY,
        GDCC_PLAY2,
        GDCC_PAUSE,
        GDCC_RELEASE,
        GDCC_INIT,
        GDCC_READABORT,
        GDCC_OPEN,
        GDCC_SEEK,
        GDCC_DMA_READ_REQ,
        GDCC_GETQINFO,
        GDCC_REQ_MODE,
        GDCC_SET_MODE,
        GDCC_SCAN,
        GDCC_STOP,
        GDCC_GETSCD,
        GDCC_REQ_SES,
        GDCC_REQ_STAT,
        GDCC_PIOREADREQ,
        GDCC_MULTI_DMAREAD,
        GDCC_MULTI_PIOREAD,
        GDCC_GET_VERSION,
        GDCC_CMDA,
        GDCC_CMDB,
        GDCC_CMDC,
        GDCC_CMDD,
        GDCC_CMDE,
        GDCC_CMDF,
        GDCC_CMDG,
        GDCC_REQ_DMA_TRANS = 0x106,
        GDCC_REQ_PIO_TRANS = 0x10C
    }

    internal enum Wait
    {
        GDC_WAIT_INTERNAL,
        GDC_WAIT_IRQ
    }

    internal enum MiscCommand
    {
        MISC_INIT,
        MISC_SETVECTOR
    }

    internal enum ReturnValue
    {
        GDC_ERR = -1,
        GDC_OK,
        GDC_BUSY,
        GDC_COMPLETE,
        GDC_CONTINUE,
        GDC_SMPHR_BUSY,
        GDC_RET1,
        GDC_RET2
    }

    internal enum DriveStatus
    {
        GD_STAT_BUSY,
        GD_STAT_PAUSE,
        GD_STAT_STANDBY,
        GD_STAT_PLAY,
        GD_STAT_SEEK,
        GD_STAT_SCAN,
        GD_STAT_OPEN,
        GD_STAT_NODISC,
        GD_STAT_RETRY,
        GD_STAT_ERROR
    }
}

internal static unsafe partial class DreamcastGdRomHle
{
    internal static partial void Op();
    internal static partial void Reset();
}
