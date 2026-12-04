using FridgeDisplay.Models;
using FridgeDisplay.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FridgeDisplay.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LoginController : ControllerBase
    {
        private readonly LoginService _loginService;
        private readonly AdminTokenService _tokens;

        public LoginController(LoginService loginService, AdminTokenService tokens)
        {
            _loginService = loginService;
            _tokens = tokens;
        }

        [HttpPost("login")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            Admin? admin = _loginService.Login(request.UserName, request.Password);

            if (admin == null)
            {
                return Unauthorized("Forkert brugernavn eller adgangskode");
            }

            return Ok(new { access_token = _tokens.CreateToken(admin) }); 
        }

        [HttpPut("password")]
        [Authorize(Roles = "Admin", AuthenticationSchemes = "AdminBearer")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public IActionResult ChangePassword([FromBody] ChangePasswordRequest request)
        {
            if (request.NewPassword.Length < 8)
            {
                return BadRequest("Den nye adgangskode skal være mindst 8 tegn");
            }

            bool changed = _loginService.ChangePassword(request.UserName, request.OldPassword, request.NewPassword);

            if (!changed)
            {
                return Unauthorized("Forkert brugernavn eller adgangskode");
            }

            return NoContent();
        }
    }
}