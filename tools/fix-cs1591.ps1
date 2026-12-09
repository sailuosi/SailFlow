#Requires -Version 5.1
<#
.SYNOPSIS
  Insert Chinese XML doc comments for CS1591 entries listed in a file.
  Input lines: fullPath|lineNumber|MemberDisplay
  Processes each file bottom-up so line numbers stay valid.
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$ListPath,
    [switch]$WhatIf
)

$ErrorActionPreference = 'Stop'

function Get-KindAndInsert {
    param([string[]]$Lines, [int]$LineIndex) # 0-based
    $line = $Lines[$LineIndex]
    $trim = $line.TrimStart()

    # Walk above member: skip blanks and attribute lines; find insert point before attrs
    $j = $LineIndex - 1
    while ($j -ge 0 -and [string]::IsNullOrWhiteSpace($Lines[$j])) { $j-- }
    $insertAt = $LineIndex
    # Only walk attribute lines (not enum values that end with ',')
    while ($j -ge 0 -and $Lines[$j].TrimStart().StartsWith('[')) {
        $insertAt = $j
        $j--
        while ($j -ge 0 -and [string]::IsNullOrWhiteSpace($Lines[$j])) { $j-- }
        # multi-line attribute: previous lines until matching start already covered by StartsWith('[')
    }
    if ($j -ge 0 -and $Lines[$j].TrimStart().StartsWith('///')) {
        return $null
    }

    $indent = if ($line -match '^(\s*)') { $matches[1] } else { '' }

    $kind = 'member'
    if ($trim -match '^(public|protected|internal)\s+.*\bclass\b') { $kind = 'class' }
    elseif ($trim -match '^(public|protected|internal)\s+.*\binterface\b') { $kind = 'interface' }
    elseif ($trim -match '^(public|protected|internal)\s+.*\benum\b') { $kind = 'enum' }
    elseif ($trim -match '^(public|protected|internal)\s+.*\bstruct\b') { $kind = 'struct' }
    elseif ($trim -match '^(public|protected|internal)\s+.*\bdelegate\b') { $kind = 'delegate' }
    elseif ($trim -match '^\w+\s*=') { $kind = 'enumValue' } # EnumMember = n,
    elseif ($trim -match '^\w+\s*(,|$)') { $kind = 'enumValue' }
    elseif ($trim -match '\b(get|set)\b' -or $trim -match '\{\s*get\s*;' -or $trim -match '=>') {
        if ($trim -match '\(' -and $trim -notmatch '\{\s*get') { $kind = 'method' } else { $kind = 'property' }
    }
    elseif ($trim -match '\(.*\)' -and $trim -notmatch '=\s*new' -and $trim -notmatch '=>') { $kind = 'method' }
    elseif ($trim -match '\bevent\b') { $kind = 'event' }
    elseif ($trim -match '\bconst\b|\breadonly\b|\bstatic\b.*=') { $kind = 'field' }
    elseif ($trim -match '^(public|protected|internal|private)\s+') {
        if ($trim -match '\(') { $kind = 'method' } else { $kind = 'property' }
    }

    return @{ Indent = $indent; Kind = $kind; InsertAt = $insertAt }
}

