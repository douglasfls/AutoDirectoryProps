using AutoDirectoryProps.Providers;

namespace AutoDirectoryProps.Commands;

public sealed class Clean
{
    private readonly ISolutionManagerProvider _solutionManagerProvider;
    private readonly ICsprojManagerProvider _csprojManagerProvider;

    public Clean(
        ISolutionManagerProvider solutionManagerProvider,
        ICsprojManagerProvider csprojManagerProvider)
    {
        _solutionManagerProvider = solutionManagerProvider;
        _csprojManagerProvider = csprojManagerProvider;
    }

    [Command("clean-backup", Description = "Clean .csproj backup packages")]
    public void Command(
        [Option("solution", ['s'], Description = "The solution file to clean")] 
        string solution = "")
    {
        var solutionPath = _solutionManagerProvider.GetSolutionFile(solution);
        if (solutionPath.IsError)
        {
            AnsiConsole.MarkupLine($"[red]{string.Join(", ", solutionPath.Errors.Select(e => e.Description))}[/]");
            return;
        }
        _csprojManagerProvider.CleanBackup(solutionPath.Value);
    }
}