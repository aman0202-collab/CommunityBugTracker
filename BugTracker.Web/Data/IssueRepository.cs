using System.Data;
using BugTracker.Web.Models;
using Microsoft.Data.SqlClient;

namespace BugTracker.Web.Data;

public interface IIssueRepository
{
    List<Category> GetActiveCategories();
    Dictionary<string, int> GetStatusCounts();
    PagedIssues Search(IssueFilter filter);
    Issue? GetById(int issueId);
    int Create(Issue issue);
    bool Update(Issue issue);
    bool ChangeStatus(int issueId, string newStatus, int changedBy);
    bool Delete(int issueId);
    List<Comment> GetComments(int issueId);
    void AddComment(int issueId, int userId, string body);
    bool HasVoted(int issueId, int userId);
    void ToggleVote(int issueId, int userId);
}

public class IssueRepository : IIssueRepository
{
    private const string SelectIssue = @"
        SELECT i.IssueId, i.Title, i.Description, i.CategoryId, c.Name AS CategoryName,
               i.Priority, i.Status, i.ReportedBy, u.FullName AS ReporterName,
               i.CreatedAt, i.UpdatedAt,
               (SELECT COUNT(*) FROM Votes v WHERE v.IssueId = i.IssueId) AS VoteCount
        FROM Issues i
        INNER JOIN Categories c ON c.CategoryId = i.CategoryId
        INNER JOIN Users u ON u.UserId = i.ReportedBy";

    private const string FilterClause = @"
        WHERE (@Status IS NULL OR i.Status = @Status)
          AND (@Priority IS NULL OR i.Priority = @Priority)
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@Search IS NULL OR i.Title LIKE @Search ESCAPE '\'
                               OR i.Description LIKE @Search ESCAPE '\')";

    private readonly SqlConnectionFactory _db;

    public IssueRepository(SqlConnectionFactory db) => _db = db;

    public List<Category> GetActiveCategories()
    {
        using var connection = _db.Open();
        using var command = new SqlCommand(
            "SELECT CategoryId, Name FROM Categories WHERE IsActive = 1 ORDER BY Name", connection);
        using var reader = command.ExecuteReader();

        var categories = new List<Category>();
        while (reader.Read())
        {
            categories.Add(new Category { CategoryId = reader.GetInt32(0), Name = reader.GetString(1) });
        }
        return categories;
    }

    public Dictionary<string, int> GetStatusCounts()
    {
        // Start every status at zero so that empty ones are still shown
        var counts = IssueOptions.Statuses.ToDictionary(s => s, _ => 0);

        using var connection = _db.Open();
        using var command = new SqlCommand(
            "SELECT Status, COUNT(*) FROM Issues GROUP BY Status", connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            counts[reader.GetString(0)] = reader.GetInt32(1);
        }
        return counts;
    }

    public PagedIssues Search(IssueFilter filter)
    {
        var pageSize = Math.Clamp(filter.PageSize, 1, 50);
        var page = Math.Clamp(filter.Page, 1, 100000);
        var result = new PagedIssues { Page = page, PageSize = pageSize };

        using var connection = _db.Open();

        using (var count = new SqlCommand("SELECT COUNT(*) FROM Issues i" + FilterClause, connection))
        {
            AddFilterParameters(count, filter);
            result.TotalCount = Convert.ToInt32(count.ExecuteScalar());
        }

        using var command = new SqlCommand(SelectIssue + FilterClause + @"
            ORDER BY i.CreatedAt DESC, i.IssueId DESC
            OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY", connection);
        AddFilterParameters(command, filter);
        command.AddParameter("@Skip", SqlDbType.Int, (page - 1) * pageSize);
        command.AddParameter("@Take", SqlDbType.Int, pageSize);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Items.Add(ReadIssue(reader));
        }
        return result;
    }

    public Issue? GetById(int issueId)
    {
        using var connection = _db.Open();
        using var command = new SqlCommand(SelectIssue + " WHERE i.IssueId = @IssueId", connection);
        command.AddParameter("@IssueId", SqlDbType.Int, issueId);

        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadIssue(reader) : null;
    }

