namespace Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLibraryServices(this IServiceCollection services)
    {
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<IBookLoanService, BookLoanService>();
        services.AddScoped<IBookRequestService, BookRequestService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAuditService, AuditService>();
        return services;
    }
}
