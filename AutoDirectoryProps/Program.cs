using AutoDirectoryProps.Commands;
using AutoDirectoryProps.Providers;

var builder = CoconaLiteApp.CreateBuilder();

builder.Services.AddTransient<ISolutionManagerProvider, SolutionManagerProvider>();
builder.Services.AddTransient<ICsprojManagerProvider, CsprojManagerProvider>();
builder.Services.AddTransient<ITemplateService, TemplateService>();
builder.Services.AddTransient<IDirectoryProvider, DirectoryProvider>();
builder.Services.AddTransient<IFileProvider, FileProvider>();

var app = builder.Build();

app.AddCommands<Migrate>();
app.AddCommands<Update>();
app.AddCommands<Clean>();
app.AddCommands<Restore>();

await app.RunAsync();