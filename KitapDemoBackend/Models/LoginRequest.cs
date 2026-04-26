namespace KitapTakipBackend.Models
{
    public class LoginRequest
    { //Sunucuya gelen login isteklerini karşılamak için kullanılır. sadece veri taşır
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}