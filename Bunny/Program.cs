using Bunny.Shared.Extensions;
using BunnySrv.Extensions;
using BunnySrv.Models;
using BunnySrv.Utility;
using NReco.Logging.File;
using System.Security.Cryptography;
using System.Text;

namespace BunnySrv {
    public class Program {
        public static string OnceAdminAccountToken { get; set; } = string.Empty;

        public static void Main(string[] args) {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            builder.Services.AddRazorPages();
            builder.Services.AddSingleton(_ => new SecureSessionController());

            MediaFileResolver.EnsurePathExists(AppConfig.LogBasePath);
            builder.Services.AddLogging(loggingBuilder => {
                loggingBuilder.AddFile(builder.Configuration.GetSection("Logging"), static fileLoggerOpts => {
                    fileLoggerOpts.FormatLogFileName = static fName => string.Format(fName, DateTime.UtcNow);
                });
            });

            // Accept UTF-8 file names in request headers (e.g. File-Name) instead of rejecting them
            builder.WebHost.ConfigureKestrel(kestrelOptions => kestrelOptions.RequestHeaderEncodingSelector = static _ => Encoding.UTF8);

            InitializeApplication(builder);

            if(!builder.Environment.IsDevelopment() && AppConfig.UseCert) {
                builder.WebHost.ConfigureKestrel(kestrelOptions => {
                    string certPath = builder.Configuration.Get<string?>("Cert:Path") ?? throw new Exception("Missing cert path");
                    string? certPassword = builder.Configuration.Get<string?>("Cert:Password");

                    kestrelOptions.ListenAnyIP(443, listenOptions => listenOptions.UseHttps(certPath, certPassword));
                });
            }

            var app = builder.Build();

            // Enable HTTPS redirection for SSL
            if(!app.Environment.IsDevelopment() && AppConfig.UseHttps) {
                app.UseHttpsRedirection();
            }

            app.UseAuthorization();
            app.UseWhen(context => !context.Request.Path.StartsWithSegments("/.well-known"), appBuilder => appBuilder.UseStaticFiles());
            app.UseAntiforgery();

            app.UseRouting();
            app.MapGet("/admin", () => Results.Redirect("/admin/dashboard"));
            app.MapRazorPages();
            app.MapControllers();
            app.Run();
        }

        private static void InitializeApplication(WebApplicationBuilder builder) {
            AppConfig.CurrentDomain = builder.Configuration.Get<string?>("Domains:CurrentDomain") ?? throw new Exception("No current domain supplied in configuration file");
            AppConfig.TrustedDomains = builder.Configuration.Get<string[]?>("Domains:TrustedDomains") ?? throw new Exception("No trusted domains supplied in configuration file");
            AppConfig.UseHttps = builder.Configuration.Get<bool?>("UseHttps") ?? throw new Exception("Missing UseHttps specification");
            AppConfig.UseCert = builder.Configuration.Get<bool?>("UseCert") ?? throw new Exception("Missing UseCert specification");

            CreateKeyFile();

            // Load every config now, so an unreadable config stops the start instead of failing requests later
            BunnyConfig.Load();
            BunnyUserConfig.Load();

            CreateAdminOnceFile();
            CleanTmpFolder();
        }

        private static void CreateAdminOnceFile() {
            if(BunnyLicenseConfig.Load().Licenses.Count == 0) {
                OnceAdminAccountToken = RandomNumberGenerator.GetBytes(32).ByteArrayToString();

                string filePath = Path.Combine(AppConfig.AdminOnceBasePath, "admin-once.txt");
                File.WriteAllText(filePath, $"{(AppConfig.UseHttps ? "https" : "http")}://{AppConfig.CurrentDomain}/admin/once/{OnceAdminAccountToken}");
            }
        }

        private static void CreateKeyFile() {
            BunnyKeyConfig keyConfig = BunnyKeyConfig.Load();
            if(keyConfig.IsValid) {
                return;
            }

            // Only fill in missing keys: replacing an existing key would make its data unreadable
            if(keyConfig.FileKey.Length != 32) keyConfig.FileKey = RandomNumberGenerator.GetBytes(32);
            if(keyConfig.FileIV.Length != 16) keyConfig.FileIV = RandomNumberGenerator.GetBytes(16);
            if(keyConfig.PublicPasswordKey.Length != 32) keyConfig.PublicPasswordKey = RandomNumberGenerator.GetBytes(32);
            if(keyConfig.PublicPasswordOffset.Length != 32) keyConfig.PublicPasswordOffset = RandomNumberGenerator.GetBytes(32);
            if(keyConfig.MediaKey.Length != 32) keyConfig.MediaKey = RandomNumberGenerator.GetBytes(32);

            keyConfig.Save();
        }

        private static void CleanTmpFolder() {
            // Only in-flight uploads live here, and none can be in flight before the server starts
            MediaFileResolver.EnsurePathExists(AppConfig.TmpBasePath);
            foreach(string tmpFile in Directory.GetFiles(AppConfig.TmpBasePath)) {
                File.Delete(tmpFile);
            }
        }
    }
}
