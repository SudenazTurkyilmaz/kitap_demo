using MongoDB.Driver;
using KitapTakipBackend.Models;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;

public class MongoDbService
{
    private readonly IMongoCollection<Book> _books;
    private readonly IMongoCollection<User> _users;
    private readonly IMongoCollection<PurchaseRecord> _purchases;

    public MongoDbService(IConfiguration config)
    {
        var client = new MongoClient(config.GetSection("MongoDB")["ConnectionString"]);
        var database = client.GetDatabase(config.GetSection("MongoDB")["Database"]);

        _books = database.GetCollection<Book>("Books");
        _users = database.GetCollection<User>("Users");
        _purchases = database.GetCollection<PurchaseRecord>("Purchases");
    }

    // Kitap ekle
    public async Task AddBookAsync(Book book)
    {
        await _books.InsertOneAsync(book);
    }

    // Tüm kitapları getir
    public async Task<List<Book>> GetAllBooksAsync()
    {
        return await _books.Find(_ => true).ToListAsync();
    }

    // Id ile kitap getir
    public async Task<Book> GetBookByIdAsync(string id)
    {
        return await _books.Find(b => b.Id == id).FirstOrDefaultAsync();
    }

    // Kitap güncelle
    public async Task UpdateBookAsync(string id, Book updatedBook)
    {
        await _books.ReplaceOneAsync(b => b.Id == id, updatedBook);
    }

    // Kitap sil
    public async Task DeleteBookAsync(string id)
    {
        await _books.DeleteOneAsync(b => b.Id == id);
    }
    // Satın alma işlemi
    public async Task<(bool success, string message)> PurchaseBooksAsync(
        string userId,
        string userEmail,
        List<PurchaseItemRequest> items)
    {
        if (items.Count == 0)
            return (false, "Sepet boş.");

        var normalizedItems = items
            .Where(i => !string.IsNullOrWhiteSpace(i.BookId))
            .GroupBy(i => i.BookId)
            .Select(g => new PurchaseItemRequest
            {
                BookId = g.Key,
                Quantity = g.Sum(x => x.Quantity <= 0 ? 1 : x.Quantity)
            })
            .ToList();

        if (normalizedItems.Count == 0)
            return (false, "Geçersiz sepet.");

        var purchasedAt = DateTime.UtcNow;
        var purchaseRecords = new List<PurchaseRecord>();

        foreach (var item in normalizedItems)
        {
            var book = await GetBookByIdAsync(item.BookId);
            if (book == null)
                return (false, "Kitap bulunamadı.");

            if (book.Stock < item.Quantity)
                return (false, $"'{book.Title}' için stok yetersiz.");

            book.Stock -= item.Quantity;
            await UpdateBookAsync(book.Id!, book);

            purchaseRecords.Add(new PurchaseRecord
            {
                UserId = userId,
                UserEmail = userEmail,
                BookId = book.Id!,
                BookTitle = book.Title,
                Quantity = item.Quantity,
                UnitPrice = book.Price,
                TotalPrice = book.Price * item.Quantity,
                PurchasedAtUtc = purchasedAt
            });
        }

        if (purchaseRecords.Count > 0)
            await _purchases.InsertManyAsync(purchaseRecords);

        return (true, "Satın alma başarılı.");
    }
    // Kullanıcının aylık satış ve gelir istatistikleri
    public async Task<List<object>> GetMonthlyPurchaseStatsForUserAsync(string userId, int year)
    {
        var start = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddYears(1);

        var userPurchases = await _purchases
            .Find(p => p.UserId == userId && p.PurchasedAtUtc >= start && p.PurchasedAtUtc < end)
            .ToListAsync();

        var monthly = Enumerable.Range(1, 12)
            .Select(month =>
            {
                var monthItems = userPurchases.Where(p => p.PurchasedAtUtc.Month == month);
                return new
                {
                    month,
                    salesCount = monthItems.Sum(p => p.Quantity),
                    revenue = monthItems.Sum(p => p.TotalPrice)
                };
            })
            .Cast<object>()
            .ToList();

        return monthly;
    }

