namespace AutoDirectoryProps.Commands;

public sealed class Update
{
    [Command("update", Description = "Update Directory.Packages.props and Directory.Build.props")]
    public void Command()
    {
        AnsiConsole.MarkupLine("[yellow]Not implemented yet[/]");
    }
}