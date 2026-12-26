# Cifra la IP del servidor y la página de encenderlo con la contraseña que escribas y la deja en ip.json, que sí puede ser público.
# La contraseña no se guarda en ningún sitio. Uso: poner-clave.ps1 -Ip <dirección> -Web <página>
#Requires -PSEdition Desktop
param([Parameter(Mandatory)][string]$Ip, [Parameter(Mandatory)][string]$Web)
$ErrorActionPreference = 'Stop'; $Salida = Join-Path $PSScriptRoot 'ip.json'
Add-Type -TypeDefinition ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Clave.cs')))
function Read-Clave($texto) { $s = Read-Host $texto -AsSecureString; (New-Object Net.NetworkCredential('', $s)).Password.Trim() }
Write-Host "`nClave del modpack, para tus amigos. Mejor varias palabras, por ejemplo 4 al azar. Mínimo $([Clave]::MINIMO) letras." -ForegroundColor Cyan
Write-Host "No uses una que ya tengas en otro sitio. No se ve mientras escribes.`n"
while ($true) {
  $a = Read-Clave 'Clave'
  if ($a.Length -lt [Clave]::MINIMO) { Write-Host "Muy corta: mínimo $([Clave]::MINIMO)." -ForegroundColor Yellow; continue }
  if ($a -cne (Read-Clave 'Otra vez')) { Write-Host 'No coinciden. Prueba de nuevo.' -ForegroundColor Yellow; continue }
  break
}
$t = "$Ip`n$Web"; $s = [Clave]::Cierra($t, $a)
if ([Clave]::Abre($s, $a) -ne $t) { throw 'No se pudo cifrar' }
$j = [ordered]@{ vueltas = $s.vueltas; sal = $s.sal; iv = $s.iv; datos = $s.datos; sello = $s.sello } | ConvertTo-Json
[IO.File]::WriteAllText($Salida, $j)
Write-Host "`nListo: IP cifrada. Avísale a Claude que ya la pusiste." -ForegroundColor Green
