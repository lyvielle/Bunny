using BunnySrv.Extensions;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PingController(SecureSessionController sessionController) : ControllerBase {
        private readonly SecureSessionController _SessionController = sessionController;

        [HttpGet]
        public ActionResult Get() {
            if(Request.ValidateDesktopAuthorizationToken(_SessionController, out _)) {
                return Ok();
            } else {
                return StatusCode(StatusCodes.Status403Forbidden);
            }
        }
    }
}
