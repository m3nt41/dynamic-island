# Cortex
Trabaja en español con C# y WPF en src. Conserva Referencia como patrón visual interactivo, sin modificarlo. Mantén el trazado SVG, el contraste sobre negro y la firma BY M3NT41 solo en tamaños grandes.

## Primera prueba en Windows
Comprueba dotnet --list-sdks. Si falta .NET 10 SDK, guía al usuario a la descarga oficial. Compila en Release y lanza una sola instancia según README.md. Corrige errores de compilación o arranque. Comprueba lo que puedas observar y distingue lo pendiente. No instales servicios ni configures el inicio automático.
- Contrasta con Referencia/index.html al 100, 125 y 150 % de escala de pantalla. La isla usa escala interna 130 %, altura base 36 y ancho 220 a 342. Expansión 400 ms y espera de salida 180 ms.
- Recorre los huecos del cerebro y comprueba que no se contraiga. Comprueba que fuera de la isla se pueda hacer clic en otras ventanas. Prueba el menú contextual arriba, abajo y salir.
- Mide CPU y memoria en reposo visible y tras varias expansiones. Evita sondeo continuo. Informa de resultados antes de avanzar.

## Siguientes fases
1. Abrir el panel con clic. Migrar Música, Enfoque, Avisos y Ajustes y persistir preferencias. Preservar la elección de contenido en reposo y evitar cortes de letras. Sin importar audio ni ajustes de velocidad.
2. Ocultación sin muesca en pantalla completa. Borde central durante 200 ms abre directamente expandida. Al salir contraer y ocultar. Transiciones directas de canción y mensaje sin destellos de fecha ni hora.
3. Integrar sesiones multimedia de Windows (GSMTC) según disponibilidad del reproductor. Core Audio para volumen. Mostrar el altavoz en la barra de controles al expandir y abrir el volumen al pulsarlo. Mantener el cerebro, el margen vertical y la captura durante arrastre. Sin flechas globales. Actualizar indicador por eventos.
4. Revisar los controles nativos, el cierre y la ocultación automática. Dejar las sesiones largas para más adelante.

## Seguimiento

- Fase 2.1 completada y publicada en `main`. Panel nativo y datos simulados.
- Fase 2.2 completada. Posición, contenido en reposo y reloj y calendario de la vista ampliada se aplican y se recuperan al reiniciar.
- Revisión visual del cerebro completada. El entrante superior izquierdo coincide con el SVG en reposo y expandido. La comparación al 100, 125 y 150 % no mostró recorte de la ventana ni diferencias de contorno en esa zona. Se conserva el trazado aprobado.
- Pantalla completa completada. Ocultación sin muesca, reaparición expandida desde el borde, contracción al salir y cambios directos entre pistas y avisos de prueba. Verificado en ambos anclajes del monitor principal.
- Multimedia y volumen completados. GSMTC recibe datos y envía órdenes al reproductor activo. Core Audio sincroniza el volumen y el silencio de la salida multimedia. Release verificado con una sesión silenciosa y con metadatos de una sesión real.
- Ronda de controles completada. Salir de Cortex cierra la aplicación con el panel abierto. Enfoque inicia, pausa y reinicia, y los avisos de prueba se pueden vaciar. Los tres modos de visibilidad y los dos anclajes pasaron las pruebas cortas en Release.
- Bandeja y acceso de Inicio completados. La ocultación manual desactiva la detección del borde hasta mostrar Cortex. El acceso de Inicio recupera la instancia en ejecución y se puede anclar manualmente desde Windows. Release x64 autónomo verificado con el acceso instalado y una prueba de la bandeja en modo Automática.
- Contador de Música corregido. En la reproducción del fallo, el cambio de 00:13 a 00:14 tardaba 0,32 s y con la corrección tardó 1,00 s. La prueba de Release cubrió la pausa, los saltos, el cambio y fin de pista y la ocultación del panel.
- Barra rápida integrada en el centro del borde de la isla ampliada. El altavoz junto a la fecha se retira. Release verificado al 125 % en ambos anclajes, con el volumen por clic y cuatro comandos en una sesión multimedia silenciosa.
- Margen de 4 unidades de WPF para mantener abierta la isla en el borde interior, los laterales y el hueco entre controles y volumen. Verificado al 125 % con el movimiento del cursor en ambos anclajes y el cierre al salir del margen.
- Indicador de estado en forma de cerebro, con contorno estático y halo corto. Verificado en Release al 125 % para reposo, reproducción y ocultación desde Ajustes.
- Zona de reaparición ampliada a 300 por 20 unidades de WPF en el centro del borde configurado. Release verificado al 125 % arriba y abajo, con espera de 200 ms, cancelación al pasar rápido y respeto a la ocultación en la bandeja.
- En los modos de ocultación, la isla también reaparece al dejar el cursor sobre el sitio donde se dibuja. El área queda separada del borde y no captura clics. Verificado arriba y abajo, sin cambios al indicador ni al diseño.

## Punto de reanudación de multimedia

- Base de la etapa multimedia: `35ae3e3` en `main`. Release pasó en Windows con ambos anclajes, panel, preferencias y pantalla completa. La muestra con la isla oculta registró 0 ms de CPU en 12 s.
- En esa base el reproductor y el volumen eran simulados. La integración posterior usa notificaciones de GSMTC y Core Audio.
- Se comprobó el cambio externo de volumen y la escritura desde el tirador de la isla; el volumen previo quedó restaurado. Los estados sin sesión y sin salida se probaron en WPF sin desconectar el hardware.

## Cierre de cada sesión

- Al terminar, cerrar Cortex y las ventanas, reproductores de prueba, servidores y procesos de compilación iniciados para la sesión, salvo que el usuario pida dejarlos abiertos. Identificar los procesos por su ruta, su perfil o su PID antes de cerrarlos. Mantener abiertas las aplicaciones del usuario.
