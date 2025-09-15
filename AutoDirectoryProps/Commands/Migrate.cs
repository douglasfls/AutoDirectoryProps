using AutoDirectoryProps.Providers;

namespace AutoDirectoryProps.Commands;

public sealed class Migrate
{
    private readonly ITemplateService _templateService;
    private readonly ISolutionManagerProvider _solutionManagerProvider;
    private readonly ICsprojManagerProvider _csprojManagerProvider;

    const string DirectoryPackagesFileName = "Directory.Packages.props";
    const string DirectoryBuildFileName = "Directory.Build.props";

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
                _templateService.CreateFiles(solutionDirectory, DirectoryBuildFileName, force);
                _templateService.CreateFiles(solutionDirectory, DirectoryPackagesFileName, force);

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
                
                ctx.Status("Setup Build Props...");
                var projectCommons = csprojFilePaths.Select(p => _csprojManagerProvider.GetCommonAttributes(p));
                var commonAttributes = projectCommons
                    .SelectMany(p => p)
                    .Where(p => !string.IsNullOrEmpty(p.Value))
                    .GroupBy(p => p.PropertyName)
                    .Where(p => p.Count() == projectCommons.Count())
                    .Select(p=>p.First())
                    .ToArray();
                
                _templateService.AddOrUpdateBuildPropertyGroup(solutionDirectory, DirectoryBuildFileName, commonAttributes);
                _csprojManagerProvider.RemoveCommonAttributesFromProjects(csprojFilePaths, commonAttributes);
                
                ctx.Status("Resolving package versions...");
                var allReferences = references.SelectMany(p => p.Value).ToArray();
                ResolvePackageVersions(allReferences, solutionDirectory, csprojFilePaths);

                ctx.Status("Clean Backups...");
                CleanBackups(autoClean, solutionPath);
            });

    private void ResolvePackageVersions(Reference[] allReferences, string solutionDirectory, string[] csprojFilePaths)
    {
        if(allReferences.All(p=> string.IsNullOrEmpty(p.Version)))
        {
            AnsiConsole.MarkupLine("[yellow]No package versions found to migrate.[/]");
            return;
        }
        
        if (_csprojManagerProvider.HasConflict(allReferences))
            allReferences = RequestUserToResolveConflicts(allReferences);

        _templateService.AddOrUpdateReferences(solutionDirectory, DirectoryPackagesFileName, allReferences);
        foreach (var csprojPath in csprojFilePaths)
        {
            _csprojManagerProvider.CleanVersions(csprojPath);
        }
    }

    private void CleanBackups(bool autoClean, ErrorOr<string> solutionPath)
    {
        if (!autoClean) return;
        _csprojManagerProvider.CleanBackup(solutionPath.Value);
    }

    private static Reference[] RequestUserToResolveConflicts(Reference[] allReferences)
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
                .Where(p=> !string.IsNullOrEmpty(p.Version))
                .GroupBy(p => p.Name)
                .Select(g =>
                {
                    var existingVersions = g.Select(p => p.Version).Distinct();
                    if(existingVersions.Count() == 1)
                        return new Reference(g.Key, existingVersions.First());
                    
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