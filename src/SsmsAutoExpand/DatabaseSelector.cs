namespace SsmsAutoExpand;

public static class DatabaseSelector
{
    public static string? Select(string? requestedDatabase, IReadOnlyList<string> userDatabases)
    {
        if (!string.IsNullOrWhiteSpace(requestedDatabase))
        {
            return userDatabases.FirstOrDefault(name => string.Equals(name, requestedDatabase, StringComparison.OrdinalIgnoreCase));
        }

        return userDatabases.Count == 1 ? userDatabases[0] : null;
    }
}
