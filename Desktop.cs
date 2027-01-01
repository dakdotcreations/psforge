using ClosedXML.Excel;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace DotForge;

public class Desktop : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var view = new HybridWebView { HybridRoot = "wwwroot", DefaultFile = "index.html" };
        view.SetInvokeJavaScriptTarget(new Storage());
        return new Window(new ContentPage { Content = view }) { Title = "DotForge", MinimumWidth = 900 };
    }
}

public sealed class Storage
{
    readonly SqliteConnection db = new(new SqliteConnectionStringBuilder {
        DataSource = Path.Combine(FileSystem.AppDataDirectory, "forge.db")
    }.ToString());

    public Storage()
    {
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "CREATE TABLE IF NOT EXISTS workspace(id INTEGER PRIMARY KEY, revision INTEGER, body TEXT)";
        cmd.ExecuteNonQuery();
    }

    public string Load()
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT body FROM workspace WHERE id=1";
        return cmd.ExecuteScalar() as string ?? "{}";
    }

    public bool Save(string json, int revision)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            INSERT INTO workspace VALUES(1,$rev+1,$body)
            ON CONFLICT(id) DO UPDATE SET revision=$rev+1,body=$body WHERE revision=$rev
            """;
        cmd.Parameters.AddWithValue("$rev", revision);
        cmd.Parameters.AddWithValue("$body", json);
        return cmd.ExecuteNonQuery() == 1;
    }

    public string Excel(string json)
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            $"DotForge-{DateTime.Now:yyyyMMdd-HHmmss-fff}.xlsx");
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Report");
        int row = 0;
        foreach (var cells in JsonSerializer.Deserialize<JsonElement[][]>(json)!)
        {
            row++;
            int col = 0;
            foreach (var v in cells)
            {
                var cell = sheet.Cell(row, ++col);
                if (v.ValueKind == JsonValueKind.Number) cell.Value = v.GetDouble();
                else cell.Value = v.ToString();
            }
        }
        sheet.Row(1).Style.Font.Bold = true;
        sheet.Columns().AdjustToContents();
        book.SaveAs(path);
        return path;
    }
}
