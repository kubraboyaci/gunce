$ErrorActionPreference = 'Stop'
$hedef = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Asistan'
New-Item -ItemType Directory -Force (Join-Path $hedef 'kaynak') | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'Asistan.exe') $hedef -Force
foreach ($d in 'Cekirdek.cs','Widget.cs','Testler.cs','Pencere.xaml','Asistan.manifest','derle.sh','kur.ps1') { Copy-Item (Join-Path $PSScriptRoot $d) (Join-Path $hedef 'kaynak') -Force }
$lnk = Join-Path ([Environment]::GetFolderPath('Startup')) 'Asistan.lnk'
$k = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
$k.TargetPath = Join-Path $hedef 'Asistan.exe'; $k.WorkingDirectory = $hedef; $k.Save()
explorer.exe $lnk
Start-Sleep 4
Get-ChildItem $hedef | Select-Object Name, Length | Format-Table -AutoSize
"Acilis kisayolu: $(Test-Path $lnk)"
Get-CimInstance Win32_Process -Filter "Name='Asistan.exe'" | ForEach-Object { "Calisan: $($_.ExecutablePath)  ust program: $((Get-Process -Id $_.ParentProcessId -ErrorAction SilentlyContinue).Name)" }
"BITTI"
