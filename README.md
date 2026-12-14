# Cortex · BY M3NT41

Abre esta carpeta en Codex local en Windows. Pide «Sigue AGENTS.md y realiza la primera prueba en Windows». Para explorar el diseño completo basta abrir Referencia/index.html en el navegador y pulsar Abrir panel.

## Primera prueba
Se necesita el SDK de .NET 10 para Windows (https://dotnet.microsoft.com/download/dotnet/10.0). Desde esta carpeta ejecuta en PowerShell si prefieres hacerlo a mano.

    dotnet run --project src/Cortex.csproj -c Release

La isla aparece encima de las ventanas del monitor principal. Con los ajustes iniciales muestra la hora y, al pasar el cursor, la fecha junto al reloj. Usa el botón derecho para moverla abajo, arriba o salir. No se instala al inicio.

## Panel nativo

Haz clic en la isla para abrir Música, Enfoque, Avisos y Ajustes. Pulsa Escape, vuelve a pulsar la isla o haz clic fuera de ella y del panel para cerrarlo. El panel se abre hacia el centro de la pantalla tanto arriba como abajo.

Posición, Contenido habitual y Reloj y calendario se aplican al instante. Cortex guarda las tres preferencias en `%LOCALAPPDATA%\Cortex\preferences.json` y las recupera al iniciar.

El reproductor y el historial usan datos de prueba. Los demás controles de la demo conservan su estado durante la sesión.

El material independiente del logotipo se conserva localmente. El proyecto compila desde GitHub y usa `src/Cortex.ico` cuando el archivo está presente.
