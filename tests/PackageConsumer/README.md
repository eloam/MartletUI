# Package consumer

An application built from the NuGet packages of Martlet, as a user builds one. It references `MartletUI` alone and uses
what each part of the packages provides: implicit usings, `[State]` and its bindings, view builder blocks and dependency
injection. Continuous integration packs the framework and builds it on every pull request (the `Packages` job of
[ci.yml](../../.github/workflows/ci.yml)).

The project does not belong to `Martlet.sln`, and the settings of the repository do not apply to it (empty
`Directory.Build.props` and `Directory.Build.targets`): a package that misses a generator or a build rule must fail
here, not be rescued by the repository. Its [nuget.config](nuget.config) takes the packages of Martlet from
`artifacts/packages` only.

It is built with the oldest .NET SDK that the framework supports, set by its [global.json](global.json): the compiler of
that SDK must run the generators and the analyzers of the packages, which a newer version of Roslyn in them would turn
off (CS9057). The `dotnet` command chooses the SDK from the `global.json` of the current folder, so build from this folder.

## Run it locally

From the root of the repository, pack the framework, then build the application from its folder (the oldest SDK, as
continuous integration does):

```bash
dotnet pack Martlet.sln -c Release -o artifacts/packages
cd tests/PackageConsumer
dotnet build
dotnet run
```

NuGet keeps a copy of each version it restores, and a build from source is always `0.2.0-dev`: after a change to the
framework, restore into an empty folder so that the new packages are used, for example
`NUGET_PACKAGES=/tmp/martlet-nuget dotnet build`.

To check that the analyzers of the packages run, build the code that they must refuse; the build fails with MVU001:

```bash
dotnet build -p:MartletCheckAnalyzers=true
```

The application targets .NET 10. Continuous integration also builds it for .NET 11, with the newest SDK, from the root
of the repository (which has no `global.json`):

```bash
dotnet build tests/PackageConsumer -p:MartletTargetFramework=net11.0
```
