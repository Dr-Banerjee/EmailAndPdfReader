namespace EmailAndPdfReaderInfrastructure.DbContext;
using System.Data;
using Microsoft.Extensions.Configuration;
using Npgsql;

public class EmailAndPdfReaderDbContext {
    private readonly string _connectionString;

    public EmailAndPdfReaderDbContext(IConfiguration config)
        { 
            _connectionString = config.GetConnectionString("Default")!;
        }

    public IDbConnection CreateConnection() => new NpgsqlConnection(_connectionString);
    
}