    // Admin için aylık satış ve gelir istatistikleri
    public async Task<List<object>> GetMonthlyPurchaseStatsAsync(int year)
    {
        var start = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddYears(1);

        var purchases = await _purchases
            .Find(p => p.PurchasedAtUtc >= start && p.PurchasedAtUtc < end)
            .ToListAsync();

        var monthly = Enumerable.Range(1, 12)
            .Select(month =>
            {
                var monthItems = purchases.Where(p => p.PurchasedAtUtc.Month == month);
                return new
                {
                    month,
                    salesCount = monthItems.Sum(p => p.Quantity),
                    revenue = monthItems.Sum(p => p.TotalPrice)
                };
            })
            .Cast<object>()
            .ToList();

        return monthly;
    }
    // Hatalı kitap ve yazar isimleri
    private static readonly HashSet<string> InvalidKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "test", "test1", "test2", "test3", "deneme", "abc", "qwe", "xxx","demo","deneme1","deneme2","deneme3"
    };
    // Hatalı kitap ve yazar isimleri kontrolü
    private static bool LooksMeaninglessName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return true;

        var normalized = Regex.Replace(value.Trim().ToLowerInvariant(), @"\s+", "");

        if (InvalidKeywords.Contains(normalized))
            return true;

        // Çok kısa veya tek karakter tekrarı olan adları saçma kabul et.
        if (normalized.Length <= 2)
            return true;
        if (Regex.IsMatch(normalized, @"^(.)\1{2,}$"))
            return true;

        return false;
    }
    // Hatalı kitap ve yazar isimleri kontrolü
    private static bool HasInvalidBookOrAuthorNaming(Book book)
    {
        return LooksMeaninglessName(book.Title)
            || LooksMeaninglessName(book.Author)
            || book.Price == 0
            || book.Stock == 0;
    }
    // Hatalı kitap ve yazar isimleri temizleme ve demo kitapları ekleme
    public async Task<(int removedInvalidCount, int addedMissingDemoCount)> QualityResetAsync()
    {
        var allBooks = await GetAllBooksAsync();
        var invalidIds = allBooks
            .Where(HasInvalidBookOrAuthorNaming)
            .Select(b => b.Id)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .ToList();

        if (invalidIds.Count > 0)
        {
            await _books.DeleteManyAsync(b => invalidIds.Contains(b.Id));
        }

        var demoBooks = new List<Book>
        {
            new() { Title = "Sefiller", Author = "Victor Hugo", Category = "Roman", Price = 220, Stock = 10, CoverImage = "https://covers.openlibrary.org/b/id/7222246-M.jpg" },
            new() { Title = "Saatleri Ayarlama Enstitüsü", Author = "Ahmet Hamdi Tanpınar", Category = "Roman", Price = 185, Stock = 12, CoverImage = "https://covers.openlibrary.org/b/isbn/9754702220-M.jpg" },
            new() { Title = "Benim Adım Kırmızı", Author = "Orhan Pamuk", Category = "Roman", Price = 210, Stock = 8, CoverImage = "https://covers.openlibrary.org/b/isbn/9754707117-M.jpg" },
            new() { Title = "Kürk Mantolu Madonna", Author = "Sabahattin Ali", Category = "Roman", Price = 145, Stock = 15, CoverImage = "https://covers.openlibrary.org/b/isbn/9753638022-M.jpg" },
            new() { Title = "Tutunamayanlar", Author = "Oğuz Atay", Category = "Roman", Price = 275, Stock = 6, CoverImage = "https://covers.openlibrary.org/b/isbn/9754700112-M.jpg" }
        };

        var remainingBooks = await GetAllBooksAsync();
        var existingSignatures = remainingBooks
            .Select(b => $"{b.Title?.Trim().ToLowerInvariant()}|{b.Author?.Trim().ToLowerInvariant()}")
            .ToHashSet();

        var missingDemoBooks = demoBooks
            .Where(b => !existingSignatures.Contains($"{b.Title.Trim().ToLowerInvariant()}|{b.Author.Trim().ToLowerInvariant()}"))
            .ToList();

        if (missingDemoBooks.Count > 0)
        {
            await _books.InsertManyAsync(missingDemoBooks);
        }

        return (invalidIds.Count, missingDemoBooks.Count);
    }

    // Kullanıcı ekle
    public async Task AddUserAsync(User user)
    {
        await _users.InsertOneAsync(user);
    }

    // E-posta ile kullanıcı getir
    public async Task<User?> GetUserByEmailAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var normalizedEmail = Regex.Escape(email.Trim());
        var filter = Builders<User>.Filter.Regex(
            u => u.Email,
            new MongoDB.Bson.BsonRegularExpression($"^{normalizedEmail}$", "i"));

        return await _users.Find(filter).FirstOrDefaultAsync();
    }

    public async Task<User?> GetUserByUsernameAsync(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return null;

        var normalizedUsername = Regex.Escape(username.Trim());
        var filter = Builders<User>.Filter.Regex(
            u => u.Username,
            new MongoDB.Bson.BsonRegularExpression($"^{normalizedUsername}$", "i"));

        return await _users.Find(filter).FirstOrDefaultAsync();
    }

    public async Task UpdateUserPasswordHashAsync(string userId, string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(newPasswordHash))
            return;

        var update = Builders<User>.Update.Set(u => u.PasswordHash, newPasswordHash);
        await _users.UpdateOneAsync(u => u.Id == userId, update);
    }
}