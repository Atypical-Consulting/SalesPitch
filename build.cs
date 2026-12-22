#:package Isotope.DotNet
// The build of this repository (ADR 0039): CI runs `dotnet run build.cs -- test publish`.
// Run it with no target to list them.
using Isotope;

return await new RepoBuild(args).Run();

internal partial class RepoBuild(string[] args) : IsotopeBuild(args)
{
    private const string Solution = "SalesPitch.sln";

    private string Configuration => Option("Release"); // --configuration

    [Target]
    private Cmd Restore() => DotNet.Restore(Solution);

    [Target, After(nameof(Restore))]
    private Cmd Compile() => DotNet.Build(Solution, Configuration, noRestore: true);

    // Not run by CI: it reports whatever departs from .editorconfig.
    [Target, After(nameof(Restore))]
    private Cmd VerifyFormat() => new("dotnet", "format", Solution, "--verify-no-changes", "--no-restore");

    [Target, After(nameof(Compile))]
    private Cmd Test() => DotNet.Test(Solution, Configuration, noBuild: true);

    // The CLI as one self-contained file per platform. After Test: each publish restores for its own
    // runtime, which rewrites the obj/ that Test reads.
    [Target, After(nameof(Test))]
    private Cmd[] Publish() => [PublishFor("osx-x64"), PublishFor("linux-x64"), PublishFor("win-x64")];

    private Cmd PublishFor(string runtime) => DotNet.Publish("src/SalesPitch", Configuration, output: $"artifacts/publish/{runtime}",
        extra: ["-r", runtime, "--self-contained", "-p:PublishSingleFile=true"]);
}
