using Microsoft;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Task = System.Threading.Tasks.Task;

namespace SsmsAutoExpand;

internal sealed class OutputLog
{
    private static readonly Guid PaneGuid = new("8db6eb94-68b9-457b-8816-6b5185124674");

    private readonly IVsOutputWindowPane pane;

    private OutputLog(IVsOutputWindowPane pane) => this.pane = pane;

    public static async Task<OutputLog> CreateAsync(AsyncPackage package, CancellationToken cancellationToken)
    {
        await package.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var outputWindow = await package.GetServiceAsync(typeof(SVsOutputWindow)) as IVsOutputWindow;
        Assumes.Present(outputWindow);
        var paneGuid = PaneGuid;
        outputWindow.CreatePane(ref paneGuid, "SSMS AutoExpand", fInitVisible: 1, fClearWithSolution: 0);
        outputWindow.GetPane(ref paneGuid, out var pane);
        return new OutputLog(pane);
    }

    public void Write(string message)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        pane.OutputStringThreadSafe($"{DateTime.Now:HH:mm:ss} {message}{Environment.NewLine}");
    }
}
