using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace KitapTakipBackend.Models
{
    [BsonIgnoreExtraElements]
    public class User
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        [BsonElement("name")]
        public string Name { get; set; } = string.Empty;

        [BsonElement("surname")]
        public string Surname { get; set; } = string.Empty;

        [BsonElement("email")]
        public string Email { get; set; } = string.Empty;

        // Eski kayıtlardaki alan adıyla uyumluluk
        [BsonElement("username")]
        public string Username { get; set; } = string.Empty;

        [BsonElement("passwordHash")]
        public string PasswordHash { get; set; } = string.Empty;

        [BsonIgnore] //ile bu alan MongoDB'ye kaydedilmez.
        public string Password { get; set; } = string.Empty; // Sadece kullanıcıdan veri alırken

        [BsonElement("role")]
        public string Role { get; set; } = "user";
    }
}