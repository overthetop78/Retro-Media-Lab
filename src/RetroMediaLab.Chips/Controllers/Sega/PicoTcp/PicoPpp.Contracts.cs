namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal unsafe delegate int PicoPppSerialRead(PicoDevice device, void* buffer, int length);
internal delegate int PicoPppSerialSetSpeed(PicoDevice device, uint speed);

internal unsafe interface IPicoPppOperations
{
    void Destroy(PicoDevice device);
    PicoDevice? Create();
    int Connect(PicoDevice device);
    int Disconnect(PicoDevice device);

    int SetSerialRead(PicoDevice? device, PicoPppSerialRead? read);
    int SetSerialWrite(PicoDevice? device, PicoDeviceSend? write);
    int SetSerialSpeed(PicoDevice? device, PicoPppSerialSetSpeed? setSpeed);

    int SetApn(PicoDevice? device, byte* apn);
    int SetUsername(PicoDevice? device, byte* username);
    int SetPassword(PicoDevice? device, byte* password);
    int SetIp(PicoDevice? device, PicoIp4 ip);
    int SetDns1(PicoDevice? device, PicoIp4 ip);
    int SetDns2(PicoDevice? device, PicoIp4 ip);
    int SetPeerIp(PicoDevice? device, PicoIp4 ip);
    void Deinitialize();
}
