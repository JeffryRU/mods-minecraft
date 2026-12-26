#!/bin/bash
# Compila MegaWorld.exe. Uso: construir.sh [direccion de lista.json]. Sin direccion usa la de sitio.txt
set -e; cd "$(dirname "$0")"; U="${1:-$(tr -d "\r\n" < sitio.txt)}"; [ -f arte.png ] || python -X utf8 arte.py; mkdir -p sale
python -I -X utf8 -c "import sys; t=open('MegaWorld.cs',encoding='utf8').read().replace('@SITIO@',sys.argv[1]); open('sale/MegaWorld.cs','w',encoding='utf-8-sig').write(t)" "$U"
C=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe
MSYS2_ARG_CONV_EXCL='*' "$C" /nologo /target:winexe /optimize+ /platform:anycpu /out:sale\\MegaWorld.exe /win32icon:icono.ico /win32manifest:MegaWorld.manifest /resource:arte.png,arte.png /r:Microsoft.VisualBasic.dll /r:Microsoft.CSharp.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll sale\\MegaWorld.cs Instalador.cs Clave.cs
rm sale/MegaWorld.cs; ls -la sale/MegaWorld.exe
