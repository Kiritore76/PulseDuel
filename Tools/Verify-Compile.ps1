param([string]$UnityData = 'D:\Unity\Hub\6000.6.10f1\Editor\Data')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
Push-Location $projectRoot
try {
    New-Item -ItemType Directory -Force .codex-checks | Out-Null
    $compiler = Get-ChildItem "$UnityData\DotNetSdk\sdk" -Recurse -Filter csc.dll | Select-Object -First 1 -ExpandProperty FullName
    if (!$compiler) { throw 'Unity Roslyn compiler not found.' }
    $references = @("$UnityData\NetStandard\ref\2.1.0\netstandard.dll") +
        @(Get-ChildItem "$UnityData\Managed\UnityEngine" -Filter '*.dll' | ForEach-Object FullName) +
        @((Resolve-Path Library\ScriptAssemblies\Unity.InputSystem.dll).Path,
          (Resolve-Path Library\ScriptAssemblies\UnityEngine.UI.dll).Path,
          (Resolve-Path Library\ScriptAssemblies\Unity.RenderPipelines.Core.Runtime.dll).Path,
          (Resolve-Path Library\ScriptAssemblies\Unity.RenderPipelines.Universal.Runtime.dll).Path)
    $argsBase = @('-nologo', '-target:library', '-nostdlib+', '-langversion:latest', '-warnaserror+')
    $runtimeArgs = $argsBase + @('-out:.codex-checks/PulseDuel.Runtime.dll') +
        @($references | ForEach-Object { '-r:"' + $_ + '"' }) +
        @(Get-ChildItem Assets\Scripts -Recurse -Filter '*.cs' | ForEach-Object { '"' + $_.FullName + '"' })
    $runtimeArgs | Set-Content -Encoding utf8 .codex-checks\runtime.rsp
    & "$UnityData\NetCoreRuntime\dotnet.exe" $compiler '@.codex-checks/runtime.rsp' 2>&1 | Tee-Object .codex-checks\runtime-compile.log
    if ($LASTEXITCODE -ne 0) { throw 'Runtime compilation failed.' }
    $editorReferences = $references + @((Resolve-Path .codex-checks\PulseDuel.Runtime.dll).Path) +
        @(Get-ChildItem "$UnityData\Managed" -Filter 'UnityEditor.*.dll' | ForEach-Object FullName)
    $editorArgs = $argsBase + @('-out:.codex-checks/PulseDuel.Editor.dll') +
        @($editorReferences | ForEach-Object { '-r:"' + $_ + '"' }) +
        @(Get-ChildItem Assets\Editor -Recurse -Filter '*.cs' | ForEach-Object { '"' + $_.FullName + '"' })
    $editorArgs | Set-Content -Encoding utf8 .codex-checks\editor.rsp
    & "$UnityData\NetCoreRuntime\dotnet.exe" $compiler '@.codex-checks/editor.rsp' 2>&1 | Tee-Object .codex-checks\editor-compile.log
    if ($LASTEXITCODE -ne 0) { throw 'Editor compilation failed.' }
    'PASS: Runtime and Editor C# compilation (warnings treated as errors).' | Tee-Object .codex-checks\compile-result.txt
    'Note: this checks C# only; Unity import, shader compilation and Play Mode require the Editor.'
} finally { Pop-Location }
