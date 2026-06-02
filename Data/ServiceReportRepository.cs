using Microsoft.Data.Sqlite;
using ServiceReportRecorder.Models;

namespace ServiceReportRecorder.Data;

public sealed class ServiceReportRepository
{
    private readonly string _connectionString;

    public ServiceReportRepository(string databasePath)
    {
        DatabasePath = databasePath;
        _connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();
    }

    public string DatabasePath { get; }

    public void Initialize()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA foreign_keys = ON;

            CREATE TABLE IF NOT EXISTS service_reports (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                report_number TEXT NOT NULL,
                report_date TEXT NOT NULL,
                report_type TEXT NOT NULL,
                company TEXT NOT NULL,
                contact_name TEXT NOT NULL,
                address TEXT NOT NULL,
                phone TEXT NOT NULL,
                model_number TEXT NOT NULL,
                is_done INTEGER NOT NULL DEFAULT 0,
                note TEXT NOT NULL,
                service_engineer TEXT NOT NULL,
                director TEXT NOT NULL,
                comment TEXT NOT NULL,
                created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS service_report_items (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                report_id INTEGER NOT NULL,
                item_number INTEGER NOT NULL,
                description TEXT NOT NULL,
                action_by TEXT NOT NULL,
                added_date TEXT NULL,
                estimated_completion_date TEXT NULL,
                date_completed TEXT NULL,
                solution_comments TEXT NOT NULL,
                FOREIGN KEY(report_id) REFERENCES service_reports(id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS ix_service_reports_date ON service_reports(report_date DESC);
            CREATE INDEX IF NOT EXISTS ix_service_report_items_report ON service_report_items(report_id, item_number);
            """;
        command.ExecuteNonQuery();
    }

    public long Save(ServiceReport report)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        if (report.Id == 0)
        {
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO service_reports (
                    report_number, report_date, report_type, company, contact_name, address, phone,
                    model_number, is_done, note, service_engineer, director, comment)
                VALUES ($report_number, $report_date, $report_type, $company, $contact_name, $address, $phone,
                    $model_number, $is_done, $note, $service_engineer, $director, $comment);
                SELECT last_insert_rowid();
                """;
            AddReportParameters(insert, report);
            report.Id = (long)insert.ExecuteScalar()!;
        }
        else
        {
            using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = """
                UPDATE service_reports
                SET report_number = $report_number,
                    report_date = $report_date,
                    report_type = $report_type,
                    company = $company,
                    contact_name = $contact_name,
                    address = $address,
                    phone = $phone,
                    model_number = $model_number,
                    is_done = $is_done,
                    note = $note,
                    service_engineer = $service_engineer,
                    director = $director,
                    comment = $comment,
                    updated_at = CURRENT_TIMESTAMP
                WHERE id = $id;
                """;
            update.Parameters.AddWithValue("$id", report.Id);
            AddReportParameters(update, report);
            update.ExecuteNonQuery();

            using var deleteItems = connection.CreateCommand();
            deleteItems.Transaction = transaction;
            deleteItems.CommandText = "DELETE FROM service_report_items WHERE report_id = $report_id";
            deleteItems.Parameters.AddWithValue("$report_id", report.Id);
            deleteItems.ExecuteNonQuery();
        }

        var itemNumber = 1;
        foreach (var item in report.Items.Where(i => HasItemContent(i)))
        {
            using var itemInsert = connection.CreateCommand();
            itemInsert.Transaction = transaction;
            itemInsert.CommandText = """
                INSERT INTO service_report_items (
                    report_id, item_number, description, action_by, added_date,
                    estimated_completion_date, date_completed, solution_comments)
                VALUES ($report_id, $item_number, $description, $action_by, $added_date,
                    $estimated_completion_date, $date_completed, $solution_comments)
                """;
            itemInsert.Parameters.AddWithValue("$report_id", report.Id);
            itemInsert.Parameters.AddWithValue("$item_number", itemNumber++);
            itemInsert.Parameters.AddWithValue("$description", item.Description.Trim());
            itemInsert.Parameters.AddWithValue("$action_by", item.ActionBy.Trim());
            itemInsert.Parameters.AddWithValue("$added_date", DateToDb(item.AddedDate));
            itemInsert.Parameters.AddWithValue("$estimated_completion_date", DateToDb(item.EstimatedCompletionDate));
            itemInsert.Parameters.AddWithValue("$date_completed", DateToDb(item.DateCompleted));
            itemInsert.Parameters.AddWithValue("$solution_comments", item.SolutionComments.Trim());
            itemInsert.ExecuteNonQuery();
        }

        transaction.Commit();
        return report.Id;
    }

    public List<ServiceReport> Search(string? filter = null)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        var hasFilter = !string.IsNullOrWhiteSpace(filter);
        command.CommandText = hasFilter
            ? """
              SELECT id, report_number, report_date, report_type, company, contact_name, address, phone,
                     model_number, is_done, note, service_engineer, director, comment
              FROM service_reports
              WHERE company LIKE $filter OR contact_name LIKE $filter OR report_number LIKE $filter OR model_number LIKE $filter
              ORDER BY report_date DESC, id DESC
              LIMIT 250
              """
            : """
              SELECT id, report_number, report_date, report_type, company, contact_name, address, phone,
                     model_number, is_done, note, service_engineer, director, comment
              FROM service_reports
              ORDER BY report_date DESC, id DESC
              LIMIT 250
              """;

        if (hasFilter)
        {
            command.Parameters.AddWithValue("$filter", $"%{filter!.Trim()}%");
        }

        var reports = new List<ServiceReport>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            reports.Add(ReadReport(reader));
        }

