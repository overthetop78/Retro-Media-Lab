using System.IO;

namespace RetroMediaLab.Network.Protocols.V42;
public sealed class V42Timer(Func<ulong> nowNanoseconds, ulong durationNanoseconds)
{
    private ulong _start;
    public void Start() => _start = nowNanoseconds();
    public bool Expired() => nowNanoseconds() - _start >= durationNanoseconds;
    public void CaptureContext(BinaryWriter writer) => writer.Write(_start);
    public void RestoreContext(BinaryReader reader) => _start = reader.ReadUInt64();
}
