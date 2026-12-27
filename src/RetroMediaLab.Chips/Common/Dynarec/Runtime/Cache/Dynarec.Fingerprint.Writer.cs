using System;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class FingerprintWriter : IDisposable
    {
        private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        private readonly byte[] _scratch = new byte[sizeof(ulong)];
        internal void Number(ulong value)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(_scratch, value);
            _hash.AppendData(_scratch);
        }
        internal void Integer(int value) => Number(unchecked((ulong)(long)value));
        internal void Flag(bool value) => Number(value ? 1UL : 0);
        internal void Guid(Guid value)
        {
            Span<byte> bytes = stackalloc byte[Limits.GuidBytes];
            if (!value.TryWriteBytes(bytes)) throw Errors.Create(ErrorCode.Code);
            _hash.AppendData(bytes);
        }
        internal CodeFingerprint Finish()
        {
            Span<byte> bytes = stackalloc byte[Limits.FingerprintBytes];
            if (_hash.GetHashAndReset(bytes) != bytes.Length) throw Errors.Create(ErrorCode.Code);
            return new(BinaryPrimitives.ReadUInt64LittleEndian(bytes),
                BinaryPrimitives.ReadUInt64LittleEndian(bytes[sizeof(ulong)..]),
                BinaryPrimitives.ReadUInt64LittleEndian(bytes[(sizeof(ulong) * 2)..]),
                BinaryPrimitives.ReadUInt64LittleEndian(bytes[(sizeof(ulong) * 3)..]));
        }
        public void Dispose() => _hash.Dispose();
    }
}
