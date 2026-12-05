using BunnySrv.Models;
using System.Reflection;
using System.Security.Cryptography;

namespace Bunny.Tests;

public class TestConfig : IConfig {
    public List<string> Items { get; set; } = [];
    public void TryCleanConfig() { }
    public void Save() { }
}

public class ConfigLoaderTests : IDisposable {
    private readonly string _Dir = Directory.CreateTempSubdirectory("bunny-cfg-").FullName;
    private readonly byte[] _Key = RandomNumberGenerator.GetBytes(32);
    private readonly byte[] _IV = RandomNumberGenerator.GetBytes(16);

    public ConfigLoaderTests() => ResetCache();

    public void Dispose() {
        ResetCache();
        Directory.Delete(_Dir, recursive: true);
    }

    // The loader caches one instance per config type; tests need a fresh load from disk
    private static void ResetCache() {
        typeof(ConfigLoader<TestConfig>).GetField("_Instance", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, null);
    }

    private ConfigLoader<TestConfig> CreateLoader() => new("test.cfg", _Dir) { IsEncrypted = true, EncryptionKey = _Key, EncryptionIV = _IV };

    private void SaveItems(params string[] items) {
        ConfigLoader<TestConfig> loader = CreateLoader();
        loader.LoadConfig().Items = [.. items];
        loader.SaveConfig();
    }

    [Fact]
    public void SaveIsReadBackAndLeavesNoTempFile() {
        SaveItems("a", "b");
        ResetCache();

        Assert.Equal(["a", "b"], CreateLoader().LoadConfig().Items);
        Assert.False(File.Exists(Path.Combine(_Dir, "test.cfg.tmp")));
    }

    [Fact]
    public void TruncatedConfigFallsBackToBackup() {
        SaveItems("first");
        SaveItems("second");

        string path = Path.Combine(_Dir, "test.cfg");
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..5]);
        ResetCache();

        Assert.Equal(["first"], CreateLoader().LoadConfig().Items);
    }

    [Fact]
    public void UnreadableConfigThrowsInsteadOfReturningEmpty() {
        SaveItems("first");
        SaveItems("second");

        File.WriteAllBytes(Path.Combine(_Dir, "test.cfg"), [1, 2, 3]);
        File.WriteAllBytes(Path.Combine(_Dir, "test.cfg.bak"), [4, 5, 6]);
        ResetCache();

        Assert.Throws<InvalidDataException>(() => CreateLoader().LoadConfig());
    }

    [Fact]
    public void MissingConfigIsEmpty() {
        Assert.Empty(CreateLoader().LoadConfig().Items);
    }
}
