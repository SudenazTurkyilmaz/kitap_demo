using Microsoft.AspNetCore.Mvc;
using KitapTakipBackend.Models;
using KitapTakipBackend.Services;


[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly MongoDbService _service;
    private readonly IJwtService _jwtService; // JWT token üretimi için servis
     
     // Dependency Injection ile servisler alınır
    public UsersController(MongoDbService service, IJwtService jwtService)
    {
        _service = service;
        _jwtService = jwtService;
    }
    
// Kullanıcı kaydı
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] User user)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        user.Email = user.Email.Trim().ToLowerInvariant();
        user.Username = string.IsNullOrWhiteSpace(user.Username)
            ? user.Email
            : user.Username.Trim();

        var existingUser = await _service.GetUserByEmailAsync(user.Email);
        if (existingUser != null)
            return BadRequest(new { message = "Bu e-posta ile kayıtlı kullanıcı var." });

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(user.Password); // Şifreyi hashle
        await _service.AddUserAsync(user);
        return Ok(new { message = "Kayıt başarılı." });
    }

// Kullanıcı girişi
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest loginUser)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var loginIdentifier = loginUser.Email?.Trim();
        if (string.IsNullOrWhiteSpace(loginIdentifier) || string.IsNullOrWhiteSpace(loginUser.Password))
            return BadRequest(new { message = "E-posta/kullanıcı adı ve şifre zorunludur." });

        var user = await _service.GetUserByEmailAsync(loginIdentifier)
                   ?? await _service.GetUserByUsernameAsync(loginIdentifier);

        if (user == null)
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });

        var passwordValid = BCrypt.Net.BCrypt.Verify(loginUser.Password, user.PasswordHash);

        // Eski verilerde hash yerine düz şifre tutulduysa ilk girişte düzelt.
        if (!passwordValid && string.Equals(user.PasswordHash, loginUser.Password, StringComparison.Ordinal))
        {
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(loginUser.Password);
            if (!string.IsNullOrWhiteSpace(user.Id))
            {
                await _service.UpdateUserPasswordHashAsync(user.Id, user.PasswordHash);
            }
            passwordValid = true;
        }

        if (!passwordValid)
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });

        var token = _jwtService.GenerateToken(user);
        return Ok(new { token });
    }
}