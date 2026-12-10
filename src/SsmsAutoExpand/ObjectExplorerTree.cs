using System.Reflection;
using System.Windows.Forms;
using Microsoft.SqlServer.Management.Common;
using Microsoft.SqlServer.Management.UI.VSIntegration.ObjectExplorer;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Threading;
using Task = System.Threading.Tasks.Task;
using WinFormsTimer = System.Windows.Forms.Timer;

namespace SsmsAutoExpand;

internal sealed class ObjectExplorerTree
{
    private const string ServerUrnPath = "Server";
    private const string DatabasesFolderUrnPath = "Server/DatabasesFolder";
    private const string DatabaseUrnPath = "Server/Database";
    private const string TablesFolderUrnPath = "Server/Database/UserTablesFolder";

    private const int AttachAttempts = 60;
    private static readonly TimeSpan AttachRetryInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan ExpandTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ExpandPollInterval = TimeSpan.FromMilliseconds(100);

    private readonly TreeView treeView;
    private readonly JoinableTaskFactory joinableTaskFactory;
    private readonly OutputLog log;
    private readonly HashSet<TreeNode> knownServers = [];
    private readonly WinFormsTimer newServerPoll = new() { Interval = 500 };

    private ObjectExplorerTree(TreeView treeView, JoinableTaskFactory joinableTaskFactory, OutputLog log)
    {
        this.treeView = treeView;
        this.joinableTaskFactory = joinableTaskFactory;
        this.log = log;
        treeView.AfterSelect += OnAfterSelect;
        newServerPoll.Tick += OnNewServerPollTick;
    }

    public event Action<TreeNode>? ServerConnected;

    public event Action? UserSelectedNode;

    public static async Task<ObjectExplorerTree?> TryAttachAsync(AsyncPackage package, OutputLog log, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < AttachAttempts; attempt++)
        {
            await package.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            if (await package.GetServiceAsync(typeof(IObjectExplorerService)) is { } service && FindTreeView(service) is { } treeView)
            {
                return new ObjectExplorerTree(treeView, package.JoinableTaskFactory, log);
            }

            await Task.Delay(AttachRetryInterval, cancellationToken);
        }

        return null;
    }

    public void Start()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        newServerPoll.Start();
    }

    public string GetServerName(TreeNode server) => NodeInformationOf(server)?.Name ?? server.Text;

    public string? GetRequestedDatabase(TreeNode server) =>
        (NodeInformationOf(server)?.Connection as SqlConnectionInfo)?.DatabaseName is { Length: > 0 } name ? name : null;

    public TreeNode? FindDatabasesFolder(TreeNode server) => FindChild(server, DatabasesFolderUrnPath);

    public TreeNode? FindTablesFolder(TreeNode database) => FindChild(database, TablesFolderUrnPath);

    public IReadOnlyList<(string Name, TreeNode Node)> GetUserDatabases(TreeNode databasesFolder) =>
        databasesFolder.Nodes.Cast<TreeNode>()
            .Select(node => (Information: NodeInformationOf(node), Node: node))
            .Where(candidate => candidate.Information?.UrnPath == DatabaseUrnPath)
            .Select(candidate => (candidate.Information!.Name, candidate.Node))
            .ToList();

    public async Task ExpandAsync(TreeNode node, CancellationToken cancellationToken)
    {
        await joinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        node.Expand();
        var deadline = DateTime.UtcNow + ExpandTimeout;
        while (!IsLoaded(node))
        {
            if (node.TreeView is null)
            {
                throw new ServerDisconnectedException();
            }

            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException($"'{node.Text}' did not finish loading within {ExpandTimeout.TotalSeconds:0} seconds.");
            }

            await Task.Delay(ExpandPollInterval, cancellationToken);
            await joinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        }
    }

    public void Select(TreeNode node)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        treeView.SelectedNode = node;
        node.EnsureVisible();
    }

    private static TreeView? FindTreeView(object service)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        for (var type = service.GetType(); type is not null; type = type.BaseType)
        {
            foreach (var property in type.GetProperties(flags))
            {
                if (typeof(TreeView).IsAssignableFrom(property.PropertyType)
                    && property.GetIndexParameters().Length == 0
                    && ReadOrNull(() => property.GetValue(service)) is TreeView propertyTree)
                {
                    return propertyTree;
                }
            }

            foreach (var field in type.GetFields(flags))
            {
                if (typeof(TreeView).IsAssignableFrom(field.FieldType) && ReadOrNull(() => field.GetValue(service)) is TreeView fieldTree)
                {
                    return fieldTree;
                }
            }
        }

        return null;
    }

    private static object? ReadOrNull(Func<object?> read)
    {
        try
        {
            return read();
        }
        catch (TargetInvocationException)
        {
            return null;
        }
    }

    private static bool IsLoaded(TreeNode node) =>
        node is not LazyNode { Expanding: true }
        && node.Nodes.Cast<TreeNode>().All(child => NodeInformationOf(child) is not null);

    private static TreeNode? FindChild(TreeNode parent, string urnPath) =>
        parent.Nodes.Cast<TreeNode>().FirstOrDefault(child => NodeInformationOf(child)?.UrnPath == urnPath);

    private static INodeInformation? NodeInformationOf(TreeNode node) =>
        (node as IServiceProvider)?.GetService(typeof(INodeInformation)) as INodeInformation;

    private void OnNewServerPollTick(object? sender, EventArgs e)
    {
        try
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            knownServers.RemoveWhere(server => server.TreeView is null);
            foreach (TreeNode node in treeView.Nodes)
            {
                if (NodeInformationOf(node)?.UrnPath == ServerUrnPath && knownServers.Add(node))
                {
                    ServerConnected?.Invoke(node);
                }
            }
        }
        catch (Exception ex)
        {
            newServerPoll.Stop();
            log.Write($"watching for connections failed, extension inactive: {ex.GetType().Name} {ex.Message}");
        }
    }

    private void OnAfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (e.Action != TreeViewAction.Unknown)
        {
            UserSelectedNode?.Invoke();
        }
    }
}
