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

Al expandir la isla aparece una barra de controles centrada e integrada en el borde. Se abre hacia el interior de la pantalla y ofrece **Anterior**, **Reproducir/Pausar** y **Siguiente** cuando el reproductor los admite. Pulsa el altavoz de la barra para desplegar o cerrar el volumen y arrastra el cerebro para ajustarlo. El panel de Música también permite silenciar. Ambos controles reflejan la salida multimedia predeterminada de Windows. La integración usa las API de Windows disponibles desde la compilación 19041.

## Visibilidad y cierre

En **Ajustes → Comportamiento → Visibilidad**, **Inteligente** oculta la isla cuando hay una ventana a pantalla completa en el monitor principal. **Automática** también la oculta en el escritorio al alejar el cursor y cerrar el panel. **Siempre visible** mantiene la isla a la vista.

Cuando la isla esté oculta, mantén el cursor 200 ms en el centro del borde donde está anclada para mostrarla directamente expandida. Para cerrar la aplicación, abre el menú de la isla con el botón derecho y elige **Salir de Cortex**.

## Bandeja y barra de tareas

Elige **Ocultar en la bandeja** en el menú de la isla para que deje de aparecer al acercarte al borde. Haz clic en el icono de **Cortex** en la bandeja para recuperarla, o abre el menú de ese icono para mostrarla, ocultarla o salir. Si Windows coloca el icono entre los ocultos, búscalo bajo la flecha de la bandeja. Al abrir Cortex de nuevo, se muestra la isla de la instancia en ejecución.

Para instalar una copia por usuario y crear su acceso en Inicio en Windows x64, publica desde la raíz del proyecto y ejecuta el instalador. En Windows ARM64, usa `win-arm64`. Cierra la copia instalada antes de actualizarla.

    dotnet publish src/Cortex.csproj -c Release -r win-x64 --self-contained -o obj/cortex-release
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Install-Cortex.ps1 -PublishDirectory obj/cortex-release

En **Inicio**, busca **Cortex** y elige **Anclar a la barra de tareas** con el botón derecho. El acceso apunta a la instalación local y sirve tanto para iniciar Cortex como para recuperar la isla.

El material independiente del logotipo se conserva localmente. El proyecto compila desde GitHub y usa `src/Cortex.ico` cuando el archivo está presente.