    public int Create(Issue issue)
    {
        using var connection = _db.Open();
        using var command = new SqlCommand(
            @"INSERT INTO Issues (Title, Description, CategoryId, Priority, ReportedBy)
              OUTPUT INSERTED.IssueId
              VALUES (@Title, @Description, @CategoryId, @Priority, @ReportedBy)", connection);
        AddEditableParameters(command, issue);
        command.AddParameter("@ReportedBy", SqlDbType.Int, issue.ReportedBy);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public bool Update(Issue issue)
    {
        using var connection = _db.Open();
        using var command = new SqlCommand(
            @"UPDATE Issues
              SET Title = @Title, Description = @Description, CategoryId = @CategoryId,
                  Priority = @Priority, UpdatedAt = SYSDATETIME()
              WHERE IssueId = @IssueId", connection);
        AddEditableParameters(command, issue);
        command.AddParameter("@IssueId", SqlDbType.Int, issue.IssueId);
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>
    /// Changes the status and records the change as a comment.
    /// A transaction makes sure that both are saved, or neither.
    /// </summary>
    public bool ChangeStatus(int issueId, string newStatus, int changedBy)
    {
        using var connection = _db.Open();
        using var transaction = connection.BeginTransaction();

        using var update = new SqlCommand(
            @"UPDATE Issues SET Status = @Status, UpdatedAt = SYSDATETIME()
              WHERE IssueId = @IssueId AND Status <> @Status", connection, transaction);
        update.AddParameter("@Status", SqlDbType.NVarChar, newStatus, 20);
        update.AddParameter("@IssueId", SqlDbType.Int, issueId);

        if (update.ExecuteNonQuery() == 0)
        {
            transaction.Rollback(); // no such issue, or status unchanged
            return false;
        }

        InsertComment(connection, transaction, issueId, changedBy, "Status changed to " + newStatus + ".");
        transaction.Commit();
        return true;
    }

    public bool Delete(int issueId)
    {
        // Comments and votes are removed by ON DELETE CASCADE
        using var connection = _db.Open();
        using var command = new SqlCommand("DELETE FROM Issues WHERE IssueId = @IssueId", connection);
        command.AddParameter("@IssueId", SqlDbType.Int, issueId);
        return command.ExecuteNonQuery() > 0;
    }

    public List<Comment> GetComments(int issueId)
    {
        using var connection = _db.Open();
        using var command = new SqlCommand(
            @"SELECT u.FullName, cm.Body, cm.CreatedAt
              FROM Comments cm
              INNER JOIN Users u ON u.UserId = cm.UserId
              WHERE cm.IssueId = @IssueId
              ORDER BY cm.CreatedAt, cm.CommentId", connection);
        command.AddParameter("@IssueId", SqlDbType.Int, issueId);

        using var reader = command.ExecuteReader();
        var comments = new List<Comment>();
        while (reader.Read())
        {
            comments.Add(new Comment
            {
                AuthorName = reader.GetString(0),
                Body = reader.GetString(1),
                CreatedAt = reader.GetDateTime(2)
            });
        }
        return comments;
    }

    public void AddComment(int issueId, int userId, string body)
    {
        using var connection = _db.Open();
        InsertComment(connection, null, issueId, userId, body);
    }

    public bool HasVoted(int issueId, int userId)
    {
        using var connection = _db.Open();
        using var command = new SqlCommand(
            "SELECT COUNT(*) FROM Votes WHERE IssueId = @IssueId AND UserId = @UserId", connection);
        command.AddParameter("@IssueId", SqlDbType.Int, issueId);
        command.AddParameter("@UserId", SqlDbType.Int, userId);
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    /// <summary>Removes the member's vote if there is one; otherwise adds it.</summary>
    public void ToggleVote(int issueId, int userId)
    {
        using var connection = _db.Open();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        using var delete = new SqlCommand(
            "DELETE FROM Votes WHERE IssueId = @IssueId AND UserId = @UserId", connection, transaction);
        delete.AddParameter("@IssueId", SqlDbType.Int, issueId);
        delete.AddParameter("@UserId", SqlDbType.Int, userId);

        if (delete.ExecuteNonQuery() == 0)
        {
            using var insert = new SqlCommand(
                "INSERT INTO Votes (IssueId, UserId) VALUES (@IssueId, @UserId)", connection, transaction);
            insert.AddParameter("@IssueId", SqlDbType.Int, issueId);
            insert.AddParameter("@UserId", SqlDbType.Int, userId);
            insert.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private static void InsertComment(SqlConnection connection, SqlTransaction? transaction,
                                      int issueId, int userId, string body)
    {
        using var command = new SqlCommand(
            "INSERT INTO Comments (IssueId, UserId, Body) VALUES (@IssueId, @UserId, @Body)",
            connection, transaction);
        command.AddParameter("@IssueId", SqlDbType.Int, issueId);
        command.AddParameter("@UserId", SqlDbType.Int, userId);
        command.AddParameter("@Body", SqlDbType.NVarChar, body, 1000);
        command.ExecuteNonQuery();
    }

    private static void AddEditableParameters(SqlCommand command, Issue issue)
    {
        command.AddParameter("@Title", SqlDbType.NVarChar, issue.Title, 150);
        command.AddParameter("@Description", SqlDbType.NVarChar, issue.Description, 4000);
        command.AddParameter("@CategoryId", SqlDbType.Int, issue.CategoryId);
        command.AddParameter("@Priority", SqlDbType.NVarChar, issue.Priority, 20);
    }

    private static void AddFilterParameters(SqlCommand command, IssueFilter filter)
    {
        // Treat %, _ and [ typed by the user as ordinary characters
        string? pattern = null;
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var text = filter.Search.Trim();
            if (text.Length > 100) text = text.Substring(0, 100);
            text = text.Replace(@"\", @"\\").Replace("%", @"\%")
                       .Replace("_", @"\_").Replace("[", @"\[");
            pattern = "%" + text + "%";
        }

        command.AddParameter("@Status", SqlDbType.NVarChar, Blank(filter.Status), 20);
        command.AddParameter("@Priority", SqlDbType.NVarChar, Blank(filter.Priority), 20);
        command.AddParameter("@CategoryId", SqlDbType.Int, filter.CategoryId);
        command.AddParameter("@Search", SqlDbType.NVarChar, pattern, 210);

        // Over-long values are cut to the parameter size by ADO.NET, so reject unknown ones first
        static string? Blank(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Length > 20 ? "?" : value;
    }

    private static Issue ReadIssue(SqlDataReader reader) => new()
    {
        IssueId = reader.GetInt32(0),
        Title = reader.GetString(1),
        Description = reader.GetString(2),
        CategoryId = reader.GetInt32(3),
        CategoryName = reader.GetString(4),
        Priority = reader.GetString(5),
        Status = reader.GetString(6),
        ReportedBy = reader.GetInt32(7),
        ReporterName = reader.GetString(8),
        CreatedAt = reader.GetDateTime(9),
        UpdatedAt = reader.IsDBNull(10) ? null : reader.GetDateTime(10),
        VoteCount = reader.GetInt32(11)
    };
}
