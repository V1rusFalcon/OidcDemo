using Microsoft.AspNetCore.Mvc;
using OidcLogin.Services;

namespace OidcLogin.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OidcController : ControllerBase
    {
        private readonly IPkceService _pkceService;

        public OidcController(IPkceService pkceService)
        {
            _pkceService = pkceService;
        }

        [HttpGet("generate-pkce")]
        public IActionResult GeneratePkceParameters()
        {
            var pkceParams = _pkceService.GeneratePkceParameters();
            return Ok(pkceParams);
        }

        [HttpPost]
        public IActionResult VerifyLogin() { return Ok(); }

        [HttpPost("callback")]
        public async Task<IActionResult> Callback([FromBody] CallbackRequest request)
        {
            var result = await _pkceService.RequestTokenAsync(request.Code, request.State);

            if (!result.Success)
                return StatusCode(result.StatusCode, new { error = result.Error });

            return Content(result.TokenResponse!, "application/json");
        }
    }

    public class CallbackRequest
    {
        public required string Code { get; set; }
        public required string State { get; set; }
    }
}
