using AutoDirectoryProps.Providers;

namespace AutoDirectoryProps.Commands;

public sealed class Restore
{
    private readonly ISolutionManagerProvider _solutionManagerProvider;
    private readonly IFileProvider _fileProvider;

    public Restore(ISolutionManagerProvider solutionManagerProvider,
        IFileProvider fileProvider)
    {
        _solutionManagerProvider = solutionManagerProvider;
        _fileProvider = fileProvider;
    }
    
    [Command("restore-backup", Description = "Restore .csproj files from backups")]
    public void Command(
        [Option("solution", ['s'], Description = "The solution file to restore")]
        string solution = "")
    {
        var solutionPath = _solutionManagerProvider.GetSolutionFile(solution);
        if (solutionPath.IsError)
        {
            AnsiConsole.MarkupLine($"[red]{string.Join(", ", solutionPath.Errors.Select(e => e.Description))}[/]");
            return;
        }
        var csprojFilesFromSolution = _solutionManagerProvider.LocateCsprojFilesFromSolution(solutionPath.Value);
        foreach (var csprojFile in csprojFilesFromSolution)
        {
            var backupFile = $"{csprojFile}.backup";
            if (_fileProvider.Exists(backupFile))
            {
                _fileProvider.Copy(backupFile, csprojFile, true);
                AnsiConsole.MarkupLine($"[green]Restored[/] {Path.GetFileName(csprojFile)} from backup.");
            }
            else
            {
                AnsiConsole.MarkupLine($"[yellow]No backup found for[/] {Path.GetFileName(csprojFile)}.");
            }
        }
    }
}