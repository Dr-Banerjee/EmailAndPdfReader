using Microsoft.EntityFrameworkCore;
using EmailAndPdfReaderDomain.Models;

namespace EmailAndPdfReaderInfrastructure.EmailAndPdfReaderDbContext;

public class EmailAndPdfReaderDbContext : DbContext
{
    public EmailAndPdfReaderDbContext(DbContextOptions<EmailAndPdfReaderDbContext> options)
        : base(options)
    {
    }

    public DbSet<TestModel> TestModels { get; set; } = null!;
}