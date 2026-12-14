# Cortex · BY M3NT41

Abre esta carpeta en Codex local en Windows. Pide «Sigue AGENTS.md y realiza la primera prueba en Windows». Para explorar el diseño completo basta abrir Referencia/index.html en el navegador y pulsar Abrir panel.

## Primera prueba
Se necesita el SDK de .NET 10 para Windows (https://dotnet.microsoft.com/download/dotnet/10.0). Desde esta carpeta ejecuta en PowerShell si prefieres hacerlo a mano.

    dotnet run --project src/Cortex.csproj -c Release

La isla aparece encima de las ventanas del monitor principal. Pasa el cursor para mostrar la fecha junto al reloj. Usa el botón derecho para moverla abajo, arriba o salir. La posición se restablece al cerrar. No se instala al inicio.

## Panel nativo

Haz clic en la isla para abrir Música, Enfoque, Avisos y Ajustes. Pulsa Escape, vuelve a pulsar la isla o haz clic fuera de ella y del panel para cerrarlo. El panel se abre hacia el centro de la pantalla tanto arriba como abajo.

El reproductor y el historial usan datos de prueba. El volumen y las preferencias del panel son locales a la demo durante la sesión. El control Posición también mueve la isla.

El material independiente del logotipo se conserva localmente. El proyecto compila desde GitHub y usa `src/Cortex.ico` cuando el archivo está presente.
