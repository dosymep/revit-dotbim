using Build.Helpers;
using Build.Options;
using Build.Versioning;

using Microsoft.Extensions.Options;

using ModularPipelines;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.Git;

namespace Build.Modules;

[DependsOn<RestoreModule>]
public sealed class BuildModule : Module {
    private readonly BuildOptions _options;
    private readonly BuildVersionFactory _versions;

    public BuildModule(IOptions<BuildOptions> options, BuildVersionFactory versions) {
        _options = options.Value;
        _versions = versions;
    }

    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken) {
        GitRepositoryInfo git = await context.Tools.Git.Information.GetRequiredInfoAsync(cancellationToken);

        foreach(string revitVersion in _options.RevitVersions) {
            await BuildProjectAsync(context, git, revitVersion, cancellationToken);
        }
    }

    private async Task BuildProjectAsync(
        IModuleContext context,
        GitRepositoryInfo git,
        string revitVersion,
        CancellationToken cancellationToken) {
        string outputDirectory = _options.GetOutputDirectory(revitVersion);
        if(Directory.Exists(outputDirectory)) {
            Directory.Delete(outputDirectory, recursive: true);
        }

        await context.Tools.DotNet.BuildAsync(
            new DotNetBuildOptions {
                ProjectSolution = _options.ProjectPath,
                Configuration = _options.Configuration,
                NoRestore = false,
                NoIncremental = true,
                Arguments = ["--force"],
                Properties = [
                    ("RevitVersion", revitVersion),
                    ("OutputPath", FileSystemHelpers.EnsureTrailingSlash(outputDirectory)),
                    .._versions.PropertiesFor(git, revitVersion),
                ]
            },
            cancellationToken: cancellationToken);
    }
}
