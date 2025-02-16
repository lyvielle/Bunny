using BunnySrv.Models;

namespace BunnySrv {
    public class Program {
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
    }
}