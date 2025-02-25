using Bunny.Shared.Extensions;
using BunnySrv.Models;
using NReco.Logging.File;

namespace BunnySrv {
    public class Program {
        public static string OnceAdminAccountToken { get; set; } = string.Empty;

        public static void Main(string[] args) {
            var builder = WebApplication.CreateBuilder(args);

            // Setup certificate for SSL
            if(!builder.Environment.IsDevelopment()) {
                builder.WebHost.ConfigureKestrel(kestrelOptions => {
                    kestrelOptions.ListenAnyIP(443, listenOptions => listenOptions.UseHttps("./cert.pfx", "bunbun"));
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

            CreateAdminOnceFile();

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

        private static void CreateAdminOnceFile() {
            BunnyLicenseConfig licenseConfig = BunnyLicenseConfig.Load();
            if(licenseConfig.Licenses.Count == 0) {
                byte[] tokenBytes = new byte[32];
                Random.Shared.NextBytes(tokenBytes);

                OnceAdminAccountToken = tokenBytes.ByteArrayToString();

                string filePath = Path.Combine(Constants.AdminOnceBasePath, "admin-once.txt");
                File.WriteAllText(filePath, $"https://{Constants.CurrentDomain}/admin/once/{OnceAdminAccountToken}");
            }
        }
    }
}