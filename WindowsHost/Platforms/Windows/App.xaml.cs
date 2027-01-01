using Workshop;
namespace DotForge.WinUI;
public partial class App : MauiWinUIApplication
{
    public App() => InitializeComponent();
    protected override MauiApp CreateMauiApp()
    {
        var builder=MauiApp.CreateBuilder().UseMauiApp<Desktop>();
        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddSingleton<Storage>();
        builder.Services.AddSingleton<IPlatformService>(sp=>sp.GetRequiredService<Storage>());
        return builder.Build();
    }
}
