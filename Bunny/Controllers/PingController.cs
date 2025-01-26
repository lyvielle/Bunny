using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class PingController() : ControllerBase {
        [HttpGet]
        public ActionResult Get([FromHeader(Name = "Auth-Token")] string authToken) {
            if(authToken == Constants.UserKey) {
                return Ok();
            } else {
                return StatusCode(StatusCodes.Status403Forbidden);
            }
        }
    }
}
