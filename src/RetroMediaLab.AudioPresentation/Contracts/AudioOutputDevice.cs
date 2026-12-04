namespace RetroMediaLab.AudioPresentation.Contracts;

public sealed record AudioOutputDevice(string Id, string Name)
{
    public override string ToString() => Name;
}
