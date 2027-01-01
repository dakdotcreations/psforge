using Android.App;
using Android.Runtime;
using Workshop;
namespace DotForge;
[Application]
public class MainApplication(IntPtr handle,JniHandleOwnership ownership) : MauiApplication(handle,ownership)
{
    protected override MauiApp CreateMauiApp()
    {
        var builder=MauiApp.CreateBuilder().UseMauiApp<Desktop>();
        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddSingleton<Storage>();
        builder.Services.AddSingleton<IPlatformService>(sp=>sp.GetRequiredService<Storage>());
        return builder.Build();
    }
}
