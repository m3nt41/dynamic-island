# Cortex · BY M3NT41

Controla la música y el volumen de Windows desde una isla en el borde de la pantalla. Pasa el cursor para ver los controles rápidos o haz clic para abrir el panel.

**[Descargar el proyecto](https://github.com/m3nt41/dynamic-island/archive/refs/heads/main.zip)** · [Código de la demo](Referencia/index.html) · [Guía de Windows](docs/Windows.md)

<table>
<tr><td align="center" width="49%">Isla en reproducción<br><img alt="Isla compacta con la pista de ejemplo Marea" src="docs/compacta.png"><br>Controles rápidos<br><img alt="Fecha, hora y canción bajo los controles de reproducción" src="docs/expandida.png"></td>
<td align="center" width="51%">Música<br><img alt="Panel de música con el control de volumen sobre la isla inferior" src="docs/musica.png"></td></tr>
</table>

## Prueba la demo web

Descomprime el ZIP y abre **`Referencia/index.html`**. Pulsa **Probar música**, luego **Ampliar la isla** y finalmente **Abrir panel**. En **Enfoque** puedes iniciar una cuenta atrás de 5, 15 o 25 minutos.

Las tres capturas muestran la demo web con datos simulados y pistas de ejemplo. Solo la aplicación nativa controla el audio de Windows.

La sección **Avisos** sigue en desarrollo. La demo muestra eventos de prueba y el historial es provisional.

## Ejecuta Cortex en Windows

Instala el [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) y ejecuta el comando desde la raíz del proyecto en PowerShell.

```powershell
dotnet run --project src/Cortex.csproj -c Release
```

Los controles disponibles dependen del reproductor activo. Consulta la [guía de Windows](docs/Windows.md) para cambiar de borde, configurar la visibilidad o recuperar la isla desde la bandeja.
