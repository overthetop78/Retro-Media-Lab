using System.Buffers.Binary;
using Acb4000ParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;
using Address = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000Constants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Valeurs du paramétrage de carte ; aucun fichier DSC ni stockage de paramètres n'est connu ici.</summary>
/// <remarks>WritePrecompensation conserve les octets reçus pour la restitution mais le 4000 ignore leur valeur :
/// le précompensateur physique dépend du courant réduit et du cavalier de carte.</remarks>
public readonly record struct Acb4000DriveParameters(ushort BlockSize, ushort Cylinders, byte Heads,
    ushort ReducedWriteCurrent, ushort WritePrecompensation, byte LandingZone, byte StepRate)
{
    public static Acb4000DriveParameters Default { get; } = new(Acb4000ParameterConstants.MinimumBlockSize, Acb4000ParameterConstants.DefaultCylinders,
        Acb4000ParameterConstants.DefaultHeads, Acb4000ParameterConstants.DefaultReducedCurrentCylinder, Acb4000ParameterConstants.DefaultReducedCurrentCylinder, 0, Acb4000ParameterConstants.NonBufferedStepCode);

    public bool IsValid => BlockSize is Acb4000ParameterConstants.MinimumBlockSize or Acb4000ParameterConstants.MediumBlockSize or Acb4000ParameterConstants.MaximumBlockSize
        && Cylinders is >= Acb4000ParameterConstants.MinimumCylinders and <= Acb4000ParameterConstants.MaximumCylinders
        && Heads is >= Acb4000ParameterConstants.MinimumHeads and <= Acb4000ParameterConstants.MaximumHeads
        && ReducedWriteCurrent <= Acb4000ParameterConstants.MaximumReducedCurrentCylinder
        && StepRate <= Acb4000ParameterConstants.FastBufferedStepCode;

    public int StepPulseNanoseconds => StepRate switch
    {
        Acb4000ParameterConstants.NonBufferedStepCode => Acb4000ParameterConstants.NonBufferedStepNanoseconds,
        Acb4000ParameterConstants.BufferedStepCode => Acb4000ParameterConstants.BufferedStepNanoseconds,
        Acb4000ParameterConstants.FastBufferedStepCode => Acb4000ParameterConstants.FastBufferedStepNanoseconds,
        _ => throw new InvalidOperationException()
    };

    public int LandingCylinder => (LandingZone & Acb4000ParameterConstants.LandingBeforeTrackZeroMask) != 0
        ? -(LandingZone & Acb4000ParameterConstants.LandingDistanceMask)
        : Cylinders - 1 + (LandingZone & Acb4000ParameterConstants.LandingDistanceMask);

    /// <summary>Décode une liste extent et son éventuelle liste de lecteur. Une extension après les 22 octets
    /// n'est pas interprétée ici ; la commande décide de la longueur de transfert autorisée.</summary>
    public static bool TryDecode(ReadOnlySpan<byte> data, Acb4000DriveParameters previous, out Acb4000DriveParameters result)
    {
        result = previous;
        if (data.Length < Acb4000ParameterConstants.ExtentParameterLength || data.Length is > Acb4000ParameterConstants.ExtentParameterLength and < Acb4000ParameterConstants.DriveParameterLength)
            return false;
        if (data[Acb4000ParameterConstants.ExtentLengthOffset] != Acb4000ParameterConstants.ExtentLength) return false;
        for (var index = 0; index < Acb4000ParameterConstants.ExtentLengthOffset; index++)
            if (data[index] != 0) return false;
        // MFM density and the reserved extent bytes, including the unsupported partial-extent fields.
        for (var index = Acb4000ParameterConstants.DensityOffset; index < Acb4000ParameterConstants.BlockSizeHighOffset; index++)
            if (data[index] != 0) return false;
        var blockSize = data[Acb4000ParameterConstants.BlockSizeHighOffset] << Address.AddressHighShift
            | data[Acb4000ParameterConstants.BlockSizeMiddleOffset] << Address.AddressMiddleShift | data[Acb4000ParameterConstants.BlockSizeLowOffset];
        if (blockSize is not (Acb4000ParameterConstants.MinimumBlockSize or Acb4000ParameterConstants.MediumBlockSize or Acb4000ParameterConstants.MaximumBlockSize)) return false;
        var candidate = previous with { BlockSize = (ushort)blockSize };
        if (data.Length >= Acb4000ParameterConstants.DriveParameterLength)
        {
            if (data[Acb4000ParameterConstants.ListCodeOffset] != Acb4000ParameterConstants.ListCode) return false;
            candidate = new((ushort)blockSize,
                BinaryPrimitives.ReadUInt16BigEndian(data[Acb4000ParameterConstants.CylinderOffset..]), data[Acb4000ParameterConstants.HeadOffset],
                BinaryPrimitives.ReadUInt16BigEndian(data[Acb4000ParameterConstants.ReducedCurrentOffset..]),
                BinaryPrimitives.ReadUInt16BigEndian(data[Acb4000ParameterConstants.PrecompensationOffset..]),
                data[Acb4000ParameterConstants.LandingOffset], data[Acb4000ParameterConstants.StepRateOffset]);
        }
        if (!candidate.IsValid) return false;
        result = candidate;
        return true;
    }

    public void Write(Span<byte> destination, bool includeDriveParameters = true)
    {
        if (!IsValid) throw new InvalidOperationException();
        var length = includeDriveParameters ? Acb4000ParameterConstants.DriveParameterLength : Acb4000ParameterConstants.ExtentParameterLength;
        if (destination.Length < length) throw new ArgumentException(nameof(destination));
        destination[..length].Clear();
        destination[Acb4000ParameterConstants.ExtentLengthOffset] = Acb4000ParameterConstants.ExtentLength;
        destination[Acb4000ParameterConstants.BlockSizeMiddleOffset] = (byte)(BlockSize >> Address.AddressMiddleShift);
        destination[Acb4000ParameterConstants.BlockSizeLowOffset] = (byte)BlockSize;
        if (!includeDriveParameters) return;
        destination[Acb4000ParameterConstants.ListCodeOffset] = Acb4000ParameterConstants.ListCode;
        BinaryPrimitives.WriteUInt16BigEndian(destination[Acb4000ParameterConstants.CylinderOffset..], Cylinders);
        destination[Acb4000ParameterConstants.HeadOffset] = Heads;
        BinaryPrimitives.WriteUInt16BigEndian(destination[Acb4000ParameterConstants.ReducedCurrentOffset..], ReducedWriteCurrent);
        BinaryPrimitives.WriteUInt16BigEndian(destination[Acb4000ParameterConstants.PrecompensationOffset..], WritePrecompensation);
        destination[Acb4000ParameterConstants.LandingOffset] = LandingZone;
        destination[Acb4000ParameterConstants.StepRateOffset] = StepRate;
    }
}
