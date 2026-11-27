using System.Data;
using Microsoft.Data.SqlClient;

namespace BugTracker.Web.Data;

/// <summary>Creates ADO.NET connections from the configured connection string.</summary>
public class SqlConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(string connectionString) => _connectionString = connectionString;

    public SqlConnection Open()
    {
        var connection = new SqlConnection(_connectionString);
        connection.Open();
        return connection;
    }
}

public static class SqlCommandExtensions
{
    /// <summary>Adds a typed parameter. Parameters prevent SQL injection.</summary>
    public static void AddParameter(this SqlCommand command, string name, SqlDbType type,
                                    object? value, int size = 0)
    {
        var parameter = size == 0
            ? command.Parameters.Add(name, type)
            : command.Parameters.Add(name, type, size);
        parameter.Value = value ?? DBNull.Value;
    }
}
