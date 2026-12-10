// Copyright (C) 1998-2002 Andreas Mueller <andreas@daneb.de>
// Sector encoding translated from lec.cpp in Mednafen (originally cdrdao).
// SPDX-License-Identifier: GPL-2.0-or-later

using System.Buffers.Binary;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

internal static class OpticalSectorEncoder
{
    private const int HeaderOffset = 12;
    private const int DataOffset = 16;
    private const int Mode1EdcOffset = 2064;
    private const int Mode1IntermediateOffset = 2068;
    private const int Mode2Form2EdcOffset = 2348;


    private static void SetSyncPattern(Span<byte> sector)
    {
        sector[0] = 0;
        sector.Slice(1, 10).Fill(0xFF);
        sector[11] = 0;
    }

    private static byte ToBcd(byte value) => (byte)((((value / 10) << 4) & 0xF0) | (value % 10));

    private static void SetSectorHeader(byte mode, uint fad, Span<byte> sector)
    {
        sector[HeaderOffset] = ToBcd(unchecked((byte)(fad / (60 * 75))));
        sector[HeaderOffset + 1] = ToBcd((byte)((fad / 75) % 60));
        sector[HeaderOffset + 2] = ToBcd((byte)(fad % 75));
        sector[HeaderOffset + 3] = mode;
    }

    internal static void EncodeMode1(uint fad, Span<byte> sector)
    {
        SetSyncPattern(sector);
        SetSectorHeader(1, fad, sector);
        BinaryPrimitives.WriteUInt32LittleEndian(sector[Mode1EdcOffset..], OpticalSectorEdc.Calculate(sector[..Mode1EdcOffset]));
        sector.Slice(Mode1IntermediateOffset, 8).Clear();
        OpticalSectorEcc.Generate(sector);
    }

    internal static void EncodeMode2(uint fad, Span<byte> sector)
    {
        SetSyncPattern(sector);
        SetSectorHeader(2, fad, sector);
    }

    internal static void EncodeMode2Form1(uint fad, Span<byte> sector)
    {
        SetSyncPattern(sector);
        sector.Slice(HeaderOffset, 4).Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(sector[2072..], OpticalSectorEdc.Calculate(sector[16..2072]));
        OpticalSectorEcc.Generate(sector);
        SetSectorHeader(2, fad, sector);
    }

    internal static void EncodeMode2Form2(uint fad, Span<byte> sector)
    {
        SetSyncPattern(sector);
        BinaryPrimitives.WriteUInt32LittleEndian(sector[Mode2Form2EdcOffset..], OpticalSectorEdc.Calculate(sector[DataOffset..Mode2Form2EdcOffset]));
        SetSectorHeader(2, fad, sector);
    }
}
