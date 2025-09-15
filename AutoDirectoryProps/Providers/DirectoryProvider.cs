namespace AutoDirectoryProps.Providers;

public interface IDirectoryProvider
{
    string[] GetFiles(string directoryPath, string searchPattern);
    string[] GetFiles(string directoryPath, string searchPattern, bool recursive);
}

public sealed class DirectoryProvider : IDirectoryProvider
{
    public string[] GetFiles(string directoryPath, string searchPattern)
        => Directory.GetFiles(directoryPath, searchPattern);

    public string[] GetFiles(string directoryPath, string searchPattern, bool recursive)
        => Directory.GetFiles(directoryPath, searchPattern,
            recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);
}