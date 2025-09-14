namespace AutoDirectoryProps.Providers;

public interface IFileProvider
{
    string[] ReadAllLines(string path);
    void WriteAllText(string path, string content);
    bool Exists(string path);
    string ReadAllText(string path);
    void Delete(string path);
    void Copy(string from, string to, bool @override = false);
}

public sealed class FileProvider : IFileProvider
{
    public string[] ReadAllLines(string path) => File.ReadAllLines(path);
    public void WriteAllText(string path, string content) => File.WriteAllText(path, content);
    public bool Exists(string path) => File.Exists(path);
    public string ReadAllText(string path) => File.ReadAllText(path);
    public void Delete(string path) => File.Delete(path);
    public void Copy(string from, string to, bool @override = false) => File.Copy(from, to, @override);
}