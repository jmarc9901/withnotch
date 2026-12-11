using Microsoft.Win32;

namespace WithNotch.Infrastructure;

/// <summary>Alta/baja de WithNotch en el arranque de Windows (HKCU, sin privilegios).</summary>
public sealed class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "WithNotch";

    public string Command
    {
        get
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exe))
            {
                return string.Empty;
            }

            return $"\"{exe}\"";
        }
    }

    public bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: false);
            return key?.GetValue(ValueName) is string value && value.Length > 0;
        }
        catch (Exception ex)
        {
            Logger.Warn($"No se pudo leer el arranque automático: {ex.Message}");
            return false;
        }
    }

    public bool SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKey);

            if (enabled)
            {
                var command = Command;
                if (string.IsNullOrEmpty(command))
                {
                    return false;
                }

                key.SetValue(ValueName, command, RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }

            return true;
        }
        catch (Exception ex)
        {
            Logger.Error("No se pudo modificar el arranque automático.", ex);
            return false;
        }
    }
}
