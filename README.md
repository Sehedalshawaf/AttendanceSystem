# AttendanceSystem

ASP.NET Core .NET 8 ve Entity Framework Core kullanılarak geliştirilen personel devam takip sistemi.

## EF Core Migration Komutları

Migration oluşturma:
dotnet ef migrations add MigrationName --project Attendance.Infrastructure --startup-project Attendance.Api --output-dir Persistence/Migrations

Veritabanını güncelleme:
dotnet ef database update --project Attendance.Infrastructure --startup-project Attendance.Api