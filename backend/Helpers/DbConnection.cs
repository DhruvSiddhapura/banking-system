using System.Data;
using Microsoft.Data.SqlClient;

namespace asp.Helpers;

public class DbConnection
{
    private readonly IConfiguration _configuration;

    public DbConnection(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IDbConnection CreateConnection()
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        return new SqlConnection(connectionString);
    }
}


//"DefaultConnection": "Server=localhost;Database=banking_system;Trusted_Connection=True;TrustServerCertificate=True;"
// "Server=localhost\\SQLEXPRESS;Database=banking_system;Trusted_Connection=True;TrustServerCertificate=True;"