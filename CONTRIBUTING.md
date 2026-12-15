# Contributing

## Prerequisites

Install the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0), the version `global.json` pins.
Install [Docker](https://docs.docker.com/get-docker/) if you want to run `port`
against a local Docker daemon.

## Building and testing

```bash
dotnet build port.slnx
dotnet test --project tests/port.Tests
dotnet run --project src/port -- list
dotnet csharpier format .
```

Release builds produce a single-file executable (`PublishSingleFile` is enabled
in `src/port/port.csproj` when `Configuration` is `Release`).

The tests in `tests/port.Tests` cover what runs without Docker: loading, migrating and merging the configuration and Compose files, image and container naming, orchestrator behavior, secret masking and the MCP tool wrappers.

Check commands that call Docker by running the ones your change touches against a local Docker daemon.

## Repository layout

- `src/port/`: the entry point, dependency injection and command registration.
- `src/port.Core/`: configuration and Compose loading, and the Docker queries, commands and orchestrators the CLI and the MCP server share.
- `src/port.Cli/`: the command handlers and interactive pickers.
- `src/port.Mcp/`: the Model Context Protocol server and its tools.
- `tests/port.Tests/`: the xUnit tests, which run without Docker.
- `docs/`: [commands](docs/commands.md), [configuration](docs/configuration.md) and the [MCP server](docs/mcp.md).
- `port.slnx`, `Directory.Build.props`, `Directory.Packages.props`: the solution, and the build settings and package versions its projects share.

## Releases

Publishing a GitHub release runs `.github/workflows/publish.yaml`.
It runs the checks of `ci.yml` first.
Then it builds a self-contained single-file `win-x64` binary, stamped with the version from the release tag.
It attaches `port-<tag>-win-x64.zip`, `port.exe` and a `SHA256SUMS` file to the release.
Once the build is attached, `winget.yml` submits it to winget.
The Scoop manifest in the maple bucket picks up the new release by itself.

## Pull requests

Pull requests are welcome.
Keep each one to one topic, and check your change against a local Docker daemon before you open the pull request.
Enable the pre-commit hook once per clone with `git config core.hooksPath .githooks`: it formats the staged C# with CSharpier.
