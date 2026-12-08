namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Interfaces;

public interface ISh7095InterruptVectorBus
{
    byte FetchInterruptVector(int level);
}
