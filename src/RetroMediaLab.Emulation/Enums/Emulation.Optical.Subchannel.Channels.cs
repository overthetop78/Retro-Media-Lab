namespace RetroMediaLab.Emulation.Enums;

[Flags]
public enum EmulationOpticalSubchannelChannels : byte
{
    None = 0,

    W = 0x01,
    V = 0x02,
    U = 0x04,
    T = 0x08,
    S = 0x10,
    R = 0x20,
    Q = 0x40,
    P = 0x80,

    Rw = R | S | T | U | V | W,
    Pq = P | Q,
    All = Pq | Rw
}
