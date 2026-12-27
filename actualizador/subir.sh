#!/bin/bash
# Copia sale/web y el codigo al repo y lo sube. Uso: subir.sh "mensaje". Los archivos viejos se quedan: GitHub sirve copias de hasta 5 minutos y alguien podria pedirlos aun.
set -e; cd "$(dirname "$0")"; D=../mods-minecraft; mkdir -p $D/megaworld/archivos $D/actualizador
cp sale/web/archivos/* $D/megaworld/archivos/; cp sale/web/MegaWorld.exe sale/web/lista.json $D/megaworld/
cp MegaWorld.cs Instalador.cs Clave.cs poner-clave.ps1 MegaWorld.manifest arte.py arte.png icono.ico construir.sh publicar.py probar.py fotos.sh subir.sh sitio.txt curseforge.json historial.json novedades-*.txt LEEME.md $D/actualizador/
cd $D; [ "$(git config user.name)/$(git config credential.https://github.com.username)" = JeffryRU/JeffryRU ] || { echo "ALTO: este repo se publica solo con la cuenta JeffryRU"; exit 1; }; git add -A; I=../lanzador/secreto-local.txt; [ -s $I ] || { echo "ALTO: falta secreto-local.txt, lo que no debe salir, uno por linea (no se sube)"; exit 1; }; ! git grep --cached -qaF -f $I || { echo "ALTO: la IP o la pagina estan sin cifrar"; exit 1; }
git commit -qm "$1"; GIT_TERMINAL_PROMPT=0 git push -q origin main; git log --oneline | head -1
