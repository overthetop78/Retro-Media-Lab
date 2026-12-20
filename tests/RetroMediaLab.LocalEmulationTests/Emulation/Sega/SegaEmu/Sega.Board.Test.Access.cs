using System.Reflection;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu;

internal static class SegaBoardTestAccess
{
    internal static Type ImplementationType(object board)
    {
        ArgumentNullException.ThrowIfNull(board);
        for (Type? type = board.GetType(); type is not null; type = type.BaseType)
            if (type.GetField("_vdp", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) is not null)
                return type;
        throw new InvalidOperationException("The machine board implementation was not found.");
    }
}
