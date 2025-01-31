using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace BunnySrv.Controllers {
    //[ApiController]
    //[Route("/")]
    //public class BunnyController() : ControllerBase {
    //    public const string Version = "1.1.2";

    //    protected const string Body = """
    //        <!DOCTYPE html>
    //        <html lang="en">

    //        <head>
    //            <meta charset="UTF-8">
    //            <meta name="viewport" content="width=device-width, initial-scale=1.0">

    //            <!-- Primary Meta Tags -->
    //            <title>Cutebunny — BunnySRV %version%</title>
    //            <meta name="title" content="Cutebunny — BunnySRV %version%" />
    //            <meta name="description" content="API server for Bunny! app" />

    //            <!-- Open Graph / Facebook -->
    //            <meta property="og:type" content="website" />
    //            <meta property="og:url" content="https://%domain%/" />
    //            <meta property="og:title" content="Cutebunny — BunnySRV %version%" />
    //            <meta property="og:description" content="API server for Bunny! app" />
    //            <meta property="og:image" content="https://%domain%/images/bunny-sushi.jpg" />

    //            <!-- Twitter -->
    //            <meta property="twitter:card" content="summary_large_image" />
    //            <meta property="twitter:url" content="https://%domain%/" />
    //            <meta property="twitter:title" content="Cutebunny — BunnySRV %version%" />
    //            <meta property="twitter:description" content="API server for Bunny! app" />
    //            <meta property="twitter:image" content="https://%domain%/images/bunny-sushi.jpg" />

    //            <link rel="apple-touch-icon" sizes="180x180" href="/apple-touch-icon.png">
    //            <link rel="icon" type="image/png" sizes="32x32" href="/favicon-32x32.png">
    //            <link rel="icon" type="image/png" sizes="16x16" href="/favicon-16x16.png">
    //            <link rel="manifest" href="/site.webmanifest">

    //            <style>
    //                body {
    //                    margin: 0;
    //                    padding: 0;
    //                    display: flex;
    //                    justify-content: center;
    //                    align-items: center;
    //                    flex-direction: column;
    //                    height: 100vh;
    //                    background-color: #121212;
    //                    font-family: Arial, sans-serif;
    //                    color: #ffffff;
    //                }

    //                .container {
    //                    text-align: center;
    //                }

    //                .version-text {
    //                    font-size: 2rem;
    //                    font-weight: bold;
    //                    margin: 1rem 0;
    //                }

    //                .bunny-image {
    //                    width: 300px;
    //                    height: auto;
    //                    border-radius: 15px;
    //                    margin-bottom: 1rem;
    //                }

    //                .discord-link {
    //                    font-size: 1rem;
    //                    color: #b0b0b0;
    //                }

    //                .discord-link a {
    //                    color: #ff5252;
    //                    text-decoration: none;
    //                }

    //                .discord-link a:hover {
    //                    text-decoration: underline;
    //                }
    //            </style>
    //        </head>

    //        <body>
    //            <div class="container">
    //                <div class="version-text">
    //                    BunnySRV Version 1.1.2
    //                </div>
    //                <img class="bunny-image" src="/images/bunny-sushi.jpg"
    //                    alt="Cute Bunny">
    //                <div class="discord-link">
    //                    <a href="https://discordapp.com/users/646072533447213057">@discord (lunmooo)</a>
    //                </div>
    //            </div>
    //        </body>

    //        </html>
    //        """;

    //    [HttpGet]
    //    public async Task<ActionResult> Get() {
    //        Response.StatusCode = StatusCodes.Status200OK;
    //        Response.ContentType = "text/html";

    //        string embed = Body
    //            .Replace("%domain%", Request.GetDomain())
    //            .Replace("%verison%", Version);

    //        await Response.Body.WriteAsync(Encoding.UTF8.GetBytes(embed));
    //        await Response.CompleteAsync();

    //        return new EmptyResult();
    //    }
    //}
}