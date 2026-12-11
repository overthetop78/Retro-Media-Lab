namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public class Sh4SerialPipe
{
    public virtual void Write(byte data)
    {
    }

    public virtual void SendBreak()
    {
    }

    public virtual int Available() => 0;

    public virtual byte Read() => 0;
}

internal abstract class Sh4SerialPort
{
    internal abstract void SetPipe(Sh4SerialPipe? pipe);

    internal abstract void UpdateStatus();

    internal virtual void ReceiveBreak() => Sh4HostRuntime.Die("unsupported");
}
