using System.Threading;
using System.Windows;

namespace ArchASIOControl;

public partial class App : Application
{
    private Mutex? _singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "ArchASIO Control", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
            Shutdown(1);
        };

        var exitCode = CommandLine.TryRun(e.Args);
        if (exitCode is not null)
        {
            Shutdown(exitCode.Value);
            return;
        }

        // The process exits when the window closes, so "mutex already held" means the window is already open.
        _singleInstance = new Mutex(true, @"Local\ArchASIOControl", out var isFirstInstance);
        if (!isFirstInstance)
        {
            Shutdown();
            return;
        }

        base.OnStartup(e);
    }
}
