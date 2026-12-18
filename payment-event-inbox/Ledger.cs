using Microsoft.Data.Sqlite;

public enum Outcome { Accepted, Replay, Conflict }
public sealed record PendingEvent(long Sequence, string Kind, Payment Payment);

public sealed class Ledger(string file)
{
    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file }.ToString());
        connection.Open();
        return connection;
    }

    public void Initialize()
    {
        using var db = Open();
        using var sql = db.CreateCommand();
        sql.CommandText = """
            PRAGMA journal_mode = WAL;
            CREATE TABLE IF NOT EXISTS payments (
                event_id TEXT PRIMARY KEY,
                amount_minor INTEGER NOT NULL CHECK(amount_minor > 0),
                currency TEXT NOT NULL CHECK(currency IN ('USD','EUR'))
            );
            CREATE TABLE IF NOT EXISTS outbox (
                sequence INTEGER PRIMARY KEY,
                event_id TEXT NOT NULL UNIQUE REFERENCES payments(event_id),
                kind TEXT NOT NULL
            );
            """;
        sql.ExecuteNonQuery();
    }

    public Outcome Record(Payment payment)
    {
        using var db = Open();
        // Acquire the writer lock before deciding whether this is a replay.
        using var tx = db.BeginTransaction(deferred: false);
        using var sql = db.CreateCommand();
        sql.Transaction = tx;
        sql.CommandText = """
            INSERT INTO payments VALUES ($id, $amount, $currency)
            ON CONFLICT(event_id) DO NOTHING
            """;
        sql.Parameters.AddWithValue("$id", payment.EventId.ToString("D"));
        sql.Parameters.AddWithValue("$amount", payment.AmountMinor);
        sql.Parameters.AddWithValue("$currency", payment.Currency);

        if (sql.ExecuteNonQuery() == 0)
            return Read(db, payment.EventId, tx) == payment ? Outcome.Replay : Outcome.Conflict;

        sql.CommandText = "INSERT INTO outbox(event_id, kind) VALUES ($id, 'payment.recorded')";
        sql.ExecuteNonQuery();
        tx.Commit();
        return Outcome.Accepted;
    }

    public Payment? Find(Guid id)
    {
        using var db = Open();
        return Read(db, id, null);
    }

    private static Payment? Read(SqliteConnection db, Guid id, SqliteTransaction? tx)
    {
        using var sql = db.CreateCommand();
        sql.Transaction = tx;
        sql.CommandText = "SELECT amount_minor, currency FROM payments WHERE event_id=$id";
        sql.Parameters.AddWithValue("$id", id.ToString("D"));
        using var row = sql.ExecuteReader();
        return row.Read() ? new Payment(id, row.GetInt64(0), row.GetString(1)) : null;
    }

    public List<PendingEvent> Pending()
    {
        using var db = Open();
        using var sql = db.CreateCommand();
        sql.CommandText = """
            SELECT sequence, kind, event_id, amount_minor, currency
            FROM outbox JOIN payments USING(event_id) ORDER BY sequence LIMIT 100
            """;
        using var row = sql.ExecuteReader();
        var events = new List<PendingEvent>();
        while (row.Read())
            events.Add(new(row.GetInt64(0), row.GetString(1),
                new(Guid.Parse(row.GetString(2)), row.GetInt64(3), row.GetString(4))));
        return events;
    }
}
