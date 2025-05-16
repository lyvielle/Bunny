using Bunny.Shared.Extensions;
using BunnySrv.Extensions;
using BunnySrv.Models;
using NReco.Logging.File;

namespace BunnySrv {
    public class Program {
        public static string OnceAdminAccountToken { get; set; } = string.Empty;

        public static void Main(string[] args) {
            var builder = WebApplication.CreateBuilder(args);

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
            app.MapRazorPages();
            app.MapControllers();
            app.Run();
        }

        private static void InitializeApplication(WebApplicationBuilder builder) {
            AppConfig.CurrentDomain = builder.Configuration.Get<string?>("Domains:CurrentDomain") ?? throw new Exception("No current domain supplied in configuration file");
            AppConfig.TrustedDomains = builder.Configuration.Get<string[]?>("Domains:TrustedDomains") ?? throw new Exception("No trusted domains supplied in configuration file");
            AppConfig.UseHttps = builder.Configuration.Get<bool?>("UseHttps") ?? throw new Exception("Missing UseHttps specification");
            AppConfig.UseCert = builder.Configuration.Get<bool?>("UseCert") ?? throw new Exception("Missing UseCert specification");

            CreateAdminOnceFile();
            CreateKeyFile();
        }

        private static void CreateAdminOnceFile() {
            if(BunnyLicenseConfig.Load().Licenses.Count == 0) {
                OnceAdminAccountToken = Random.Shared.GetBytes(32).ByteArrayToString();

                string filePath = Path.Combine(AppConfig.AdminOnceBasePath, "admin-once.txt");
                File.WriteAllText(filePath, $"{(AppConfig.UseHttps ? "https" : "http")}://{AppConfig.CurrentDomain}/admin/once/{OnceAdminAccountToken}");
            }
        }

        private static void CreateKeyFile() {
            BunnyKeyConfig keyConfig = BunnyKeyConfig.Load();
            if(!keyConfig.IsValid) {
                keyConfig.FileKey = Random.Shared.GetBytes(32);
                keyConfig.FileIV = Random.Shared.GetBytes(16);
                keyConfig.PublicPasswordKey = Random.Shared.GetBytes(32);
                keyConfig.PublicPasswordOffset = Random.Shared.GetBytes(32);

                keyConfig.Save();
            }
        }
    }
}