using Microsoft.Win32.SafeHandles;
using System.Security.Cryptography;

namespace BunnySrv.Utility {
    /// <summary>
    /// Read-only, seekable plaintext view of an AES-CBC (PKCS7) encrypted media file.
    /// Each read decrypts only the blocks it needs, using the previous ciphertext block as IV,
    /// so range requests never decrypt from the start of the file.
    /// </summary>
    public sealed class MediaReadStream : Stream {
        private const int BlockSize = 16;
        private const int MaxChunk = 1024 * 1024;

        private readonly SafeFileHandle _Handle;
        private readonly Aes _Aes;
        private readonly byte[] _IV;
        private readonly long _DataOffset;
        private readonly long _CipherLength;
        private long _Position;

        /// <summary>True when the ciphertext is not block aligned or its padding is invalid (e.g. an interrupted upload).</summary>
        public bool IsCorrupt { get; }

        public override long Length { get; }

        /// <param name="fixedIV">The IV for legacy files; null means the first 16 bytes of the file are the IV.</param>
        public static MediaReadStream Open(string path, byte[] key, byte[]? fixedIV) {
            SafeFileHandle handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            try {
                return new MediaReadStream(handle, key, fixedIV);
            } catch {
                handle.Dispose();
                throw;
            }
        }

        private MediaReadStream(SafeFileHandle handle, byte[] key, byte[]? fixedIV) {
            _Handle = handle;
            _Aes = Aes.Create();
            _Aes.Key = key;

            long fileLength = RandomAccess.GetLength(handle);
            if(fixedIV == null) {
                _DataOffset = BlockSize;
                _IV = new byte[BlockSize];
                if(fileLength < BlockSize || RandomAccess.Read(handle, _IV, 0) != BlockSize) {
                    IsCorrupt = true;
                    return;
                }
            } else {
                _IV = fixedIV;
            }

            _CipherLength = fileLength - _DataOffset;
            if(_CipherLength < BlockSize || _CipherLength % BlockSize != 0) {
                IsCorrupt = true;
                return;
            }

            // Only the last block is needed to learn the padding, and with it the exact plaintext length
            byte[] lastBlock = DecryptBlocks(_CipherLength / BlockSize - 1, 1);
            int pad = lastBlock[BlockSize - 1];
            if(pad < 1 || pad > BlockSize || lastBlock.AsSpan(BlockSize - pad).ContainsAnyExcept((byte)pad)) {
                IsCorrupt = true;
                return;
            }

            Length = _CipherLength - pad;
        }

        private byte[] DecryptBlocks(long firstBlock, int blockCount) {
            byte[] iv = _IV;
            if(firstBlock > 0) {
                iv = new byte[BlockSize];
                ReadExactly(iv, _DataOffset + (firstBlock - 1) * BlockSize);
            }

            byte[] cipher = new byte[blockCount * BlockSize];
            ReadExactly(cipher, _DataOffset + firstBlock * BlockSize);

            return _Aes.DecryptCbc(cipher, iv, PaddingMode.None);
        }

        private void ReadExactly(Span<byte> buffer, long offset) {
            while(buffer.Length > 0) {
                int read = RandomAccess.Read(_Handle, buffer, offset);
                if(read == 0) {
                    throw new EndOfStreamException("Media file ended unexpectedly");
                }

                buffer = buffer[read..];
                offset += read;
            }
        }

        public override int Read(Span<byte> buffer) {
            if(IsCorrupt) {
                throw new InvalidDataException("Media file is corrupt");
            }

            int count = (int)Math.Min(Math.Min(buffer.Length, MaxChunk), Length - _Position);
            if(count <= 0) {
                return 0;
            }

            long firstBlock = _Position / BlockSize;
            long lastBlock = (_Position + count - 1) / BlockSize;
            byte[] plain = DecryptBlocks(firstBlock, (int)(lastBlock - firstBlock + 1));

            plain.AsSpan((int)(_Position % BlockSize), count).CopyTo(buffer);
            _Position += count;

            return count;
        }

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(Read(buffer.Span));
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) {
            return ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
        }

        public override long Seek(long offset, SeekOrigin origin) {
            long position = origin switch {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => _Position + offset,
                SeekOrigin.End => Length + offset,
                _ => throw new ArgumentOutOfRangeException(nameof(origin))
            };

            ArgumentOutOfRangeException.ThrowIfNegative(position);
            return _Position = position;
        }

        public override long Position {
            get => _Position;
            set => Seek(value, SeekOrigin.Begin);
        }

        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;

        public override void Flush() { }
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing) {
            if(disposing) {
                _Aes.Dispose();
                _Handle.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
