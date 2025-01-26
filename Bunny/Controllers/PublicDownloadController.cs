using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("file")]
    public class PublicDownloadController(ILogger<PublicDownloadController> logger) : ControllerBase {
        private readonly ILogger<PublicDownloadController> _Logger = logger;

        public string GetIpAddress() {
            string ipAddress = string.Empty;
            if(Request.Headers.TryGetValue("X-Real-IP", out var values) && values.Count > 0) {
                ipAddress = values[0] ?? string.Empty;
            }

            if(!string.IsNullOrEmpty(ipAddress)) {
                return ipAddress;
            }

            if(Request.Headers.TryGetValue("X-Forwarded-For", out values) && values.Count > 0) {
                ipAddress = values[0] ?? string.Empty;
            }

            if(!string.IsNullOrEmpty(ipAddress)) {
                string[] parts = ipAddress.Split(',');
                if(parts.Length > 0) {
                    ipAddress = parts[0];
                }

                return ipAddress;
            }

            return Request?.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? "User (IP N/A)";
        }

        protected const string Embed = """
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <!-- Primary Meta Tags -->
                <title>cutebunny - %fileName%</title>
                <meta name="title" content="cutebunny - %fileName%" />
                <meta name="description" content="This file has been published and is available for download." />
                <meta name="theme-color" content="#f2dafa">

                <!-- Open Graph / Facebook -->
                <meta property="og:type" content="website" />
                <meta property="og:url" content="https://cutebunny.de/" />
                <meta property="og:title" content="cutebunny - %fileName%" />
                <meta property="og:description" content="This file has been published and is available for download." />
                <meta property="og:image" content="/images/bunny-banner-slim.jpg" />

                <!-- Twitter -->
                <meta property="twitter:card" content="summary_large_image" />
                <meta property="twitter:url" content="https://cutebunny.de/" />
                <meta property="twitter:title" content="cutebunny - %fileName%" />
                <meta property="twitter:description" content="This file has been published and is available for download." />
                <meta property="twitter:image" content="/images/bunny-banner-slim.jpg" />
                <meta property="og:url" content="https://cutebunny.de/file/embed?id=%accessId%">

                <!-- Design -->
                <title>Cutebunny - %fileName%</title>
                <style>
                    body {
                        margin: 0;
                        padding: 0;
                        display: flex;
                        justify-content: center;
                        align-items: center;
                        height: 100vh;
                        background-color: #121212;
                        font-family: Arial, sans-serif;
                        color: #ffffff;
                    }

                    .container {
                        text-align: center;
                    }

                    .downloading-text {
                        font-size: 2rem;
                        font-weight: bold;
                        margin-top: 1rem;
                    }

                    .click-here {
                        margin-top: 1rem;
                        font-size: 1rem;
                        color: #b0b0b0;
                    }

                    .click-here a {
                        color: #ff5252;
                        text-decoration: none;
                    }

                    .click-here a:hover {
                        text-decoration: underline;
                    }

                    .gif-container {
                        width: 200px;
                        height: 200px;
                        display: flex;
                        justify-content: center;
                        align-items: center;
                        overflow: hidden;
                        margin: 0 auto;
                    }

                    .gif-container img {
                        width: 100%;
                        height: 100%;
                        object-fit: cover;
                    }
                </style>
            </head>
            <body>
                <div class="container">
                    <div class="gif-container">
                        <img src="/images/bunny-waiting.gif">
                    </div>
                    <div class="downloading-text">
                        Downloading %fileName%
                    </div>
                    <div class="click-here">
                        Download didn't start? <a href="https://cutebunny.de/file/download?id=%accessId%">Click here.</a>
                    </div>
                </div>
                <script>
                    // Automatically redirects to the file download URL
                    window.onload = function () {
                        window.location.assign("https://cutebunny.de/file/download?id=%accessId%");
                    };
                </script>
            </body>
            """;

        [HttpGet]
        public ActionResult GetEmbed([FromQuery(Name = "id")] string accessId) {
            try {
                BunnyConfig config = BunnyConfig.Load();
                BunnyAccessDescriptor? accessDescriptor = config.GetAccessDescriptorByAccessId(accessId);

                if(accessDescriptor == null) {
                    return BadRequest(new { Reason = "File not found" });
                }

                if(accessDescriptor.File == null) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    return BadRequest(new { Reason = "File not found" });
                }

                if(accessDescriptor.IsExpired) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    return BadRequest(new { Reason = "Public file link has expired" });
                }

                string embed = Embed
                    .Replace("%fileName%", accessDescriptor.FileName)
                    .Replace("%accessId%", accessDescriptor.AccessId);

                return new ContentResult() {
                    StatusCode = StatusCodes.Status200OK,
                    ContentType = "text/html",
                    Content = embed
                };
            } catch(Exception) { }

            return new EmptyResult();
        }

        [HttpGet("download")]
        public async Task<ActionResult> GetDownload([FromQuery(Name = "id")] string accessId) {
            try {

                BunnyConfig config = BunnyConfig.Load();
                BunnyAccessDescriptor? accessDescriptor = config.GetAccessDescriptorByAccessId(accessId);

                if(accessDescriptor == null) {
                    return BadRequest(new { Reason = "File not found" });
                }

                if(accessDescriptor.File == null) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    return BadRequest(new { Reason = "File not found" });
                }

                if(accessDescriptor.IsExpired) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    return BadRequest(new { Reason = "Public file link has expired" });
                }

                using MediaFileResolver mediaResolver = new();
                string filePath = Path.Combine(Constants.MediaBasePath, mediaResolver.GetEncryptedFileName(accessDescriptor.FileName));

                if(!System.IO.File.Exists(filePath)) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    return BadRequest(new { Reason = "File not found" });
                }

                _Logger.Log(LogLevel.Information, "{ipAddress} is downloading {fileName} from public link", GetIpAddress(), accessDescriptor.FileName);

                using FileStream baseReadStream = System.IO.File.OpenRead(filePath);

                using Aes aes = Aes.Create();
                aes.Key = Constants.FileKey;
                aes.IV = Constants.FileIV;

                using ICryptoTransform decryptor = aes.CreateDecryptor();
                using CryptoStream readStream = new(baseReadStream, decryptor, CryptoStreamMode.Read);

                Response.StatusCode = StatusCodes.Status200OK;
                Response.ContentType = "application/octet-stream";
                Response.Headers.TryAdd("Content-Disposition", $"attachment; filename={accessDescriptor.FileName}");
                Response.Headers.TryAdd("File-Size", accessDescriptor.File.FileSize.ToString());
                Response.Headers.TryAdd("File-Name", accessDescriptor.File.FileName);

                await readStream.CopyToAsync(Response.Body);
                await Response.CompleteAsync();

                return new EmptyResult();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to download file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}