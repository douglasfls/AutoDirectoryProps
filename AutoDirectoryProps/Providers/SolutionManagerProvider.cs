using AutoDirectoryProps.XmlModels;

namespace AutoDirectoryProps.Providers;

public interface ISolutionManagerProvider
{
    string[] LocateCsprojFilesFromSolution(string solutionPath);
    ErrorOr<string> GetSolutionFile(string solution);
}

public class SolutionManagerProvider : ISolutionManagerProvider
{
    private readonly IDirectoryProvider _directoryProvider;
    private readonly IFileProvider _fileProvider;

    public SolutionManagerProvider(
        IDirectoryProvider directoryProvider,
        IFileProvider fileProvider)
    {
        _directoryProvider = directoryProvider;
        _fileProvider = fileProvider;
    }

    private bool IsSolution(string path) =>
        path.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) ||
        path.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase);

    public string[] LocateCsprojFilesFromSolution(string solutionPath)
    {
        if (solutionPath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
        {
            var slnxContent = _fileProvider.ReadAllText(solutionPath);
            var solution = Solution.Load(slnxContent);
            return solution
                .Folder
                .SelectMany(p => p.Project.Select(o => Path.Combine(Path.GetDirectoryName(solutionPath), o.Path)))
                .ToArray();
        }

        var slnContent = _fileProvider.ReadAllLines(solutionPath);
        var projectLines = slnContent
            .Where(line => line.StartsWith("Project(", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var csprojPaths = projectLines
            .Select(line => line.Split('=')[1].Split(',')[1].Trim().Trim('"'))
            .Where(path => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            .Select(path => Path.Combine(Path.GetDirectoryName(solutionPath), Path.Combine(path.Split('\\'))))
            .ToArray();
        return csprojPaths;
    }

    public ErrorOr<string> GetSolutionFile(string solution)
    {
        if (string.IsNullOrEmpty(solution))
        {
            var slnFiles = _directoryProvider.GetFiles(Environment.CurrentDirectory, "*.sln")
                .Union(Directory.GetFiles(Environment.CurrentDirectory, "*.slnx"))
                .ToArray();
            switch (slnFiles.Length)
            {
                case 0:
                    return Error.NotFound("NoSolution", "No solution file found in the current directory.");
                case > 1:
                    return Error.Conflict("MultipleSolutions",
                        "Multiple solution files found. Please specify one using the -s option.");
                default:
                    return slnFiles[0];
            }
        }

        var fullPath = Path.GetFullPath(solution);
        if (!IsSolution(fullPath))
        {
            return Error.Validation("InvalidFile", "The specified file is not a solution file.");
        }

        if (!File.Exists(fullPath))
        {
            return Error.NotFound("FileNotFound", "The specified file does not exist.");
        }

        return fullPath;
    }
}