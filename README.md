# Cortex · BY M3NT41

Abre esta carpeta en Codex local en Windows. Pide «Sigue AGENTS.md y realiza la primera prueba en Windows». Para explorar el diseño completo basta abrir Referencia/index.html en el navegador y pulsar Abrir panel.

## Primera prueba
Se necesita el SDK de .NET 10 para Windows (https://dotnet.microsoft.com/download/dotnet/10.0). Desde esta carpeta ejecuta en PowerShell si prefieres hacerlo a mano.

    dotnet run --project src/Cortex.csproj -c Release

La isla aparece encima de las ventanas del monitor principal. Con los ajustes iniciales y sin reproducción activa, muestra la hora y, al pasar el cursor, la fecha junto al reloj. Usa el botón derecho para moverla abajo, arriba o salir. No se instala al inicio.

## Panel nativo

Haz clic en la isla para abrir Música, Enfoque, Avisos y Ajustes. Pulsa Escape, vuelve a pulsar la isla o haz clic fuera de ella y del panel para cerrarlo. El panel se abre hacia el centro de la pantalla tanto arriba como abajo.

Posición, Contenido habitual y Reloj y calendario se aplican al instante. Cortex guarda estas preferencias y los controles de música y avisos en `%LOCALAPPDATA%\Cortex\preferences.json` y los recupera al iniciar.

El historial de avisos usa datos de prueba. Pulsa una fila para ver el mensaje en la isla. Al terminar el aviso, la isla vuelve al contenido que corresponda en ese momento.

## Multimedia y volumen

Música usa la sesión multimedia que Windows tiene seleccionada. El nombre del reproductor, el título, el artista, la portada y los botones disponibles dependen de lo que esa sesión publique. Si la sesión no informa la duración, el panel muestra guiones y desactiva el avance por la barra.

Al expandir la isla aparece el altavoz si hay una salida de audio. Acerca el cursor para abrir la barra, arrastra el cerebro para ajustar el volumen o pulsa el altavoz para silenciar. La barra y el panel reflejan los cambios del dispositivo de salida multimedia predeterminado de Windows. La integración usa las API de Windows disponibles desde la compilación 19041.

## Visibilidad y cierre

En **Ajustes → Comportamiento → Visibilidad**, **Inteligente** oculta la isla cuando hay una ventana a pantalla completa en el monitor principal. **Automática** también la oculta en el escritorio al alejar el cursor y cerrar el panel. **Siempre visible** mantiene la isla a la vista.

Cuando la isla esté oculta, mantén el cursor 200 ms en el centro del borde donde está anclada para mostrarla directamente expandida. Para cerrar la aplicación, abre el menú de la isla con el botón derecho y elige **Salir de Cortex**.

El material independiente del logotipo se conserva localmente. El proyecto compila desde GitHub y usa `src/Cortex.ico` cuando el archivo está presente.
