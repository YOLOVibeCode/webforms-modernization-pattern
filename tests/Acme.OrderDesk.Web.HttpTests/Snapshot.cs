using System.Data.SQLite;
using System.Globalization;
using System.Text.Json.Nodes;

namespace Acme.OrderDesk.Web.HttpTests;

/// <summary>
/// The rows of the tables a step can change, read straight from the site's database file, so a
/// case can record what the site stored.
/// </summary>
internal sealed class Snapshot
{
    private static readonly string[] Changing = { "Orders", "OrderLines", "Products" };

    private readonly Dictionary<string, SortedDictionary<long, JsonObject>> tables = new(StringComparer.Ordinal);

    public static Snapshot Read(string file, params string[] names)
    {
        var snapshot = new Snapshot();
        using var connection = new SQLiteConnection($"Data Source={file};Read Only=True;");
        connection.Open();
        foreach (string table in names.Length > 0 ? names : Changing)
        {
            var rows = new SortedDictionary<long, JsonObject>();
            using SQLiteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM " + table + " ORDER BY Id";
            using SQLiteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                var row = new JsonObject();
                for (int i = 0; i < reader.FieldCount; i++)
                    row[reader.GetName(i)] = Text(reader.GetValue(i));
                rows[reader.GetInt64(reader.GetOrdinal("Id"))] = row;
            }
            snapshot.tables[table] = rows;
        }
        return snapshot;
    }

    /// <summary>The rows of one table, as stored.</summary>
    public JsonArray Rows(string table) =>
        new(tables[table].Values.Select(r => (JsonNode)r.DeepClone()).ToArray());

    /// <summary>What a step stored: rows added, changed or removed, with the values before and after.</summary>
    public static JsonArray Changes(Snapshot before, Snapshot after)
    {
        var changes = new JsonArray();
        foreach (var (table, rowsAfter) in after.tables)
        {
            SortedDictionary<long, JsonObject> rowsBefore = before.tables[table];
            foreach (var (id, row) in rowsAfter)
            {
                if (!rowsBefore.TryGetValue(id, out JsonObject? old))
                {
                    changes.Add(new JsonObject { ["table"] = table, ["id"] = id, ["added"] = row.DeepClone() });
                    continue;
                }
                var changed = new JsonObject();
                foreach (var (column, value) in row)
                {
                    string? was = (string?)old[column];
                    string? now = (string?)value;
                    if (was != now) changed[column] = new JsonArray(was, now);
                }
                if (changed.Count > 0)
                    changes.Add(new JsonObject { ["table"] = table, ["id"] = id, ["changed"] = changed });
            }
            foreach (long id in rowsBefore.Keys.Where(id => !rowsAfter.ContainsKey(id)))
                changes.Add(new JsonObject { ["table"] = table, ["id"] = id, ["removed"] = true });
        }
        return changes;
    }

    /// <summary>A stored value as text: REAL values as the shortest text that reads back as the same double.</summary>
    private static string? Text(object value) => value switch
    {
        DBNull => null,
        double d => d.ToString("R", CultureInfo.InvariantCulture),
        float f => f.ToString("R", CultureInfo.InvariantCulture),
        IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
        byte[] bytes => Convert.ToBase64String(bytes),
        _ => value.ToString(),
    };
}
