# Little Garden Helpers - per-machine Git setup.
#
# Run this ONCE on each teammate's computer, AFTER Unity is installed.
# It wires up Git LFS and the UnityYAMLMerge driver, which lets Git merge
# scenes and prefabs instead of declaring a conflict on every change.
#
#   Usage:  powershell -ExecutionPolicy Bypass -File tools\setup-git.ps1

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
Set-Location $repoRoot
Write-Host "Repo: $repoRoot"

# --- Git LFS -----------------------------------------------------------------
git lfs install --local
Write-Host "Git LFS enabled for this repo." -ForegroundColor Green

# Nobody on this team uses LFS file locking, but LFS still asks the server to
# verify locks on every push. On a slow connection that round-trip times out and
# takes the whole push down with it, so turn it off.
$originUrl = git config --get remote.origin.url
if ($originUrl) {
    git config "lfs.$originUrl/info/lfs.locksverify" false
    Write-Host "LFS lock verification disabled for origin." -ForegroundColor Green
}

# --- Locate UnityYAMLMerge ---------------------------------------------------
# Ships inside every Unity editor install, under Editor\Data\Tools.
$searchRoots = @(
    'E:\Unity\Hub\Editor',
    'C:\Program Files\Unity\Hub\Editor',
    'D:\Unity\Hub\Editor'
) | Where-Object { Test-Path $_ }

$merge = $null
foreach ($root in $searchRoots) {
    $found = Get-ChildItem -Path $root -Filter 'UnityYAMLMerge.exe' -Recurse -ErrorAction SilentlyContinue |
             Sort-Object FullName -Descending |
             Select-Object -First 1
    if ($null -ne $found) { $merge = $found.FullName; break }
}

if ($null -eq $merge) {
    Write-Warning "UnityYAMLMerge.exe not found. Install a Unity editor via Unity Hub, then re-run this script."
    Write-Warning "Until then, avoid two people editing the same scene or prefab at the same time."
    exit 0
}

Write-Host "Found merge tool: $merge"

# --- Register the merge driver ----------------------------------------------
# %O = common ancestor, %B = ours, %A = theirs / result. This ordering is what
# UnityYAMLMerge expects; getting it wrong silently produces bad merges.
git config merge.unityyamlmerge.name 'Unity SmartMerge'
git config merge.unityyamlmerge.driver "`"$merge`" merge -p --force --fallback none %O %B %A %A"
git config merge.unityyamlmerge.recursive binary

Write-Host "UnityYAMLMerge registered." -ForegroundColor Green

# --- Sanity checks -----------------------------------------------------------
$unityProject = Join-Path $repoRoot 'src\LittleGardenHelpers'
if (-not (Test-Path (Join-Path $unityProject 'ProjectSettings'))) {
    Write-Warning "No ProjectSettings folder yet at $unityProject."
    Write-Warning "Create the Unity project first - see docs\SETUP.md step 2."
}

Write-Host ""
Write-Host "Setup complete." -ForegroundColor Green
