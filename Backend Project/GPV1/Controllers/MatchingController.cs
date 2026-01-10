using GPV1.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using GPV1.Services;



namespace GPV1.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MatchingController : ControllerBase
    {
        private readonly ItemMatchingRunner _runner;

        public MatchingController(ItemMatchingRunner runner)
        {
            _runner = runner;
        }

        [HttpPost("run")]
        public async Task<IActionResult> RunMatching()
        {
            await _runner.RunMatchingAsync();
            return Ok("Matching done.");
        }
    }


}
