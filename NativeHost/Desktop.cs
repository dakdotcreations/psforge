#if WINDOWS
using ClosedXML.Excel;
#endif
using Microsoft.Data.Sqlite;
using System.Text.Json;

using Workshop;
using Microsoft.AspNetCore.Components.WebView.Maui;
namespace DotForge;

public class Desktop(Storage platform) : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var view = new BlazorWebView { HostPage="wwwroot/index.html" };
        view.RootComponents.Add(new RootComponent { Selector="#app",ComponentType=typeof(Workshop.ShellView) });
        platform.View=view;
#if ANDROID
        return new Window(new PhonePage { Content=view, SafeAreaEdges=Microsoft.Maui.SafeAreaEdges.All });
#else
        return new Window(new ContentPage { Content=view }) {
            Title="Workspace", TitleBar=platform.Bar, MinimumWidth=350, MinimumHeight=480
        };
#endif
    }
}

public sealed partial class Storage : IPlatformService
{
    public BlazorWebView? View;
#if WINDOWS
    readonly Label companyName=new() {FontSize=13,FontAttributes=FontAttributes.Bold,VerticalOptions=LayoutOptions.Center,LineBreakMode=LineBreakMode.TailTruncation,MaxLines=1,MaximumWidthRequest=190};
    readonly Label monogram=new() {TextColor=Colors.White,FontAttributes=FontAttributes.Bold,FontSize=13,HorizontalTextAlignment=TextAlignment.Center,VerticalTextAlignment=TextAlignment.Center};
    readonly Border accountPill=new(){StrokeThickness=0,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle {CornerRadius=14},Padding=new Thickness(13,4)};
    readonly Label identity=new() {FontSize=12,VerticalOptions=LayoutOptions.Center,MaximumWidthRequest=175,LineBreakMode=LineBreakMode.TailTruncation,MaxLines=1};
    public TitleBar Bar {get;}
    public void SetCaption(string company,string user,bool dark){
        MainThread.BeginInvokeOnMainThread(()=>{
            identity.Text=user;
            companyName.Text=company;
            monogram.Text=Workshop.Format.Initial(company);
            accountPill.IsVisible=user.Length>0;
            accountPill.BackgroundColor=Color.FromArgb(dark?"#2b2b2e":"#ffffff");
            companyName.TextColor=dark?Colors.White:Colors.Black;
            if(View?.Window is Window window)window.Title=company;
            Bar.BackgroundColor=Color.FromArgb(dark?"#171719":"#eff1f4");
            Bar.ForegroundColor=identity.TextColor=dark?Colors.White:Colors.Black;
            if(Environment.GetEnvironmentVariable("PSFORGE_SMOKE")=="1")
                File.WriteAllText(Path.Combine(Path.GetTempPath(),"psforge-ready.txt"),"ready");
        });
    }
    public Task SharePdfAsync()=>MainThread.InvokeOnMainThreadAsync(()=>{
        if(View?.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.WebView2 web)
            web.CoreWebView2.ShowPrintUI(Microsoft.Web.WebView2.Core.CoreWebView2PrintDialogKind.Browser);
        else throw new InvalidOperationException("The print view is still loading.");
    });
#endif
    public async Task<string?> CapturePhotoAsync(){
        if(!MediaPicker.Default.IsCaptureSupported)return null;
        var file=await MediaPicker.Default.CapturePhotoAsync();
        if(file==null)return null;
        using var input=await file.OpenReadAsync();
        if(input.Length>4000000)throw new InvalidOperationException("Choose a photo under 4 MB.");
        using var bytes=new MemoryStream();
        await input.CopyToAsync(bytes);
        return "data:image/jpeg;base64,"+Convert.ToBase64String(bytes.ToArray());
    }
    readonly SqliteConnection db = new(new SqliteConnectionStringBuilder {
        DataSource = Path.Combine(FileSystem.AppDataDirectory, "forge.db")
    }.ToString());

    public Storage()
    {
#if WINDOWS
        accountPill.Content=identity;
        var badge=new Border {BackgroundColor=Color.FromArgb("#6442c5"),StrokeThickness=0,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=7},WidthRequest=26,HeightRequest=26,Content=monogram};
        Bar=new TitleBar {
            LeadingContent=new HorizontalStackLayout {Spacing=10,Padding=new Thickness(10,0),VerticalOptions=LayoutOptions.Center,Children={badge,companyName}},
            TrailingContent=accountPill,HeightRequest=46
        };
#endif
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
        using var tx=db.BeginTransaction();
        cmd.Transaction=tx;
        cmd.CommandText="CREATE TABLE IF NOT EXISTS before_blazor AS SELECT * FROM workspace";
        cmd.ExecuteNonQuery();
        cmd.CommandText = """
            INSERT INTO workspace VALUES(1,$rev+1,$body)
            ON CONFLICT(id) DO UPDATE SET revision=$rev+1,body=$body WHERE revision=$rev
            """;
        cmd.Parameters.AddWithValue("$rev", revision);
        cmd.Parameters.AddWithValue("$body", json);
        if(cmd.ExecuteNonQuery()!=1)return false;
        tx.Commit();
        return true;
    }

#if WINDOWS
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
#endif
}
