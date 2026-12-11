using System.Windows;
using System.Windows.Threading;
using WithNotch.Infrastructure;

namespace WithNotch;

/// <summary>Punto de entrada: instancia única, host de servicios y manejo global de errores.</summary>
public partial class App : Application
{
    private Mutex? _mutex;
    private AppHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(true, "WithNotch.SingleInstance", out var createdNew);
        if (!createdNew)
        {
            try
            {
                using var show = EventWaitHandle.OpenExisting("WithNotch.ShowWindow");
                show.Set();
            }
            catch
            {
                // Si el otro proceso aún no creó el evento, no hay nada que hacer.
            }

            Shutdown();
            return;
        }

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                Logger.Error("Excepción no controlada.", exception);
            }
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Logger.Error("Tarea no observada.", args.Exception);
            args.SetObserved();
        };

        try
        {
            _host = new AppHost();
            _host.Start();
        }
        catch (Exception ex)
        {
            Logger.Error("No se pudo iniciar WithNotch.", ex);
            MessageBox.Show(
                $"WithNotch no pudo iniciarse.\n\n{ex.Message}\n\nRevisa los registros en {AppPaths.Logs}.",
                "WithNotch",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Logger.Error("Error no controlado en la interfaz.", e.Exception);
        e.Handled = true;

        try
        {
            _host?.NotifyError(e.Exception);
        }
        catch
        {
            // Nunca dejar que el manejador de errores provoque otro error.
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _host?.Dispose();
        }
        catch (Exception ex)
        {
            Logger.Error("Error al cerrar WithNotch.", ex);
        }
        finally
        {
            _host = null;
            _mutex?.Dispose();
            _mutex = null;
        }

        base.OnExit(e);
    }
}
