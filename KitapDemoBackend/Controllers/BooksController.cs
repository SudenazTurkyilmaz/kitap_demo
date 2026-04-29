using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using KitapTakipBackend.Models;
using System.Security.Claims;

// JWT ile koruma için Authorize attribute'u eklendi
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BooksController : ControllerBase
{
    private readonly MongoDbService _service;

    // Dependency Injection ile servis alınır
    public BooksController(MongoDbService service)
    {
        _service = service;
    }

    // Tüm kitapları getir
    [HttpGet]
    public async Task<IActionResult> GetBooks()
    {
        var books = await _service.GetAllBooksAsync();
        return Ok(books);
    }

    // Id ile kitap getir
    [HttpGet("{id}")]
    public async Task<IActionResult> GetBook(string id)
    {
        var book = await _service.GetBookByIdAsync(id);
        if (book == null)
            return NotFound();
        return Ok(book);
    }

    // Yeni kitap ekle
    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> AddBook([FromBody] Book book)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        await _service.AddBookAsync(book);
        return CreatedAtAction(nameof(GetBook), new { id = book.Id }, book);
    }

    // Kitap güncelle
    [HttpPut("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> UpdateBook(string id, [FromBody] Book updatedBook)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        var book = await _service.GetBookByIdAsync(id);
        if (book == null)
            return NotFound();
        updatedBook.Id = id;
        await _service.UpdateBookAsync(id, updatedBook);
        return Ok(updatedBook); // Güncellenen kitabı JSON olarak döndür!
    }

    // Kitap sil
    [HttpDelete("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> DeleteBook(string id)
    {
        var book = await _service.GetBookByIdAsync(id);
        if (book == null)
            return NotFound();
        await _service.DeleteBookAsync(id); 
        return NoContent(); //sunucu işlem başarılıysa ama istemciye herhangi bir içerik göndermeyecekse kullanılır
    }

    [HttpPost("purchase")]
    public async Task<IActionResult> PurchaseBooks([FromBody] PurchaseRequest request)
    {
        if (!ModelState.IsValid || request.Items.Count == 0)
            return BadRequest(new { message = "Geçerli satın alma isteği gönderin." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var userEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var result = await _service.PurchaseBooksAsync(userId, userEmail, request.Items);
        if (!result.success)
            return BadRequest(new { message = result.message });

        return Ok(new { message = result.message });
    }

    [HttpGet("my-stats")]
    public async Task<IActionResult> GetMyStats([FromQuery] int? year)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var requestedYear = year ?? DateTime.UtcNow.Year;
        var monthlyStats = await _service.GetMonthlyPurchaseStatsForUserAsync(userId, requestedYear);
        return Ok(new { year = requestedYear, monthlyStats });
    }

    [HttpGet("admin-stats")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> GetAdminStats([FromQuery] int? year)
    {
        var requestedYear = year ?? DateTime.UtcNow.Year;
        var monthlyStats = await _service.GetMonthlyPurchaseStatsAsync(requestedYear);
        return Ok(new { year = requestedYear, monthlyStats });
    }
}