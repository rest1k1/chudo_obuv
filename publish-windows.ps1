$ErrorActionPreference = "Stop"

$project = Join-Path $PSScriptRoot "ChudoObuv.App\ChudoObuv.App.csproj"
$output = Join-Path $PSScriptRoot "publish\win-x64"

dotnet publish $project `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    --output $output `
    -p:PublishSingleFile=true `
    -p:EnableWindowsTargeting=true

if ($LASTEXITCODE -ne 0) {
    throw "Публикация приложения завершилась с ошибкой."
}
