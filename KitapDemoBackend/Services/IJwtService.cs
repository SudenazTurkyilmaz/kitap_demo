using KitapTakipBackend.Models;

namespace KitapTakipBackend.Services
{//JWT token üretimi için gerekli arayüz yani sadece ne yapılacağını (imza) belirtir; 
// nasıl yapılacağını belirtmez
    public interface IJwtService
    {
        string GenerateToken(User user);
    }
}