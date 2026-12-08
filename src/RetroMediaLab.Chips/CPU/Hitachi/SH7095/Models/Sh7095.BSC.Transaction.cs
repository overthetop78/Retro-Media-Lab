using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models;

internal struct Sh7095BscTransaction
{
    public Sh7095BscPhase Phase;
    public Sh7095BscMemory Memory;
    public Sh7095BusCycleType Type;
    public uint Address;
    public uint Data0, Data1, Data2, Data3;
    public uint BeatData;
    public ulong StartedAt, BeatStartedAt, NextEvent;
    public ushort Bcr1, Wcr, Mcr;
    public byte Area, Width, Length, Completed, BeatBytes, ByteEnable, Bank;
    public bool Write, LittleEndian, CommandStarted, Aborted;
    public byte CommandAreas;
}
