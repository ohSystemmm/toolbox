@echo off
setlocal
dotnet run --project "%~dp0src\Toolbox.Cli\Toolbox.Cli.csproj" -- %*
endlocal
