using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private const uint DmaForcedStop = 1;
    private const uint MainDmaActiveStatusMask = 0x1110;
    private const uint DmaABusStatusMask = 0x300000;
    private const uint DmaStartFactorMask = 7;
    private const int DmaStatusFinished = 0;
    private const int DmaStatusWaitingFactor = 1;
    private const int DmaStatusQueued = 2;
    private const int DmaStatusActive = 3;
    private const int DmaTransferAToB = 1;
    private const int DmaTransferCpuToB = 2;
    private const int DmaTransferAToCpu = 3;
    private const int DmaTransferBToCpu = 4;
    private const int DmaTransferCpuToA = 5;
    private const int DmaTransferBToA = 6;
    private const int DspCpuBus = 1;
    private const int DspBBus = 2;
    private const int DspABus = 3;
}
