# El actualizador por dentro

- `MegaWorld.cs`: el programa (C#, con el .NET que ya trae Windows). `construir.sh` lo compila en `sale/MegaWorld.exe`.
- `publicar.py <carpeta de mods> <versión> <novedades.txt>`: prepara `sale/web`: La lista, los archivos que no están en Modrinth ni en CurseForge, y el programa.
- `Instalador.cs`: la instalación desde cero (Java, Forge, configuraciones, perfil). `publicar.py --instalador <zip de la 3.0>` saca de ahí las configuraciones.
- `poner-clave.ps1 -Ip <dirección> -Web <página>`: cifra la IP del servidor y la página de encenderlo (que enseña la IP) con la contraseña que escribas y la deja en `ip.json`. El programa la pregunta al instalar. La contraseña no se guarda. `Clave.cs` es el cifrado.
- `subir.sh "mensaje"`: lo copia al repo y lo sube. Se niega si algo de `secreto-local.txt` (no se sube) va sin cifrar.
- `probar.py <carpeta con p30/mods>`: 41 comprobaciones con copias de una 3.0. `fotos.sh`: fotos de la ventana.
- Si cambia el programa: Subir `VERSION` en `MegaWorld.cs`. Se renueva solo en cada PC.
- Un mod nuevo que solo esté en CurseForge: Apuntar su número en `curseforge.json`.
- Solo toca mods del pack. Reconoce los viejos por su id, por su nombre (`historial.json`) o por su contenido. Al actualizar no cambia `config/`; al instalar, sí.
