using Workshop;
var builder=WebApplication.CreateBuilder(args);
builder.WebHost.UseStaticWebAssets();
builder.Services.AddRazorComponents().AddInteractiveServerComponents(o=>o.DetailedErrors=true);
builder.Services.AddScoped<IPlatformService,TestAdapter>();
var app=builder.Build();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<Harness.WebTest>().AddInteractiveServerRenderMode();
app.Run("http://127.0.0.1:5179");

sealed class TestAdapter : IPlatformService
{
    string json="{}";
    public string Load()=>json;
    public bool Save(string value,int revision){json=value;return true;}
    public string Excel(string json)=>throw new NotSupportedException();
    public Task SharePdfAsync()=>throw new NotSupportedException();
    public Task<string?> CapturePhotoAsync()=>Task.FromResult<string?>(null);
    public void SetCaption(string company,string user,bool dark){}
}
