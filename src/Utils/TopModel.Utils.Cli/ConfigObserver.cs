using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using Spectre.Console;
using YamlDotNet.Core;

namespace TopModel.Utils.Cli;

#pragma warning disable MA0048
public interface IConfigObserver : IDisposable
{
    Task Start(CancellationToken ct);
}

public class ConfigObserver<TConfig, TFileChecker, TWorker>(
    FileInfo configInfo,
    TFileChecker fileChecker,
    LoggerProvider loggerProvider,
    bool watchMode,
    bool parallelMode,
    int configIndex,
    Action<TWorker>? configurator = null,
    Action<TWorker>? onDispose = null,
    Action? onRestart = null,
    Action<FileInfo, Exception?>? onConfigLoaded = null
) : IConfigObserver
    where TConfig : ConfigBase
    where TFileChecker : AbstractFileChecker<TConfig>
    where TWorker : TopModelWorker<TConfig, TFileChecker>, new()
{
    private readonly MemoryCache fsCache = new(new MemoryCacheOptions());
    private FileSystemWatcher? ConfigWatcher;
    private TWorker? Worker;

    /// <summary>
    /// Vrai si le dernier lancement a échoué (config invalide, ou erreur inattendue sans console pour l'afficher).
    /// </summary>
    private bool _runError;

    private CancellationTokenSource? ctsWorker;

    public bool HasError => _runError || (Worker?.HasError ?? true);

    public bool NoLog { get; set; }

    /// <inheritdoc cref="IDisposable.Dispose" />
    public void Dispose()
    {
        ctsWorker?.Dispose();
        if (Worker != null)
        {
            onDispose?.Invoke(Worker);
            Worker.Dispose();
        }
        ConfigWatcher?.Dispose();
        fsCache.Dispose();
    }

    /// <inheritdoc cref="IConfigObserver.Start" />
    public async Task Start(CancellationToken ct)
    {
        if (watchMode)
        {
            StartWatchConfig(ct);
        }

        await Run(ct);
    }

    private async Task Restart(CancellationToken ct)
    {
        if (ctsWorker != null)
        {
            await ctsWorker.CancelAsync();
        }

        if (Worker != null)
        {
            await Worker.WaitForFinished(ct);
            onDispose?.Invoke(Worker);
            Worker.Dispose();

            // Si le prochain lancement échoue avant de créer un worker (config invalide), il ne faut pas
            // qu'un redémarrage ultérieur tente de réutiliser ce worker déjà libéré.
            Worker = null;
        }

        if (!NoLog)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.LogConfig(configInfo.FullName, configIndex, changed: true);
        }

        await Run(ct);
        onRestart?.Invoke();
    }

    private async Task Run(CancellationToken ct)
    {
        ctsWorker?.Dispose();
        ctsWorker = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _runError = false;

        try
        {
            fileChecker.CheckConfigFile(configInfo.FullName);
            using (var text = configInfo.OpenText())
            {
                var config = fileChecker
                    .DeserializeConfig(await text.ReadToEndAsync(ctsWorker.Token))
                    .Init(configInfo.DirectoryName!);
                Worker = new TWorker
                {
                    Config = (TConfig)config,
                    ConfigFullName = configInfo.FullName,
                    ConfigDirectoryName = configInfo.DirectoryName!,
                    ConfigIndex = configIndex,
                    LoggerProvider = loggerProvider,
                    FileChecker = fileChecker,
                    WatchMode = watchMode,
                    ParallelMode = parallelMode,
                };
            }

            onConfigLoaded?.Invoke(configInfo, null);
            configurator?.Invoke(Worker);
            Worker.Init();
            await Worker.Run(ctsWorker.Token);
        }
        catch (Exception e) when (e is LegitException or YamlException)
        {
            // Config invalide (schéma ou syntaxe YAML) : on le signale sans interrompre le processus,
            // la config sera relancée à sa prochaine modification en mode watch.
            _runError = true;
            onConfigLoaded?.Invoke(configInfo, e);
            if (!NoLog)
            {
                AnsiConsole.MarkupLine($"[red]{e.Message.EscapeMarkup()}[/]");
            }
        }
        catch (Exception e) when (NoLog && e is not OperationCanceledException)
        {
            // Sans console (language server), une erreur inattendue ne doit pas faire échouer tout le
            // processus : on la remonte via le callback. En CLI, elle continue de remonter normalement.
            _runError = true;
            onConfigLoaded?.Invoke(configInfo, e);
        }
        catch (OperationCanceledException)
        {
            if (ct.IsCancellationRequested)
            {
                throw;
            }
        }
    }

    private void StartWatchConfig(CancellationToken ct)
    {
        var fsWatcher = new FileSystemWatcher(configInfo.DirectoryName!, configInfo.Name);
        fsWatcher.Changed += (sender, args) =>
        {
            fsCache.Set(
                args.FullPath,
                args,
                new MemoryCacheEntryOptions()
                    .AddExpirationToken(
                        new CancellationChangeToken(new CancellationTokenSource(TimeSpan.FromMilliseconds(500)).Token)
                    )
                    .RegisterPostEvictionCallback(
                        async (k, v, r, a) =>
                        {
                            if (r != EvictionReason.TokenExpired)
                            {
                                return;
                            }

                            // Callback "async void" : une exception non gérée ici tuerait le processus.
                            try
                            {
                                await Restart(ct);
                            }
                            catch (OperationCanceledException) when (ct.IsCancellationRequested)
                            {
                                // Arrêt demandé.
                            }
                            catch (Exception e)
                            {
                                onConfigLoaded?.Invoke(configInfo, e);
                                if (!NoLog)
                                {
                                    AnsiConsole.MarkupLine($"[red]{e.ToString().EscapeMarkup()}[/]");
                                }
                            }
                        }
                    )
            );
        };
        fsWatcher.IncludeSubdirectories = true;
        fsWatcher.EnableRaisingEvents = true;
        ConfigWatcher = fsWatcher;
    }
}
