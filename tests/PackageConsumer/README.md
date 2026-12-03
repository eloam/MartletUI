# Package consumer

An application built from the NuGet packages of Martlet, as a user builds one. It references `MartletUI` alone and uses
what each part of the packages provides: implicit usings, `[State]` and its bindings, view builder blocks and dependency
injection. Continuous integration packs the framework and builds it on every pull request (the `Packages` job of
[ci.yml](../../.github/workflows/ci.yml)).

The project does not belong to `Martlet.sln`, and the settings of the repository do not apply to it (empty
`Directory.Build.props` and `Directory.Build.targets`): a package that misses a generator or a build rule must fail
here, not be rescued by the repository. Its [nuget.config](nuget.config) takes the packages of Martlet from
`artifacts/packages` only.

## Run it locally

From the root of the repository:

```bash
dotnet pack Martlet.sln -c Release -o artifacts/packages
dotnet build tests/PackageConsumer
dotnet run --project tests/PackageConsumer
```

NuGet keeps a copy of each version it restores, and a build from source is always `0.1.0-dev`: after a change to the
framework, restore into an empty folder so that the new packages are used, for example
`NUGET_PACKAGES=/tmp/martlet-nuget dotnet build tests/PackageConsumer`.

To check that the analyzers of the packages run, build the code that they must refuse; the build fails with MVU001:

```bash
dotnet build tests/PackageConsumer -p:MartletCheckAnalyzers=true
```
