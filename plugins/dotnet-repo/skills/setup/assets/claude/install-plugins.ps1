#Requires -Version 7

# Installs, in project scope, the Claude Code marketplaces and plugins that .claude/settings.json lists.
# The dev container runs it from post-create.sh; elsewhere, run it by hand.
# Running it again gives the same result.

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$settings = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'settings.json') -Raw | ConvertFrom-Json -AsHashtable
$marketplaces = $settings['extraKnownMarketplaces'] ?? @{}
$plugins = $settings['enabledPlugins'] ?? @{}

# Resolve every source first, so that a mistake in settings.json is found before anything is installed.
$sources = [ordered]@{}
foreach ($name in $marketplaces.Keys) {
    $source = $marketplaces[$name]['source']
    $sources[$name] = switch (${source}?['source']) {
        'github' { $source['repo'] }
        # `claude plugin marketplace add` takes a branch or tag as #<ref> after the URL.
        'git' { $source['ref'] ? "$($source['url'])#$($source['ref'])" : $source['url'] }
        default { throw "Unsupported source of marketplace '$name' in settings.json: '$_'" }
    }
    if (-not $sources[$name]) {
        throw "The source of marketplace '$name' in settings.json has no repo or url."
    }
}

# Project scope applies to the project in the current directory.
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    foreach ($name in $sources.Keys) {
        claude plugin marketplace add --scope project $sources[$name]
        if ($LASTEXITCODE -ne 0) {
            throw "Failed to add marketplace '$name' (exit code $LASTEXITCODE)."
        }
    }

    foreach ($plugin in $plugins.Keys.Where({ $plugins[$_] -eq $true })) {
        claude plugin install --scope project --yes $plugin
        if ($LASTEXITCODE -ne 0) {
            throw "Failed to install plugin '$plugin' (exit code $LASTEXITCODE)."
        }
    }
}
finally {
    Pop-Location
}
