using Bunny.Shared.Extensions;
using Bunny.Shared.Requests;
using BunnySrv.Controllers;
using BunnySrv.Factories;
using BunnySrv.Models;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Bunny.Tests;

public class ModelTests {
    static ModelTests() {
        // Password hashing reads the server keys; give the cached key config test keys
        BunnyKeyConfig keys = BunnyKeyConfig.Load();
        if(keys.PublicPasswordOffset.Length != 32) {
            keys.PublicPasswordKey = RandomNumberGenerator.GetBytes(32);
            keys.PublicPasswordOffset = RandomNumberGenerator.GetBytes(32);
        }
    }

    [Fact]
    public void LicenseExpiry() {
        Assert.False(new BunnyLicense { ExpireTime = null }.IsExpired);
        Assert.False(new BunnyLicense { ExpireTime = DateTime.Now.AddDays(1) }.IsExpired);
        Assert.True(new BunnyLicense { ExpireTime = DateTime.Now.AddDays(-1) }.IsExpired);
        Assert.True(new BunnyLicense { ExpireTime = DateTime.Now.AddDays(1) }.TimeTillExpired > TimeSpan.Zero);
    }

    [Fact]
    public void Pbkdf2Password() {
        BunnyUser user = new();
        Assert.True(user.TrySetPlainPassword("correct horse"));

        Assert.False(user.NeedsRehash);
        Assert.True(user.ComparePlainPassword("correct horse"));
        Assert.False(user.ComparePlainPassword("correct horsE"));
    }

    [Fact]
    public void LegacyPasswordStillVerifies() {
        // The scheme used before PBKDF2: AES(passwordKey, salt) over SHA-256(password) XOR offset
        BunnyKeyConfig keys = BunnyKeyConfig.Load();
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] peppered = SHA256.HashData(Encoding.UTF8.GetBytes("old password"));
        for(int i = 0; i < peppered.Length; i++) {
            peppered[i] ^= keys.PublicPasswordOffset[i];
        }

        using Aes aes = Aes.Create();
        aes.Key = keys.PublicPasswordKey;
        BunnyUser user = new() {
            PasswordHash = aes.EncryptCbc(peppered, salt).ByteArrayToString(),
            PasswordSalt = salt.ByteArrayToString()
        };

        Assert.True(user.NeedsRehash);
        Assert.True(user.ComparePlainPassword("old password"));
        Assert.False(user.ComparePlainPassword("wrong"));
    }

    [Fact]
    public void RepublishKeepsAccessId() {
        PublishInfoContent publishInfo = new() { FileName = "a.mkv" };
        Assert.True(BunnyAccessDescriptorFactory.TryCreate(publishInfo, out BunnyAccessDescriptor descriptor, out _, inheritId: "0123456789abcdef0123456789abcdef"));
        Assert.Equal("0123456789abcdef0123456789abcdef", descriptor.AccessId);
    }

    [Fact]
    public void ProtectedPublishWithoutPasswordGivesReason() {
        PublishInfoContent publishInfo = new() { FileName = "a.mkv", IsPasswordProtected = true };
        Assert.False(BunnyAccessDescriptorFactory.TryCreate(publishInfo, out _, out string reason, inheritId: "x"));
        Assert.NotEmpty(reason);
    }

    [Theory]
    [InlineData("""{"fileName":"a","accessStartTime":"2030-01-02T00:00:00"}""")] // released WPF client
    [InlineData("""{"fileName":"a","accessEndTime":"2030-01-02T00:00:00"}""")]   // third-party tools
    public void PublishEndTimeIsReadFromBothNames(string json) {
        PublishInfoContent content = JsonSerializer.Deserialize<PublishInfoContent>(json)!;
        Assert.Equal(new DateTime(2030, 1, 2), content.AccessEndTime);
    }

    [Theory]
    [InlineData("user+tag@mail.online", true)]
    [InlineData("First.Last@sub.example.digital", true)]
    [InlineData("no-at-sign", false)]
    [InlineData("user@localhost", false)]
    [InlineData("Name <user@mail.com>", false)]
    public void EmailValidation(string email, bool valid) {
        Assert.Equal(valid, RegisterController.ValidateEmail(email));
    }

    [Theory]
    [InlineData("movie.mkv", true)]
    [InlineData("🐰 bunny.png", true)]
    [InlineData("dir/movie.mkv", false)]
    [InlineData("dir\\movie.mkv", false)]
    [InlineData("", false)]
    public void FileNameValidation(string name, bool valid) {
        Assert.Equal(valid, BunnyFile.ValidateFileName(name, out _));
        Assert.True(BunnyFile.ValidateFileName(new string('a', 255), out _));
        Assert.False(BunnyFile.ValidateFileName(new string('a', 256), out _));
    }
}
