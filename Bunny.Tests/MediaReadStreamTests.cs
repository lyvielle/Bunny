using BunnySrv.Utility;
using System.Security.Cryptography;

namespace Bunny.Tests;

public class MediaReadStreamTests : IDisposable {
    private readonly string _Dir = Directory.CreateTempSubdirectory("bunny-media-").FullName;
    private readonly byte[] _Key = RandomNumberGenerator.GetBytes(32);
    private readonly byte[] _FixedIV = RandomNumberGenerator.GetBytes(16);

    public void Dispose() => Directory.Delete(_Dir, recursive: true);

    /// <summary>Writes a file the way the server does: legacy = fixed IV without header, v1 = random IV header.</summary>
    private string WriteEncrypted(byte[] plain, bool legacy) {
        using Aes aes = Aes.Create();
        aes.Key = _Key;
        byte[] iv = legacy ? _FixedIV : RandomNumberGenerator.GetBytes(16);
        byte[] cipher = aes.EncryptCbc(plain, iv);

        string path = Path.Combine(_Dir, Guid.NewGuid().ToString("N"));
        File.WriteAllBytes(path, legacy ? cipher : [.. iv, .. cipher]);
        return path;
    }

    private MediaReadStream Open(string path, bool legacy) => MediaReadStream.Open(path, _Key, legacy ? _FixedIV : null);

    public static TheoryData<int, bool> Sizes() {
        TheoryData<int, bool> data = [];
        foreach(int size in new[] { 0, 1, 15, 16, 17, 31, 32, 1000, 70_001, 2 * 1024 * 1024 + 5 }) {
            data.Add(size, true);
            data.Add(size, false);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void ReadsWholeFileAndExactLength(int size, bool legacy) {
        byte[] plain = RandomNumberGenerator.GetBytes(size);
        using MediaReadStream stream = Open(WriteEncrypted(plain, legacy), legacy);

        Assert.False(stream.IsCorrupt);
        Assert.Equal(size, stream.Length);

        using MemoryStream copy = new();
        stream.CopyTo(copy);
        Assert.Equal(plain, copy.ToArray());
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void RandomRangesMatchPlaintext(int size, bool legacy) {
        if(size == 0) {
            return;
        }

        byte[] plain = RandomNumberGenerator.GetBytes(size);
        using MediaReadStream stream = Open(WriteEncrypted(plain, legacy), legacy);
        Random random = new(size);

        // Fixed edge cases plus random ranges across block borders
        List<(int Start, int Count)> ranges = [(0, 1), (size - 1, 1), (Math.Max(0, size - 500), Math.Min(500, size)), (size / 2, size - size / 2)];
        for(int i = 0; i < 50; i++) {
            int start = random.Next(size);
            ranges.Add((start, random.Next(1, size - start + 1)));
        }

        foreach((int start, int count) in ranges) {
            stream.Position = start;
            byte[] buffer = new byte[count];
            stream.ReadExactly(buffer);
            Assert.Equal(plain.AsSpan(start, count).ToArray(), buffer);
        }

        stream.Seek(0, SeekOrigin.End);
        Assert.Equal(0, stream.Read(new byte[10]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TruncatedUploadIsDetected(bool legacy) {
        byte[] plain = RandomNumberGenerator.GetBytes(100_000);
        string path = WriteEncrypted(plain, legacy);

        // An interrupted upload ends on a block border, like the broken files on the live server
        byte[] data = File.ReadAllBytes(path);
        File.WriteAllBytes(path, data[..(data.Length / 2 / 16 * 16)]);

        using MediaReadStream stream = Open(path, legacy);
        Assert.True(stream.IsCorrupt || stream.Length < plain.Length);
    }

    [Fact]
    public void NonBlockAlignedFileIsCorrupt() {
        string path = WriteEncrypted(RandomNumberGenerator.GetBytes(1000), legacy: true);
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..1001]);

        using MediaReadStream stream = Open(path, legacy: true);
        Assert.True(stream.IsCorrupt);
        Assert.Throws<InvalidDataException>(() => stream.Read(new byte[10]));
    }
}