        return reports;
    }

    public ServiceReport? Get(long reportId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, report_number, report_date, report_type, company, contact_name, address, phone,
                   model_number, is_done, note, service_engineer, director, comment
            FROM service_reports
            WHERE id = $id
            """;
        command.Parameters.AddWithValue("$id", reportId);

        ServiceReport report;
        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read())
            {
                return null;
            }

            report = ReadReport(reader);
        }

        report.Items = GetItems(connection, report.Id);
        return report;
    }

    public void Delete(long reportId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM service_reports WHERE id = $id";
        command.Parameters.AddWithValue("$id", reportId);
        command.ExecuteNonQuery();
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON";
        command.ExecuteNonQuery();
        return connection;
    }

    private static void AddReportParameters(SqliteCommand command, ServiceReport report)
    {
        command.Parameters.AddWithValue("$report_number", EmptyIfNull(report.ReportNumber));
        command.Parameters.AddWithValue("$report_date", report.ReportDate.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$report_type", report.Type.ToString());
        command.Parameters.AddWithValue("$company", EmptyIfNull(report.Company));
        command.Parameters.AddWithValue("$contact_name", EmptyIfNull(report.ContactName));
        command.Parameters.AddWithValue("$address", EmptyIfNull(report.Address));
        command.Parameters.AddWithValue("$phone", EmptyIfNull(report.Phone));
        command.Parameters.AddWithValue("$model_number", EmptyIfNull(report.ModelNumber));
        command.Parameters.AddWithValue("$is_done", report.IsDone ? 1 : 0);
        command.Parameters.AddWithValue("$note", EmptyIfNull(report.Note));
        command.Parameters.AddWithValue("$service_engineer", EmptyIfNull(report.ServiceEngineer));
        command.Parameters.AddWithValue("$director", EmptyIfNull(report.Director));
        command.Parameters.AddWithValue("$comment", EmptyIfNull(report.Comment));
    }

    private static List<ServiceReportItem> GetItems(SqliteConnection connection, long reportId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, report_id, item_number, description, action_by, added_date,
                   estimated_completion_date, date_completed, solution_comments
            FROM service_report_items
            WHERE report_id = $report_id
            ORDER BY item_number
            """;
        command.Parameters.AddWithValue("$report_id", reportId);

        var items = new List<ServiceReportItem>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new ServiceReportItem
            {
                Id = reader.GetInt64(0),
                ReportId = reader.GetInt64(1),
                ItemNumber = reader.GetInt32(2),
                Description = reader.GetString(3),
                ActionBy = reader.GetString(4),
                AddedDate = DateFromDb(reader, 5),
                EstimatedCompletionDate = DateFromDb(reader, 6),
                DateCompleted = DateFromDb(reader, 7),
                SolutionComments = reader.GetString(8)
            });
        }

        return items;
    }

    private static ServiceReport ReadReport(SqliteDataReader reader)
    {
        Enum.TryParse(reader.GetString(3), out ReportType reportType);
        return new ServiceReport
        {
            Id = reader.GetInt64(0),
            ReportNumber = reader.GetString(1),
            ReportDate = DateTime.Parse(reader.GetString(2)),
            Type = reportType,
            Company = reader.GetString(4),
            ContactName = reader.GetString(5),
            Address = reader.GetString(6),
            Phone = reader.GetString(7),
            ModelNumber = reader.GetString(8),
            IsDone = reader.GetInt32(9) == 1,
            Note = reader.GetString(10),
            ServiceEngineer = reader.GetString(11),
            Director = reader.GetString(12),
            Comment = reader.GetString(13)
        };
    }

    private static bool HasItemContent(ServiceReportItem item)
    {
        return !string.IsNullOrWhiteSpace(item.Description)
            || !string.IsNullOrWhiteSpace(item.ActionBy)
            || !string.IsNullOrWhiteSpace(item.SolutionComments)
            || item.EstimatedCompletionDate.HasValue
            || item.DateCompleted.HasValue;
    }

    private static object DateToDb(DateTime? value) => value.HasValue ? value.Value.ToString("yyyy-MM-dd") : DBNull.Value;

    private static DateTime? DateFromDb(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : DateTime.Parse(reader.GetString(ordinal));
    }

    private static string EmptyIfNull(string? value) => value?.Trim() ?? string.Empty;
}
