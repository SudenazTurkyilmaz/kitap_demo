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
        var user = await _service.GetUserByEmailAsync(loginUser.Email);
        if (user == null || !BCrypt.Net.BCrypt.Verify(loginUser.Password, user.PasswordHash))
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });

        var token = _jwtService.GenerateToken(user);
        return Ok(new { token });
    }
}