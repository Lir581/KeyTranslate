using KeyTranslate.Core;
using KeyTranslate.Core.Platform;
using Microsoft.Win32;

namespace KeyTranslate.Platform.Windows;

internal sealed class WindowsStartupRegistration : IStartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "KeyTranslate";

    public bool IsSupported => true;

    public void Apply(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey)
                ?? throw new UserFacingException("Could not access the Windows startup settings.");
            if (enabled)
            {
                if (Environment.ProcessPath is not { Length: > 0 } exe)
                    throw new UserFacingException("Could not determine the KeyTranslate executable path.");
                key.SetValue(ValueName, $"\"{exe}\" --tray", RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            throw new UserFacingException($"Could not change the Windows startup setting: {e.Message}", e);
        }
    }
}
