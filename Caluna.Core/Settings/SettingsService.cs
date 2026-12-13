using System.Diagnostics;
using System.Text.Json;
using Caluna.Core.Infrastructure;
using Caluna.Core.Models;

namespace Caluna.Core.Settings;

/// <summary>
/// 基于 JSON 文件的设置服务，写入采用“临时文件 + 替换”的方式避免半截文件。
/// </summary>
public sealed class SettingsService : ISettingsService
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _path;

    public SettingsService(string? path = null)
    {
        _path = path ?? AppPaths.SettingsFile;
    }

    public AppSettings Settings { get; private set; } = AppSettings.CreateDefault();

    public string SettingsPath => _path;

    public event EventHandler<SettingsChangedEventArgs>? Changed;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Settings = await ReadFromDiskAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await WriteToDiskAsync(Settings, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task UpdateAsync(Action<AppSettings> mutate, CancellationToken cancellationToken = default)
    {
        AppSettings previous;
        AppSettings current;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            previous = Settings.Clone();
            var draft = Settings.Clone();
            mutate(draft);
            draft.Normalize();
            Settings = draft;
            current = Settings.Clone();
            await WriteToDiskAsync(Settings, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }

        Changed?.Invoke(this, new SettingsChangedEventArgs(previous, current));
    }

    public async Task ResetAsync(CancellationToken cancellationToken = default) =>
        await UpdateAsync(settings =>
        {
            var defaults = AppSettings.CreateDefault();
            settings.Version = defaults.Version;
            settings.Appearance = defaults.Appearance;
            settings.Calendar = defaults.Calendar;
            settings.Weather = defaults.Weather;
        }, cancellationToken).ConfigureAwait(false);

    private async Task<AppSettings> ReadFromDiskAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!File.Exists(_path))
            {
                var defaults = AppSettings.CreateDefault();
                await WriteToDiskAsync(defaults, cancellationToken).ConfigureAwait(false);
                return defaults;
            }

            await using var stream = File.OpenRead(_path);
            var loaded = await JsonSerializer
                .DeserializeAsync<AppSettings>(stream, AppJson.Options, cancellationToken)
                .ConfigureAwait(false);
            return (loaded ?? AppSettings.CreateDefault()).Normalize();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Debug.WriteLine($"读取设置失败: {ex}");
            BackupCorruptFile();
            var defaults = AppSettings.CreateDefault();
            try
            {
                await WriteToDiskAsync(defaults, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception writeError)
            {
                Debug.WriteLine($"写入默认设置失败: {writeError}");
            }

            return defaults;
        }
    }

    private async Task WriteToDiskAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = _path + ".tmp";
        await using (var stream = File.Create(tempPath))
        {
            await JsonSerializer.SerializeAsync(stream, settings, AppJson.Options, cancellationToken).ConfigureAwait(false);
        }

        File.Move(tempPath, _path, overwrite: true);
    }

    private void BackupCorruptFile()
    {
        try
        {
            if (!File.Exists(_path))
            {
                return;
            }

            var backup = _path + $".corrupt-{DateTime.Now:yyyyMMddHHmmss}";
            File.Move(_path, backup, overwrite: true);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"备份损坏的设置文件失败: {ex}");
        }
    }
}
