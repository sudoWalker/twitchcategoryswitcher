using System.Security.Cryptography;
using System.IO;
using System.Text.Json;
using TwitchCategorySwitcher.Interfaces;
using TwitchCategorySwitcher.Models;

namespace TwitchCategorySwitcher.Services;

public sealed class ProtectedSettingsStore : ISettingsStore
{
    private readonly SemaphoreSlim saveGate = new(1, 1);
    private readonly string filePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "TwitchCategorySwitcher", "settings.dat");

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(filePath))
        {
            return new AppSettings();
        }

        var protectedBytes = await File.ReadAllBytesAsync(filePath, cancellationToken);
        var plaintext = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(plaintext)
                ?? throw new InvalidDataException("Settings file is empty.");
            if (settings.SchemaVersion != 1)
            {
                throw new InvalidDataException($"Unsupported settings schema: {settings.SchemaVersion}");
            }
            return settings;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        await saveGate.WaitAsync(cancellationToken);
        try
        {
            var directory = Path.GetDirectoryName(filePath)!;
            Directory.CreateDirectory(directory);
            var plaintext = JsonSerializer.SerializeToUtf8Bytes(settings);
            try
            {
                var protectedBytes = ProtectedData.Protect(plaintext, null, DataProtectionScope.CurrentUser);
                var temporaryPath = filePath + ".tmp";
                await File.WriteAllBytesAsync(temporaryPath, protectedBytes, cancellationToken);
                File.Move(temporaryPath, filePath, true);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }
        finally
        {
            saveGate.Release();
        }
    }
}
