$ErrorActionPreference = 'Stop'

Add-Type -Namespace PunkimLauncher -Name Native -MemberDefinition @'
[DllImport("kernel32.dll")] public static extern bool FreeConsole();
'@
[PunkimLauncher.Native]::FreeConsole() | Out-Null

$exe = Join-Path $PSScriptRoot 'punkim external among us.exe'
if (-not (Test-Path -LiteralPath $exe)) {
    Add-Type -AssemblyName System.Windows.Forms
    [System.Windows.Forms.MessageBox]::Show("Arquivo não encontrado:`n$exe", "punkim external", "OK", "Error") | Out-Null
    exit 1
}
$bytes = [System.IO.File]::ReadAllBytes($exe)
$assembly = [System.Reflection.Assembly]::Load($bytes)
$main = $assembly.GetType('Punkim.Program').GetMethod('Main')
$main.Invoke($null, $null) | Out-Null
