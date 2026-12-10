using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Threading;
using Task = System.Threading.Tasks.Task;

namespace SsmsAutoExpand;

internal sealed class AutoExpander
{
    private readonly ObjectExplorerTree tree;
    private readonly OutputLog log;
    private readonly JoinableTaskFactory joinableTaskFactory;
    private CancellationTokenSource userInteraction = new();

    public AutoExpander(ObjectExplorerTree tree, OutputLog log, JoinableTaskFactory joinableTaskFactory)
    {
        this.tree = tree;
        this.log = log;
        this.joinableTaskFactory = joinableTaskFactory;
        tree.ServerConnected += server => joinableTaskFactory.RunAsync(() => RunAsync(server)).FileAndForget("SsmsAutoExpand/Run");
        tree.UserSelectedNode += CancelRunningExpansions;
    }

    private void CancelRunningExpansions()
    {
        var interrupted = userInteraction;
        userInteraction = new CancellationTokenSource();
        interrupted.Cancel();
    }

    private async Task RunAsync(TreeNode server)
    {
        var stopwatch = Stopwatch.StartNew();
        var cancellationToken = userInteraction.Token;
        var serverName = server.Text;
        string outcome;

        await joinableTaskFactory.SwitchToMainThreadAsync();

        try
        {
            serverName = tree.GetServerName(server);
            outcome = await ExpandToTablesAsync(server, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            outcome = "aborted: user interaction";
        }
        catch (TimeoutException)
        {
            outcome = "aborted: timeout";
        }
        catch (ServerDisconnectedException)
        {
            outcome = "aborted: disconnected";
        }
        catch (Exception ex)
        {
            outcome = $"error: {ex.GetType().Name} {ex.Message}";
        }

        log.Write($"{serverName}: {outcome} in {stopwatch.ElapsedMilliseconds} ms");
    }

    private async Task<string> ExpandToTablesAsync(TreeNode server, CancellationToken cancellationToken)
    {
        await tree.ExpandAsync(server, cancellationToken);
        var databasesFolder = tree.FindDatabasesFolder(server)
            ?? throw new InvalidOperationException("Databases folder not found");
        await tree.ExpandAsync(databasesFolder, cancellationToken);

        var userDatabases = tree.GetUserDatabases(databasesFolder);
        var requestedDatabase = tree.GetRequestedDatabase(server);
        var chosen = DatabaseSelector.Select(requestedDatabase, [.. userDatabases.Select(database => database.Name)]);
        if (chosen is null)
        {
            return requestedDatabase is null
                ? $"stopped at Databases: {userDatabases.Count} user databases"
                : $"stopped at Databases: '{requestedDatabase}' not found";
        }

        var databaseNode = userDatabases.First(database => database.Name == chosen).Node;
        await tree.ExpandAsync(databaseNode, cancellationToken);
        var tablesFolder = tree.FindTablesFolder(databaseNode)
            ?? throw new InvalidOperationException($"Tables folder not found in '{chosen}'");
        await tree.ExpandAsync(tablesFolder, cancellationToken);

        await joinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        tree.Select(tablesFolder);
        return $"expanded {chosen}/Tables";
    }
}
