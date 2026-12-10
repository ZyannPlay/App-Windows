using System.Windows;
using System.Windows.Threading;
using GameBoost.Core.Services;

namespace GameBoost.App;

public partial class App : Application
{
    private static Mutex? _singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        _singleInstance = new Mutex(true, @"Local\GameBoost.SingleInstance", out var isNew);
        if (!isNew)
        {
            MessageBox.Show("GameBoost ya está abierto.", "GameBoost");
            Shutdown();
            return;
        }
        Log.Info($"GameBoost {typeof(App).Assembly.GetName().Version} iniciado");
        base.OnStartup(e);
    }

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error("Excepción no controlada", e.Exception);
        MessageBox.Show(e.Exception.Message, "GameBoost - error", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
