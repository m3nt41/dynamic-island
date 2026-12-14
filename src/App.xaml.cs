using System.Threading;
using System.Windows;

namespace Cortex;

public partial class App : Application
{
    const string InstanceName = @"Local\Cortex.m3nt41";
    Mutex? instance;
    EventWaitHandle? activation;
    RegisteredWaitHandle? activationWait;
    TrayIcon? tray;
    bool ownsInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Ambos procesos abren la señal antes de decidir cuál mostrará la ventana.
        activation = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + ".Activate");
        instance = new Mutex(true, InstanceName, out ownsInstance);
        if (!ownsInstance)
        {
            activation.Set();
            Shutdown();
            return;
        }

        var island = new Island();
        MainWindow = island;
        tray = new TrayIcon(island, () => Shutdown());
        island.Show();
        activationWait = ThreadPool.RegisterWaitForSingleObject(activation,
            (_, _) => Dispatcher.InvokeAsync(island.ShowFromTray), null, Timeout.Infinite, false);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        activationWait?.Unregister(null);
        tray?.Dispose();
        try
        {
            base.OnExit(e);
        }
        finally
        {
            if (ownsInstance)
                instance!.ReleaseMutex();
            instance?.Dispose();
            activation?.Dispose();
        }
    }
}
