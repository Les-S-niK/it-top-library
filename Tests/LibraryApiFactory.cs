using Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Tests;

/// <summary>
/// Поднимает настоящее приложение с его HTTP-пайплайном (аутентификация, авторизация,
/// middleware), но подменяет PostgreSQL на InMemory-провайдер EF, чтобы тесты
/// не требовали запущенной СУБД и не трогали рабочую базу.
/// </summary>
public sealed class LibraryApiFactory : WebApplicationFactory<Program>
{
    // Уникальное имя на каждый экземпляр фабрики => каждый тест работает с чистой БД,
    // сидинг (DbSeeder) выполняется заново при старте.
    private readonly string _databaseName = $"it-top-tests-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Регистрация Npgsql из Program.cs конфликтует с InMemory — убираем её
            // и регистрируем свой вариант создания контекста.
            services.RemoveAll<IDbContextOptionsConfiguration<LibraryContext>>();
            services.RemoveAll<DbContextOptions<LibraryContext>>();
            services.AddDbContext<LibraryContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }
}
