using System.IO;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;
using RetroMediaLab.Infrastructure.Hardware.Media;

namespace RetroMediaLab.LocalEmulationTests.Infrastructure.Hardware.Media;

[SupportedOSPlatform("windows")]
public sealed class WindowsOpticalScsiTests
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Header
    {
        public ushort Length;
        public byte Status, Path, Target, Lun, CdbLength, SenseLength, Direction;
        public uint TransferLength, Timeout;
        public nuint DataOffset;
        public uint SenseOffset;
        public uint Cdb1, Cdb2, Cdb3, Cdb4;
    }

    [Fact]
    public void RawFramesSelectAnySectorTypeAndRawPw()
    {
        using var transport = new WindowsOpticalScsiTransport(new SafeFileHandle(IntPtr.Zero, false),
            (SafeFileHandle handle, uint control, byte[] input, int inputSize, byte[] output,
                int outputSize, out int returned, IntPtr overlapped) =>
            {
                var header = MemoryMarshal.Read<Header>(input);
                int offset = (int)Marshal.OffsetOf<Header>(nameof(Header.Cdb1));
                Assert.Equal(new byte[] { 0xBE, 0, 0, 0, 0, 7, 0, 0, 2, 0xF8, 1, 0 }, input.AsSpan(offset, 12).ToArray());
                Assert.Equal(4896u, header.TransferLength);
                output.AsSpan((int)header.DataOffset, 4896).Fill(0x5C);
                returned = outputSize;
                return true;
            });
        Assert.All(transport.ReadRawCdFrames(7, 2), value => Assert.Equal(0x5C, value));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void FullTocReadsExactLengthAndRejectsTruncationOrChange(int failure)
    {
        int calls = 0;
        byte[] expected = new byte[15];
        expected[1] = 13;
        expected[2] = expected[3] = 1;
        using var transport = new WindowsOpticalScsiTransport(new SafeFileHandle(IntPtr.Zero, false),
            (SafeFileHandle handle, uint control, byte[] input, int inputSize, byte[] output,
                int outputSize, out int returned, IntPtr overlapped) =>
            {
                calls++;
                var header = MemoryMarshal.Read<Header>(input);
                int length = calls == 1 ? 4 : 16;
                int offset = (int)Marshal.OffsetOf<Header>(nameof(Header.Cdb1));
                Assert.Equal(new byte[] { 0x43, 2, 2, 0, 0, 0, 0, 0, (byte)length, 0 }, input.AsSpan(offset, 10).ToArray());
                Assert.Equal((uint)length, header.TransferLength);
                int actual = failure == 1 && calls == 1 ? 3 : failure == 3 && calls == 2 ? 14 : calls == 1 ? 4 : 15;
                expected.AsSpan(0, actual).CopyTo(output.AsSpan((int)header.DataOffset));
                if (failure == 2 && calls == 1) output[(int)header.DataOffset + 1] = 2;
                if (failure == 4 && calls == 2) output[(int)header.DataOffset + 3] = 2;
                header.TransferLength = (uint)actual;
                MemoryMarshal.Write(output, in header);
                returned = (int)header.DataOffset + actual;
                return true;
            });
        if (failure == 0) Assert.Equal(expected, transport.ReadFullTableOfContents());
        else if (failure <= 2) Assert.Throws<InvalidDataException>(() => transport.ReadFullTableOfContents());
        else Assert.Throws<IOException>(() => transport.ReadFullTableOfContents());
        Assert.Equal(failure is 1 or 2 ? 1 : 2, calls);
    }

    [Theory]
    [InlineData(59, 59)]
    [InlineData(59, 60)]
    [InlineData(169, 169)]
    [InlineData(169, 170)]
    [InlineData(268, 268)]
    [InlineData(301, 301)]
    [InlineData(301, 302)]
    [InlineData(59, 58)]
    [InlineData(169, 168)]
    [InlineData(268, 267)]
    [InlineData(301, 300)]
    public void FullTocUsesEvenAllocationAndRetainsOnlyDeclaredBytes(int declared, int returnedLength)
    {
        int calls = 0;
        byte[] expected = Enumerable.Range(0, declared).Select(i => (byte)(i * 13)).ToArray();
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(expected, (ushort)(declared - 2));
        expected[2] = expected[3] = 1;
        using var transport = new WindowsOpticalScsiTransport(new SafeFileHandle(IntPtr.Zero, false),
            (SafeFileHandle handle, uint control, byte[] input, int inputSize, byte[] output,
                int outputSize, out int returned, IntPtr overlapped) =>
            {
                calls++;
                var header = MemoryMarshal.Read<Header>(input);
                int capacity = calls == 1 ? 4 : (declared + 1) & ~1;
                int offset = (int)Marshal.OffsetOf<Header>(nameof(Header.Cdb1));
                Assert.Equal(capacity, System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(input.AsSpan(offset + 7, 2)));
                Assert.Equal((uint)capacity, header.TransferLength);
                int actual = calls == 1 ? 4 : returnedLength;
                output.AsSpan((int)header.DataOffset, capacity).Fill(0xE7);
                expected.AsSpan(0, Math.Min(actual, declared)).CopyTo(output.AsSpan((int)header.DataOffset));
                header.TransferLength = (uint)actual;
                MemoryMarshal.Write(output, in header);
                returned = (int)header.DataOffset + actual;
                return true;
            });
        if (returnedLength < declared) Assert.Throws<IOException>(() => transport.ReadFullTableOfContents());
        else Assert.Equal(expected, transport.ReadFullTableOfContents());
        Assert.Equal(2, calls);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExistingRawReadDoesNotRequestSubchannels(bool audio)
    {
        using var transport = new WindowsOpticalScsiTransport(new SafeFileHandle(IntPtr.Zero, false),
            (SafeFileHandle handle, uint control, byte[] input, int inputSize, byte[] output,
                int outputSize, out int returned, IntPtr overlapped) =>
            {
                var header = MemoryMarshal.Read<Header>(input);
                int offset = (int)Marshal.OffsetOf<Header>(nameof(Header.Cdb1));
                Assert.Equal(new byte[] { 0xBE, audio ? (byte)4 : (byte)0,
                    0, 0, 0, 150, 0, 0, 1, audio ? (byte)0x10 : (byte)0xF8, 0, 0 },
                    input.AsSpan(offset, 12).ToArray());
                Assert.Equal(2352u, header.TransferLength);
                output.AsSpan((int)header.DataOffset, 2352).Fill(0xA5);
                returned = outputSize;
                return true;
            });
        byte[] raw = transport.ReadRawCdSectors(150, 1, audio);
        Assert.Equal(2352, raw.Length);
        Assert.All(raw, value => Assert.Equal(0xA5, value));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReadCdRequestsSixRawPwFramesAndPreservesEveryByte(bool audio)
    {
        int calls = 0;
        using var transport = new WindowsOpticalScsiTransport(new SafeFileHandle(IntPtr.Zero, false),
            (SafeFileHandle handle, uint control, byte[] input, int inputSize, byte[] output,
                int outputSize, out int returned, IntPtr overlapped) =>
            {
                calls++;
                Assert.Equal(0x0004D004u, control);
                var header = MemoryMarshal.Read<Header>(input);
                Assert.Equal(12, header.CdbLength);
                Assert.Equal(1, header.Direction);
                Assert.Equal(14688u, header.TransferLength);
                int offset = (int)Marshal.OffsetOf<Header>(nameof(Header.Cdb1));
                Assert.Equal(new byte[] { 0xBE, audio ? (byte)4 : (byte)0,
                    0x12, 0x34, 0x56, 0x78, 0, 0, 6, audio ? (byte)0x10 : (byte)0xF8, 1, 0 },
                    input.AsSpan(offset, 12).ToArray());
                for (int i = 0; i < 14688; i++) output[(int)header.DataOffset + i] = (byte)(i * 13);
                returned = outputSize;
                return true;
            });
        byte[] result = transport.ReadRawCdSectorsWithSubchannels(0x12345678, 6, audio);
        Assert.Equal(1, calls);
        Assert.Equal(14688, result.Length);
        Assert.Equal(Enumerable.Range(0, 14688).Select(i => (byte)(i * 13)), result);
        for (int frame = 0; frame < 6; frame++)
            Assert.Equal(Enumerable.Range(frame * 2448 + 2352, 96).Select(i => (byte)(i * 13)),
                result.AsSpan(frame * 2448 + 2352, 96).ToArray());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ReadCdReportsIncompleteInvalidScsiAndNativeFailures(int failure)
    {
        using var transport = new WindowsOpticalScsiTransport(new SafeFileHandle(IntPtr.Zero, false),
            (SafeFileHandle handle, uint control, byte[] input, int inputSize, byte[] output,
                int outputSize, out int returned, IntPtr overlapped) =>
            {
                var header = MemoryMarshal.Read<Header>(input);
                if (failure == 0) header.TransferLength--;
                if (failure == 1) header.TransferLength++;
                if (failure == 2)
                {
                    header.Status = 2;
                    output[(int)header.SenseOffset] = 0x70;
                }
                MemoryMarshal.Write(output, in header);
                returned = outputSize;
                return failure != 3;
            });
        if (failure == 0)
            Assert.Throws<EndOfStreamException>(() => transport.ReadRawCdSectorsWithSubchannels(123, 1, false));
        else if (failure == 3)
            Assert.Throws<Win32Exception>(() => transport.ReadRawCdSectorsWithSubchannels(123, 1, false));
        else
        {
            var error = Assert.Throws<IOException>(() => transport.ReadRawCdSectorsWithSubchannels(123, 1, false));
            if (failure == 2) Assert.Contains("sense 70", error.Message);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void InvalidTransferCountsNeverReachWindows(byte count)
    {
        using var transport = new WindowsOpticalScsiTransport(new SafeFileHandle(IntPtr.Zero, false),
            (SafeFileHandle handle, uint control, byte[] input, int inputSize, byte[] output,
                int outputSize, out int returned, IntPtr overlapped) =>
            { returned = 0; throw new InvalidOperationException("Unexpected native call"); });
        Assert.Throws<ArgumentOutOfRangeException>(() => transport.ReadRawCdSectorsWithSubchannels(0, count, false));
    }
}
