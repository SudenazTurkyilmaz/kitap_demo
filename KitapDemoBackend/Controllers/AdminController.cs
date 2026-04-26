using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AdminController : ControllerBase
{
    private readonly MongoDbService _service;

    public AdminController(MongoDbService service)
    {
        _service = service;
    }

    [HttpPost("reset-demo")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> ResetDemo()
    {
        var result = await _service.QualityResetAsync();

        return Ok(new
        {
            message = "Veri kalite kontrol tamamlandı. Sadece hatalı kitaplar temizlendi.",
            removedInvalidBooks = result.removedInvalidCount,
            addedMissingDemoBooks = result.addedMissingDemoCount
        });
    }
}