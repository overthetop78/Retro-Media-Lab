namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
public enum SmpcCommand : byte
{
    MshOn=0x00, SshOn=0x02, SshOff=0x03, SoundOn=0x06, SoundOff=0x07,
    CdOn=0x08, CdOff=0x09, SystemReset=0x0d, Clock352=0x0e, Clock320=0x0f,
    Intback=0x10, SetTime=0x16, SetSmem=0x17, NmiRequest=0x18,
    ResetEnable=0x19, ResetDisable=0x1a
}
