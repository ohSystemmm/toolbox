$ErrorActionPreference = "Stop"
$projectPath = Join-Path $PSScriptRoot "src\Toolbox.Cli\Toolbox.Cli.csproj"
dotnet run --project $projectPath -- @args
