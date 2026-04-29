# Kitap Demo Projesi

Bu proje iki parçadan oluşur:

- `KitapDemoBackend` (ASP.NET Core Web API, .NET 9, MongoDB)
- `KitapDemoFrontend` (React + Vite)

## Gereksinimler

- [.NET SDK 9.0](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) (LTS önerilir)
- [MongoDB](https://www.mongodb.com/try/download/community) (lokalde çalışıyor olmalı)

## Proje Yapısı

- `KitapDemoBackend`: API, JWT authentication, MongoDB işlemleri
- `KitapDemoFrontend`: kullanıcı arayüzü

## 1) Backend'i Çalıştırma

Terminal 1:

```bash
cd KitapDemoBackend
dotnet restore
dotnet run
```

Backend varsayılan olarak şu adreste açılır:

- `http://localhost:5062`

Swagger (Development ortamında):

- `http://localhost:5062/swagger`

## 2) Frontend'i Çalıştırma

Terminal 2:

```bash
cd KitapDemoFrontend
npm install
npm run dev
```

Frontend varsayılan olarak şu adreste açılır:

- `http://localhost:5173`

## 3) Veritabanı Ayarı (MongoDB)

Backend bağlantı bilgisi:

- Dosya: `KitapDemoBackend/appsettings.json`
- Varsayılan connection string: `mongodb://localhost:27017`
- Veritabanı adı: `BookStoreDB`

MongoDB çalışmıyorsa API veri çekemez/kaydedemez.

## 4) Uygulamayı Kullanma

1. Önce kayıt ol (`/register`).
2. Sonra giriş yap (`/login`).
3. Rol bilgisi kullanıcı kaydındaki `role` alanından gelir:
   - `user`: temel kullanıcı ekranı
   - `admin`: admin ekranı (kitap ekleme/düzenleme/silme ve admin reset)

Not: Yeni kayıt olan kullanıcı varsayılan olarak `user` rolüyle açılır.

### Hazır Admin Hesabı

- E-posta: `admin@test.com`
- Şifre: `1234`

## 5) Admin Reset Ne Yapar?

Admin paneldeki **Admin Reset** butonu backend'de `reset-demo` endpoint'ini çağırır ve:

- Saçma/geçersiz isimli kitapları temizler
- `price == 0` olan kitapları siler
- `stock == 0` olan kitapları siler
- Eksik demo kitapları tekrar ekler

## 6) Geliştirme Notu

Frontend API istekleri `http://localhost:5062` adresine sabitlenmiştir. Backend farklı portta çalışırsa frontend tarafındaki URL'ler güncellenmelidir.