function New-SummaryText {
    param([string]$MemberDisplay, [string]$Kind)

    $short = $MemberDisplay
    # Type.Name or Type.Name(...) or Type.Name<T>(...)
    if ($short -match '^[^\.]+\.(.+)$') { $short = $matches[1] }
    # strip generics/params for display
    $nameOnly = $short
    if ($nameOnly -match '^([^\(`]+)') { $nameOnly = $matches[1].Trim() }
    $isCtor = $MemberDisplay -match '\.[A-Za-z_][A-Za-z0-9_]*\(' -and ($MemberDisplay -match '^([^.]+)\.\1\(')

    switch ($Kind) {
        'class' { return "表示 $nameOnly。" }
        'interface' { return "定义 $nameOnly 契约。" }
        'enum' { return "$nameOnly 枚举。" }
        'struct' { return "表示 $nameOnly 结构。" }
        'delegate' { return "$nameOnly 委托。" }
        'enumValue' { return "$nameOnly。" }
        'property' { return "获取或设置 $nameOnly。" }
        'event' { return "$nameOnly 事件。" }
        'field' { return "$nameOnly。" }
        'method' {
            if ($isCtor -or $short -match '^\w+\(' -and $MemberDisplay -match '^(\w+)\.\1\(') {
                $typeName = if ($MemberDisplay -match '^([^.]+)\.') { $matches[1] } else { $nameOnly }
                return "初始化 $typeName 的新实例。"
            }
            return "$nameOnly。"
        }
        default { return "$nameOnly。" }
    }
}

function Insert-Docs {
    param([string]$FilePath, [System.Collections.Generic.List[object]]$Items)

    if (-not (Test-Path -LiteralPath $FilePath)) {
        Write-Warning "Missing file: $FilePath"
        return 0
    }

    $utf8NoBom = New-Object System.Text.UTF8Encoding $false
    $raw = [System.IO.File]::ReadAllText($FilePath)
    $nl = if ($raw -match "`r`n") { "`r`n" } else { "`n" }
    $lines = [System.Collections.Generic.List[string]]::new()
    foreach ($l in ($raw -split "`r?`n", -1)) { $lines.Add($l) }

    # bottom-up by line
    $sorted = $Items | Sort-Object Line -Descending
    $inserted = 0

    foreach ($item in $sorted) {
        $idx = [int]$item.Line - 1
        if ($idx -lt 0 -or $idx -ge $lines.Count) {
            Write-Warning "Line out of range $($item.Line) in $FilePath ($($item.Member))"
            continue
        }

        $meta = Get-KindAndInsert -Lines $lines.ToArray() -LineIndex $idx
        if ($null -eq $meta) { continue }

        $summary = New-SummaryText -MemberDisplay $item.Member -Kind $meta.Kind
        $block = @(
            "$($meta.Indent)/// <summary>"
            "$($meta.Indent)/// $summary"
            "$($meta.Indent)/// </summary>"
        )
        $at = [int]$meta.InsertAt

        if ($WhatIf) {
            Write-Output "WOULD insert at line $($at+1) [$($meta.Kind)] $($item.Member) => $summary"
            continue
        }

        for ($k = $block.Count - 1; $k -ge 0; $k--) {
            $lines.Insert($at, $block[$k])
        }
        $inserted++
    }

    if (-not $WhatIf -and $inserted -gt 0) {
        $content = [string]::Join($nl, $lines)
        # preserve final newline if original had one
        if ($raw.EndsWith("`n") -and -not $content.EndsWith("`n")) { $content += $nl }
        [System.IO.File]::WriteAllText($FilePath, $content, $utf8NoBom)
    }

    return $inserted
}

# Load list
$byFile = @{}
Get-Content -LiteralPath $ListPath -Encoding UTF8 | ForEach-Object {
    $parts = $_ -split '\|', 3
    if ($parts.Count -lt 3) { return }
    $fp = $parts[0]
    $ln = [int]$parts[1]
    $mem = $parts[2]
    if (-not $byFile.ContainsKey($fp)) {
        $byFile[$fp] = [System.Collections.Generic.List[object]]::new()
    }
    $byFile[$fp].Add([pscustomobject]@{ Line = $ln; Member = $mem })
}

$total = 0
$fileCount = 0
foreach ($fp in ($byFile.Keys | Sort-Object)) {
    $n = Insert-Docs -FilePath $fp -Items $byFile[$fp]
    if ($n -gt 0) {
        $fileCount++
        $total += $n
        Write-Output "OK $n  $fp"
    }
}

Write-Output "DONE files=$fileCount inserts=$total"
