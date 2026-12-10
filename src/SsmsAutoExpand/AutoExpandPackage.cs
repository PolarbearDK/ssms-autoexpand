using System.Runtime.InteropServices;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Task = System.Threading.Tasks.Task;

namespace SsmsAutoExpand;

[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[ProvideAutoLoad(VSConstants.UICONTEXT.ShellInitialized_string, PackageAutoLoadFlags.BackgroundLoad)]
[Guid(PackageGuidString)]
public sealed class AutoExpandPackage : AsyncPackage
{
    public const string PackageGuidString = "3be304f8-113d-4b9c-b77f-ba2c5dd5b0b4";

    private const string InactiveMessage = "Object Explorer internals not found — extension inactive";

    private AutoExpander? autoExpander;

    protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
    {
        var log = await OutputLog.CreateAsync(this, cancellationToken);
        try
        {
            var tree = await ObjectExplorerTree.TryAttachAsync(this, log, cancellationToken);
            if (tree is null)
            {
                log.Write(InactiveMessage);
                return;
            }

            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            autoExpander = new AutoExpander(tree, log, JoinableTaskFactory);
            tree.Start();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.Write($"{InactiveMessage}: {ex.GetType().Name} {ex.Message}");
        }
    }
}
