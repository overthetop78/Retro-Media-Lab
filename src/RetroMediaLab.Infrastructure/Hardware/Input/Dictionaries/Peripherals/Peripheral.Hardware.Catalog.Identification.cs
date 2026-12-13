using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    public static PeripheralHardwareMatch? Identify(
        ushort vendorId,
        ushort productId,
        ushort? hardwareRevision = null,
        string? interfaceId = null)
    {
        if (vendorId == 0 && productId == 0)
            return null;

        PeripheralHardwareDefinition? matched = null;
        bool exact = false;
        int bestScore = -1;
        bool ambiguous = false;

        foreach (var definition in Definitions.Values)
        {
            foreach (var identity in definition.Identities)
            {
                if (identity.VendorId != vendorId
                    || identity.ProductId != productId)
                {
                    continue;
                }

                if (identity.HardwareRevision is not null
                    && identity.HardwareRevision != hardwareRevision)
                {
                    continue;
                }

                if (identity.InterfaceId is not null
                    && !string.Equals(
                        identity.InterfaceId,
                        interfaceId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int score = 0;

                if (identity.HardwareRevision is not null)
                    score++;

                if (identity.InterfaceId is not null)
                    score++;

                if (score > bestScore)
                {
                    matched = definition;
                    exact = identity.IsExactModelMatch;
                    bestScore = score;
                    ambiguous = false;
                }
                else if (score == bestScore)
                {
                    if (matched?.Id != definition.Id)
                        ambiguous = true;
                    else
                        exact |= identity.IsExactModelMatch;
                }
            }
        }

        return matched is null || ambiguous
            ? null
            : new PeripheralHardwareMatch(matched, exact);
    }
}
