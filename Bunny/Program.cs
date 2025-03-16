using Bunny.Shared.Extensions;
using BunnySrv.Extensions;
using BunnySrv.Factories;
using BunnySrv.Models;
using NReco.Logging.File;
using System.Diagnostics;
using System.Security.Cryptography;

namespace BunnySrv {
    public class Program {
        public static string OnceAdminAccountToken { get; set; } = string.Empty;

        public static void Main(string[] args) {
            var builder = WebApplication.CreateBuilder(args);

            // Setup certificate for SSL
            if(!builder.Environment.IsDevelopment()) {
                builder.WebHost.ConfigureKestrel(kestrelOptions => {
                    string certPath = builder.Configuration.Get<string?>("Cert:Path") ?? throw new Exception("Missing cert path");
                    string? certPassword = builder.Configuration.Get<string?>("Cert:Password");

                    kestrelOptions.ListenAnyIP(443, listenOptions => listenOptions.UseHttps(certPath, certPassword));
                });
            }

            builder.Services.AddControllers();
            builder.Services.AddRazorPages();
            builder.Services.AddSingleton(_ => new SecureSessionController());
            builder.Services.AddLogging(static loggingBuilder => {
                loggingBuilder.AddFile("bunnysrv_{0:yyyy}-{0:MM}-{0:dd}.log", static fileLoggerOpts => {
                    fileLoggerOpts.FormatLogFileName = static fName => {
                        return string.Format(fName, DateTime.UtcNow);
                    };
                });
            });

            InitializeApplication(builder);

            var app = builder.Build();

            // Enable HTTPS redirection for SSL
            if(!app.Environment.IsDevelopment()) {
                app.UseHttpsRedirection();
            }

            app.UseAuthorization();
            app.UseStaticFiles();
            app.UseAntiforgery();

            app.UseRouting();
            app.MapRazorPages();
            app.MapControllers();
            app.Run();
        }

        private static void InitializeApplication(WebApplicationBuilder builder) {
            AppConfig.CurrentDomain = builder.Configuration.Get<string?>("Domains:CurrentDomain") ?? throw new Exception("No current domain supplied in configuration file");
            AppConfig.TrustedDomains = builder.Configuration.Get<string[]?>("Domains:TrustedDomains") ?? throw new Exception("No trusted domains supplied in configuration file");

            CreateAdminOnceFile();
            CreateKeyFile();
        }

        private static void CreateAdminOnceFile() {
            if(BunnyLicenseConfig.Load().Licenses.Count == 0) {
                OnceAdminAccountToken = Random.Shared.GetBytes(32).ByteArrayToString();

                string filePath = Path.Combine(AppConfig.AdminOnceBasePath, "admin-once.txt");
                File.WriteAllText(filePath, $"https://{AppConfig.CurrentDomain}/admin/once/{OnceAdminAccountToken}");
            }
        }

        private static void CreateKeyFile() {
            BunnyKeyConfig keyConfig = BunnyKeyConfig.Load();
            if(!keyConfig.IsValid) {
                using Aes aes = AesFactory.Create(AppConfig.ConfigKey, AppConfig.ConfigIV);
                
                keyConfig.FileKey = Random.Shared.GetBytes(32);
                keyConfig.FileIV = Random.Shared.GetBytes(16);
                keyConfig.PublicPasswordKey = Random.Shared.GetBytes(32);
                keyConfig.PublicPasswordOffset = Random.Shared.GetBytes(32);

                keyConfig.Save();
            }
        }
    }
}