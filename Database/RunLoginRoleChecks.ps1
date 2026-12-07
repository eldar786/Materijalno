param([Parameter(Mandatory=$true)][string]$WorkDirectory)
$ErrorActionPreference='Stop'
if (-not $env:MATERIAL_TEST_ADMIN_PASSWORD -or -not $env:MATERIAL_TEST_USER_PASSWORD) { throw 'Set the two test password environment variables before running checks.' }
$build=Join-Path $WorkDirectory 'build'
$exe=Join-Path $build 'LoginRoleChecks.exe'
$refs=@('Materijalno.UI.exe','Materijalno.Model.dll','Materijalno.ViewModel.dll') | ForEach-Object { '/reference:'+(Join-Path $build $_) }
$refs+=@('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll','System.Xaml.dll') | ForEach-Object { '/reference:C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.7.2\'+$_ }
& 'C:/Program Files/Microsoft Visual Studio/2022/Professional/MSBuild/Current/Bin/Roslyn/csc.exe' /nologo /platform:x86 /langversion:latest ('/out:'+$exe) /reference:System.Core.dll $refs (Join-Path $PSScriptRoot 'LoginRoleChecks.cs')
if ($LASTEXITCODE -ne 0) { throw 'Login test compilation failed.' }
Copy-Item -LiteralPath (Join-Path $build 'Materijalno.UI.exe.config') -Destination ($exe+'.config')
foreach ($mode in @('admin','mirsada','cancel')) {
    & $exe $mode (Join-Path $WorkDirectory ($mode+'.json')) *> (Join-Path $WorkDirectory ($mode+'.log'))
    $code=$LASTEXITCODE
    Get-Content (Join-Path $WorkDirectory ($mode+'.log')) -Tail 8
    if ($code -ne 0) { throw ('Login test failed: '+$mode) }
}
