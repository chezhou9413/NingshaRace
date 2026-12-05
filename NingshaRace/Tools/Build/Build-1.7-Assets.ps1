#使用 RimUnity 自带检查器核对标准资源目录、预制体类型与成员引用。
param(
    [string]$RimUnityRoot = 'E:\RimModDev\RimUnity',
    [string]$GameRoot = 'E:\steam\steamapps\common\RimWorld'
)
$ErrorActionPreference = 'Stop'
$resourceRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\1.7\Data\RimUnity'))
$inspector = Join-Path $RimUnityRoot 'Tools\bin\ShaderTool\RimUnity.ShaderTool.exe'
$runtime = Join-Path $RimUnityRoot '1.7\Assemblies\RimUnity.dll'
$references = [xml](Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\..\1.7\Source\Directory.Build.props') -Raw -Encoding UTF8)
$harmony = (Resolve-Path -LiteralPath $references.SelectSingleNode('//Reference[@Include="0Harmony"]/@HintPath').Value).Path
#检查器在预制体列表后接收附加程序集，JSON null 表示核对清单里的全部预制体。
$selection = [IO.Path]::GetTempFileName()
try {
    [IO.File]::WriteAllText($selection, 'null', [Text.UTF8Encoding]::new($false))
    & $inspector $GameRoot inspect $runtime $resourceRoot $selection $harmony
    if ($LASTEXITCODE -ne 0) { throw 'RimUnity 标准资源检查失败。' }
} finally {
    Remove-Item -LiteralPath $selection
}
Write-Host '凝砂 RimUnity 标准资源静态检查通过。'
