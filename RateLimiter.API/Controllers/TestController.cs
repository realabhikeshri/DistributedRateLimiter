using Microsoft.AspNetCore.Mvc;

namespace RateLimiter.API.Controllers;

[ApiController]
[Route("api/test")]
public class TestController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok("Request successful");
    }
}