using System.Data;
using BugTracker.Web.Models;
using Microsoft.Data.SqlClient;

namespace BugTracker.Web.Data;

public interface IUserRepository
{
    AppUser? FindByEmail(string email);

    /// <summary>Returns the new user id, or null if the email is already registered.</summary>
    int? Create(AppUser user);
}

public class UserRepository : IUserRepository
{
    private readonly SqlConnectionFactory _db;

    public UserRepository(SqlConnectionFactory db) => _db = db;

    public AppUser? FindByEmail(string email)
    {
        using var connection = _db.Open();
        using var command = new SqlCommand(
            @"SELECT UserId, FullName, Email, PasswordHash, Role
              FROM Users WHERE Email = @Email", connection);
        command.AddParameter("@Email", SqlDbType.NVarChar, email, 256);

        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;

        return new AppUser
        {
            UserId = reader.GetInt32(0),
            FullName = reader.GetString(1),
            Email = reader.GetString(2),
            PasswordHash = reader.GetString(3),
            Role = reader.GetString(4)
        };
    }

    public int? Create(AppUser user)
    {
        using var connection = _db.Open();
        using var command = new SqlCommand(
            @"INSERT INTO Users (FullName, Email, PasswordHash)
              OUTPUT INSERTED.UserId
              VALUES (@FullName, @Email, @PasswordHash)", connection);
        command.AddParameter("@FullName", SqlDbType.NVarChar, user.FullName, 100);
        command.AddParameter("@Email", SqlDbType.NVarChar, user.Email, 256);
        command.AddParameter("@PasswordHash", SqlDbType.NVarChar, user.PasswordHash, 500);

        try
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            return null; // unique constraint on Email
        }
    }
}
