namespace EmailAndPdfReaderInfrastructure.DbContext;
using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class EmailAndPdfReaderDbContext {
    private readonly string _connectionString;

    public EmailAndPdfReaderDbContext(IConfiguration config)
        { 
            _connectionString = config.GetConnectionString("Default")!;
        }

    public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    
}