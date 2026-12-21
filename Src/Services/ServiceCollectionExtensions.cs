using Database;

namespace Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLibraryServices(this IServiceCollection services)
    {
        services.AddDbContext<LibraryContext>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<IBookLoanService, BookLoanService>();
        services.AddScoped<IBookRequestService, BookRequestService>();
        services.AddScoped<IAuthService, AuthService>();
        return services;
    }
}
