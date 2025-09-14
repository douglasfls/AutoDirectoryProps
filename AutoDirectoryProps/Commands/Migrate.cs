using AutoDirectoryProps.Providers;

namespace AutoDirectoryProps.Commands;

public class Migrate
{
    private readonly ITemplateService _templateService;
    private readonly ISolutionManagerProvider _solutionManagerProvider;
    private readonly ICsprojManagerProvider _csprojManagerProvider;

    const string LatestVersionOption = "Migrate all to latest version";
    const string SelectManuallyOption = "Select versions manually";
    const string AbortMigrationOption = "Abort migration";
    
    public Migrate(ISolutionManagerProvider solutionManagerProvider, 
        ICsprojManagerProvider csprojManagerProvider,
        ITemplateService templateService)
    {
        _templateService = templateService;
        _solutionManagerProvider = solutionManagerProvider;
        _csprojManagerProvider = csprojManagerProvider;
    }

    [Command("migrate", Description = "Migrate a solution to use Directory.Packages.props and Directory.Build.props")]
    public Task Command([Option("solution", ['s'], Description = "The solution file to migrate")] string solution = "",
        [Option("force", ['f'], Description = "Force migration even if there are no changes")]
        bool force = false,
        [Option("auto-clean", ['c'], Description = "Enable or disable backup cleaning after migration")]
        bool autoClean = false)
        => AnsiConsole
            .Status()
            .StartAsync("Migrating...", async ctx =>
            {
                ctx.Spinner(Spinner.Known.Dots);
                var solutionPath = _solutionManagerProvider.GetSolutionFile(solution);
                if (solutionPath.IsError)
                {
                    AnsiConsole.MarkupLine(
                        $"[red]{string.Join(", ", solutionPath.Errors.Select(e => e.Description))}[/]");
                    return;
                }
                var solutionDirectory = Path.GetDirectoryName(solutionPath.Value)!;
                ctx.Status("Creating Directory.Build.props and Directory.Packages.props...");
                //_templateService.CreateFiles(solutionDirectory, "Directory.Build.props", force);
                _templateService.CreateFiles(solutionDirectory, "Directory.Packages.props", force);
                ctx.Status("Analyzing projects...");
                var csprojFilePaths = _solutionManagerProvider.LocateCsprojFilesFromSolution(solutionPath.Value);
                var references =
                    csprojFilePaths.Select(p => _csprojManagerProvider.GetReferences(p));

                if (references.Any(p => p.IsError))
                {
                    foreach (var error in references.Where(p => p.IsError).SelectMany(p => p.Errors))
                    {
                        AnsiConsole.MarkupLine($"[red]{error.Description}[/]");
                    }
                    return;
                }

                var allReferences = references.SelectMany(p => p.Value).ToArray();
                
                ctx.Status("Resolving package versions...");
                
                if (_csprojManagerProvider.HasConflict(allReferences))
                    allReferences = RequestUserToResolveConflicts(allReferences);
                
                foreach (var reference in allReferences)
                {
                    AnsiConsole.WriteLine(reference.ToString());
                }

                _templateService.AddOrUpdateReferences(solutionDirectory, "Directory.Packages.props", allReferences);
                foreach (var csprojPath in csprojFilePaths)
                {
                    _csprojManagerProvider.CleanVersions(csprojPath);
                }

                if (autoClean)
                {
                    _csprojManagerProvider.CleanBackup(solutionPath.Value);
                }
            });

    private Reference[] RequestUserToResolveConflicts(Reference[] allReferences)
    {
        var result = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("Conflicting package versions found. Choose an option to resolve:")
                .AddChoices(new[] { LatestVersionOption, SelectManuallyOption, AbortMigrationOption }));

        return result switch
        {
            LatestVersionOption => allReferences
                .GroupBy(p => p.Name)
                .Select(g => g.OrderByDescending(p => p.Version).First())
                .ToArray(),
            SelectManuallyOption => allReferences
                .GroupBy(p => p.Name)
                .Select(g =>
                {
                    var version = AnsiConsole.Prompt(
                        new SelectionPrompt<string>()
                            .Title($"Select version for package [green]{g.Key}[/]:")
                            .AddChoices(g.Select(p => p.Version).Distinct()));
                    return new Reference(g.Key, version);
                })
                .ToArray(),
            _ => []
        };
    }
}