namespace RetroMediaLab.Infrastructure.Hardware.Input.SDL;

internal sealed record SdlControllerDatabaseEntry(string Name, IReadOnlyDictionary<string, string> Mappings);
