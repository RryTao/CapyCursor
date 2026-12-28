param(
    [switch]$Test,
    [string]$RenderPreview = '',
    [switch]$Portable
)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    if (!(Test-Path -LiteralPath $compiler)) {
        throw '找不到 Windows 自带的 64 位 .NET Framework 编译器 (csc.exe)。'
    }

    $outDir = 'bin'
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null
    $exePath = Join-Path $outDir 'CapyCursor.exe'

    # Use HD multi-resolution assets\capy.ico (only synthesize a 32x32 fallback if missing; never overwrite).
    $icoDir = 'assets'
    New-Item -ItemType Directory -Path $icoDir -Force | Out-Null
    $icoPath = Join-Path $icoDir 'capy.ico'
    $appIconPng = Join-Path $icoDir 'app_icon.png'
    if (!(Test-Path -LiteralPath $icoPath)) {
        Add-Type -AssemblyName System.Drawing
        $bmp = New-Object System.Drawing.Bitmap(32, 32, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.Clear([System.Drawing.Color]::Transparent)
        $br = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(234, 184, 132))
        $g.FillEllipse($br, 2, 9, 28, 21)
        $g.FillEllipse($br, 4, 7, 7, 7)
        $g.FillEllipse($br, 21, 7, 7, 7)
        $sn = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(248, 224, 192))
        $g.FillEllipse($sn, 10, 18, 12, 9)
        $bl = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 146, 142))
        $g.FillEllipse($bl, 4, 19, 6, 4)
        $g.FillEllipse($bl, 22, 19, 6, 4)
        $eb = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(58, 35, 24))
        $g.FillEllipse($eb, 7, 15, 4, 4.5)
        $g.FillEllipse($eb, 21, 15, 4, 4.5)
        $sp = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
        $g.FillEllipse($sp, 8, 15.5, 1.6, 1.6)
        $g.FillEllipse($sp, 22, 15.5, 1.6, 1.6)
        $nb = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(90, 57, 39))
        $g.FillEllipse($nb, 14, 19, 4, 2.5)
        $org = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(250, 141, 40))
        $g.FillEllipse($org, 10, 1, 12, 9)
        $lf = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(84, 179, 76))
        $g.FillEllipse($lf, 18, 0, 7, 4.5)
        $op = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(90, 57, 39), 1.6)
        $g.DrawEllipse($op, 2, 9, 28, 21)
        $g.DrawEllipse($op, 10, 1, 12, 9)
        $g.Dispose()
        $msPng = New-Object System.IO.MemoryStream
        $bmp.Save($msPng, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngBytes = $msPng.ToArray()
        $msPng.Dispose(); $bmp.Dispose()
        $fs = [System.IO.File]::Open($icoPath, [System.IO.FileMode]::Create)
        $bw = New-Object System.IO.BinaryWriter($fs)
        $bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]1)
        $bw.Write([byte]32); $bw.Write([byte]32); $bw.Write([byte]0); $bw.Write([byte]0)
        $bw.Write([UInt16]1); $bw.Write([UInt16]32)
        $bw.Write([UInt32]$pngBytes.Length); $bw.Write([UInt32]22)
        $bw.Write($pngBytes)
        $bw.Dispose(); $fs.Dispose()
    }

    Add-Type -AssemblyName System.Speech
    $speechDll = [System.Speech.Synthesis.SpeechSynthesizer].Assembly.Location

    $sources = Get-ChildItem -Path 'src\*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName }
    $refs = @(
        '/reference:System.dll',
        '/reference:System.Core.dll',
        '/reference:System.Drawing.dll',
        '/reference:System.Security.dll',
        "/reference:$speechDll",
        '/reference:System.Windows.Forms.dll'
    )

    $resourceArgs = @()
    if (Test-Path -LiteralPath $appIconPng) {
        $resourceArgs += "/resource:$appIconPng,CapyCursor.app_icon.png"
    }

    # Shipping executable compiles ONLY runtime src/*.cs (zero test/preview code bloat!)
    & $compiler /nologo /unsafe /codepage:65001 /optimize+ /debug- /platform:x64 /target:winexe "/win32icon:$icoPath" @resourceArgs "/out:$exePath" @refs @sources
    if ($LASTEXITCODE -ne 0) {
        throw '编译失败，请先关闭正在运行的 CapyCursor.exe 后重试。'
    }

    $info = Get-Item $exePath
    Write-Output ("BUILD OK: {0} ({1:N1} KB)" -f $info.FullName, ($info.Length / 1KB))

    if ($Test -or $RenderPreview) {
        $checkSources = @($sources) + @(Get-ChildItem -Path 'checks\*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName })
        $testExe = Join-Path $outDir 'CapyCursorTest.exe'
        & $compiler /nologo /unsafe /codepage:65001 /optimize+ /platform:x64 /target:exe /define:INCLUDE_VERIFY "/win32icon:$icoPath" @resourceArgs "/out:$testExe" @refs @checkSources
        if ($LASTEXITCODE -ne 0) { throw '测试版编译失败。' }
        if ($Test) {
            & $testExe --test
            if ($LASTEXITCODE -ne 0) { throw "自动化自检未通过 (退出码 $LASTEXITCODE)" }
        }
        if ($RenderPreview) {
            & $testExe --render-preview $RenderPreview
            if ($LASTEXITCODE -ne 0) { throw '预览图导出失败。' }
        }
        Remove-Item -Force $testExe -ErrorAction SilentlyContinue
    }

    function Get-NodeVersionInfo {
        param([string]$NodePath)
        try {
            $oldPref = $ErrorActionPreference
            $ErrorActionPreference = 'Continue'
            try {
                $verOut = (& $NodePath -v 2>$null | Out-String).Trim()
            }
            finally {
                $ErrorActionPreference = $oldPref
            }
            if ($verOut -match '^v?(\d+)\.(\d+)\.(\d+)') {
                return [PSCustomObject]@{
                    Raw   = $verOut
                    Major = [int]$Matches[1]
                }
            }
        }
        catch { }
        return $null
    }

    function LocateNodeExe {
        param([string]$EngineDir)
        $candidates = New-Object System.Collections.Generic.List[string]
        $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)

        $addCandidate = {
            param([string]$PathToAdd)
            if ([string]::IsNullOrWhiteSpace($PathToAdd)) { return }
            if (!(Test-Path -LiteralPath $PathToAdd -PathType Leaf)) { return }
            $full = [System.IO.Path]::GetFullPath($PathToAdd)
            if ($seen.Add($full)) {
                $candidates.Add($full)
            }
        }

        & $addCandidate (Join-Path $EngineDir 'node.exe')
        $nodeCmds = Get-Command node -All -ErrorAction SilentlyContinue
        foreach ($cmd in $nodeCmds) {
            if ($cmd -and $cmd.Source) {
                & $addCandidate $cmd.Source
            }
        }
        & $addCandidate (Join-Path $env:ProgramFiles 'nodejs\node.exe')

        $tooOldFound = New-Object System.Collections.Generic.List[string]
        foreach ($cand in $candidates) {
            $ver = Get-NodeVersionInfo -NodePath $cand
            if ($ver -and $ver.Major -ge 22) {
                return [PSCustomObject]@{
                    Path    = $cand
                    Version = $ver.Raw
                }
            }
            if ($ver) {
                $msg = "跳过过旧的 node.exe（$($ver.Raw)，$cand）：版本低于 Node 22，不支持 --permission 沙箱参数。"
                Write-Warning $msg
                $tooOldFound.Add("$($ver.Raw) ($cand)")
            }
            else {
                Write-Warning ("无法检测 node.exe 版本，已跳过：{0}" -f $cand)
            }
        }

        if ($tooOldFound.Count -gt 0) {
            throw ("仅找到低于 Node 22 的 node.exe（{0}），缺少 --permission 支持；请安装 Node.js 22+（推荐 24）或将新版 node.exe 放入 engine\ 目录后再打包绿色版。" -f ($tooOldFound -join '; '))
        }
        throw '未找到可用的 Node.js 22+（node.exe），请先安装 Node.js 22+ 或将 node.exe 放入 engine\ 目录后再打包绿色版。'
    }

    function Copy-EngineClean {
        param(
            [string]$SourceDir,
            [string]$DestDir
        )
        $excludedDirNames = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
        foreach ($d in @('__pycache__', '.git', '.svn', '.pytest_cache', '.mypy_cache', '.ruff_cache', '.cache')) {
            [void]$excludedDirNames.Add($d)
        }
        $excludedExts = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
        foreach ($e in @('.tmp', '.temp', '.log', '.bak', '.old', '.orig', '.swp', '.swo', '.pyc', '.pyo', '.dmp')) {
            [void]$excludedExts.Add($e)
        }
        $excludedFileNames = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
        foreach ($f in @('Thumbs.db', '.DS_Store', 'desktop.ini')) {
            [void]$excludedFileNames.Add($f)
        }

        $srcRoot = [System.IO.Path]::GetFullPath($SourceDir).TrimEnd('\', '/')
        New-Item -ItemType Directory -Path $DestDir -Force | Out-Null

        $allFiles = Get-ChildItem -LiteralPath $srcRoot -Recurse -File -Force
        foreach ($file in $allFiles) {
            if ($excludedFileNames.Contains($file.Name)) { continue }
            if ($file.Name.EndsWith('~')) { continue }
            if ($excludedExts.Contains($file.Extension)) { continue }

            $rel = $file.FullName.Substring($srcRoot.Length).TrimStart('\', '/')
            $segments = $rel.Split(@('\', '/'), [System.StringSplitOptions]::RemoveEmptyEntries)
            $skipDir = $false
            for ($i = 0; $i -lt ($segments.Length - 1); $i++) {
                if ($excludedDirNames.Contains($segments[$i])) {
                    $skipDir = $true
                    break
                }
            }
            if ($skipDir) { continue }

            $targetPath = Join-Path $DestDir $rel
            $targetDir = Split-Path -Path $targetPath -Parent
            if (!(Test-Path -LiteralPath $targetDir)) {
                New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
            }
            Copy-Item -LiteralPath $file.FullName -Destination $targetPath -Force
        }
    }

    if ($Portable) {
        $engineSrc = Join-Path $PSScriptRoot 'engine'
        $engineScript = Join-Path $engineSrc 'pet-engine.cjs'
        if (!(Test-Path -LiteralPath $engineScript)) {
            throw '找不到内置私人助理引擎包（engine\pet-engine.cjs），无法生成绿色免安装包。'
        }

        $nodeInfo = LocateNodeExe -EngineDir $engineSrc
        $nodeSrc = $nodeInfo.Path

        $portableDir = Join-Path 'dist' 'CapyCursor-Portable'
        if (Test-Path -LiteralPath $portableDir) {
            Remove-Item -LiteralPath $portableDir -Recurse -Force
        }
        New-Item -ItemType Directory -Path $portableDir -Force | Out-Null

        Copy-Item -LiteralPath $exePath -Destination (Join-Path $portableDir 'CapyCursor.exe') -Force
        foreach ($guide in @('README.md', 'README.en.md', 'LICENSE', 'NOTICE', 'THIRD-PARTY-NOTICES.md')) {
            if (Test-Path -LiteralPath $guide) {
                Copy-Item -LiteralPath $guide -Destination (Join-Path $portableDir $guide) -Force
            }
        }
        $portableDocsDir = Join-Path $portableDir 'docs'
        New-Item -ItemType Directory -Path $portableDocsDir -Force | Out-Null
        foreach ($docFile in @('docs\USER_GUIDE.md', 'docs\USER_GUIDE.en.md')) {
            if (Test-Path -LiteralPath $docFile) {
                Copy-Item -LiteralPath $docFile -Destination (Join-Path $portableDocsDir (Split-Path $docFile -Leaf)) -Force
            }
        }

        $portableEngineDir = Join-Path $portableDir 'engine'
        Copy-EngineClean -SourceDir $engineSrc -DestDir $portableEngineDir

        $portableNodeDest = Join-Path $portableEngineDir 'node.exe'
        if ([System.IO.Path]::GetFullPath($nodeSrc) -ne [System.IO.Path]::GetFullPath($portableNodeDest)) {
            Copy-Item -LiteralPath $nodeSrc -Destination $portableNodeDest -Force
        }

        $totalBytes = (Get-ChildItem -LiteralPath $portableDir -Recurse -File | Measure-Object -Property Length -Sum).Sum
        $portableFull = (Get-Item -LiteralPath $portableDir).FullName
        Write-Output ("PORTABLE OK: {0} ({1:N1} MB, built-in node.exe {2} ready)" -f $portableFull, ($totalBytes / 1MB), $nodeInfo.Version)
    }
}
finally {
    Pop-Location
}
