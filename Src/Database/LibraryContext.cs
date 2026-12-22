
using Microsoft.EntityFrameworkCore;

namespace Database;

public class LibraryContext : DbContext
{
    public LibraryContext(DbContextOptions<LibraryContext> options) : base(options) { }

    public DbSet<Models.Clients> Clients => Set<Models.Clients>();
    public DbSet<Models.Employees> Employees => Set<Models.Employees>();
    public DbSet<Models.Genres> Genres => Set<Models.Genres>();
    public DbSet<Models.Authors> Authors => Set<Models.Authors>();
    public DbSet<Models.Books> Books => Set<Models.Books>();
    public DbSet<Models.BookRequests> BookRequests => Set<Models.BookRequests>();
    public DbSet<Models.BookLoans> BookLoans => Set<Models.BookLoans>();
    public DbSet<Models.AuditLogs> AuditLogs => Set<Models.AuditLogs>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Models.Clients>().ToTable("clients");
        modelBuilder.Entity<Models.Employees>().ToTable("employees");
        modelBuilder.Entity<Models.Genres>().ToTable("genres");
        modelBuilder.Entity<Models.Authors>().ToTable("authors");
        modelBuilder.Entity<Models.Books>().ToTable("books");
        modelBuilder.Entity<Models.BookRequests>().ToTable("book_requests");
        modelBuilder.Entity<Models.BookLoans>().ToTable("book_loans");
        modelBuilder.Entity<Models.AuditLogs>().ToTable("audit_logs");
    }
}
