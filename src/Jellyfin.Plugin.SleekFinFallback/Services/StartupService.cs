using System.Reflection;
using System.Runtime.Loader;
using Jellyfin.Plugin.SleekFinFallback.Helpers;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace Jellyfin.Plugin.SleekFinFallback.Services;

/// <summary>Registers the index.html transformation with the File Transformation plugin at startup.</summary>
public sealed class StartupService : IScheduledTask
{
    private static readonly Guid IndexHtmlTransformationId = Guid.Parse("cb3feabf-5f62-4fba-afe8-5116c01630d6");
    private readonly ILogger<StartupService> _logger;

    public StartupService(ILogger<StartupService> logger)
    {
        _logger = logger;
    }

    public string Name => "SleekFin Fallback Startup";

    public string Key => "Jellyfin.Plugin.SleekFinFallback.Startup";

    public string Description => "Registers SleekFin Fallback with Jellyfin Web.";

    public string Category => "Startup Services";

    public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            Assembly? fileTransformationAssembly = AssemblyLoadContext.All
                .SelectMany(context => context.Assemblies)
                .FirstOrDefault(assembly => assembly.GetName().Name?.Contains(".FileTransformation", StringComparison.Ordinal) == true);

            if (fileTransformationAssembly is null)
            {
                _logger.LogWarning("SleekFin Fallback requires the File Transformation plugin.");
                return Task.CompletedTask;
            }

            Type? pluginInterfaceType = fileTransformationAssembly.GetType("Jellyfin.Plugin.FileTransformation.PluginInterface");
            MethodInfo? registerTransformation = pluginInterfaceType?.GetMethod(
                "RegisterTransformation",
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                types: [typeof(JObject)],
                modifiers: null);

            if (registerTransformation is null)
            {
                _logger.LogWarning("SleekFin Fallback could not find File Transformation's registration method.");
                return Task.CompletedTask;
            }

            var registration = new JObject
            {
                ["id"] = IndexHtmlTransformationId,
                ["fileNamePattern"] = "index.html",
                ["callbackAssembly"] = GetType().Assembly.FullName,
                ["callbackClass"] = typeof(IndexHtmlPatch).FullName,
                ["callbackMethod"] = nameof(IndexHtmlPatch.IndexHtml)
            };

            registerTransformation.Invoke(null, [registration]);
            _logger.LogInformation("SleekFin Fallback registered its Jellyfin Web transformation.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "SleekFin Fallback could not register with File Transformation.");
        }

        return Task.CompletedTask;
    }

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        yield return new TaskTriggerInfo
        {
            Type = TaskTriggerInfoType.StartupTrigger
        };
    }
}
