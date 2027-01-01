namespace DotForge.WinUI;
public partial class App : MauiWinUIApplication
{
    public App() => InitializeComponent();
    protected override MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<Desktop>().Build();
}
