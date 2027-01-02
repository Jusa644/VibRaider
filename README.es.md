<div align="center">

[English](README.md) | **Español**

<img src="logo/portada.gif" width="560" alt="Personaje con casco sujetando un mando que vibra">

# VibRaider

**Siente el juego también sin cable.**<br>
Vibración para DualSense (PS5) y Xbox por Bluetooth en Windows.

<a href="../../releases/latest"><img src="logo/descargar.svg" width="340" alt="Descargar gratis"></a>

[Cómo se usa](#uso) · [Actualizaciones](#actualizaciones) · [Compatibilidad](#compatibilidad) · [Ayuda](#ayuda-y-apoyo)

</div>

## Por qué creé esta herramienta

Jugando a ARC Raiders en PC me di cuenta de que la vibración del DualSense solo me funcionaba con el mando conectado por cable. Por Bluetooth no vibraba nada. Con el mando de Xbox Series S/X me encontré con lo mismo: ningún tipo de vibración.

Como no encontré una solución nativa en el juego, me animé a crear esta herramienta. La comparto gratis y con todo el código, por si a ti te pasa lo mismo.

## Qué hace

Escucha el sonido de Windows, lo convierte en vibración y se la manda al mando. Los disparos, golpes y explosiones se sienten en las manos.

- **Sin instalación:** ni drivers ni programas extra.
- **Respeta el juego:** no accede a su proceso ni simula botones.
- **Privado:** el sonido no se graba ni sale de tu PC.
- **Ajustable:** intensidad, frecuencia, detalle de los golpes y gatillos adaptativos.

> **No es la háptica original del juego.** Es una aproximación hecha a partir del audio. Si necesitas la original por Bluetooth, mira las [alternativas](docs/ALTERNATIVAS.md).

## Uso

1. Conecta el mando por Bluetooth.
2. [Descarga](../../releases/latest) y abre `VibRaider.exe`. También puedes [compilarlo tú](#compilar).
3. Pulsa **Probar vibración**: vibra primero el lado izquierdo y luego el derecho. Después ajusta a tu gusto. Al minimizarlo se queda junto al reloj.

| Control | Qué hace |
|---|---|
| Perfil | General sirve para cualquier juego. ARC Raiders añade pasos suaves, ráfagas más marcadas, explosiones más graves y menos vibración con las voces. Cada perfil recuerda sus propias barras, y **Restablecer** las devuelve a su valor inicial |
| Audio de | Qué salida de Windows escucha. Por defecto sigue la que estés usando. Con mezcladores que crean sus propias salidas, como SteelSeries Sonar, elige el canal del juego |
| Ignorar | Deja fuera el sonido de un programa, como la música o un chat de voz. Mira sus [límites](#limitaciones) |
| Intensidad | Fuerza general |
| Frecuencia máxima | Hasta qué frecuencia vibra de forma continua |
| Ignorar sonidos flojos | Súbelo si vibra todo el rato |
| Detalle de golpes | Añade el ataque seco de disparos e impactos (DualSense) |
| Gatillos PS5 | Resistencia en L2 y R2, y retroceso en R2 al disparar |

El retroceso solo salta si R2 está apretado **y** suena un golpe a la vez.

> El programa no está firmado, así que Windows puede mostrar un aviso al abrirlo. Si prefieres no fiarte, revisa el código y compílalo tú.

## Actualizaciones

| Versión | Novedades |
|---|---|
| **1.0.3** | Ventana nueva con modo oscuro, opción para ignorar el sonido de un programa, barras propias en cada perfil y prueba por lados |
| 1.0.2 | Protección de los motores, vibración más suave cuando el Bluetooth se satura y menos consumo en reposo |
| 1.0.1 | Perfil ARC Raiders (experimental), selector «Audio de» para elegir la salida de sonido y menos retraso en mandos de Xbox |
| 1.0.0 | Primera versión |

**La 1.0.2 y la 1.0.3 aún no se han probado en un mando real.** La última probada en el juego es la [1.0.1](https://github.com/Jusa644/VibRaider/releases/tag/v1.0.1).

**[Ver todas las versiones y descargas](../../releases)**

Para actualizar, cierra VibRaider y cambia tu `VibRaider.exe` por el nuevo. Si lo dejas en la misma carpeta, conservas tus ajustes.

**En desarrollo:** una beta experimental que usa IA de forma local para mejorar la detección del audio. Está enfocada en ARC Raiders, y después quiero trabajar en una versión «general» para todos los juegos. Todavía no tiene fecha.

## Compatibilidad

| Mando | Vibración | Gatillos | Estado |
|---|---|---|---|
| DualSense por Bluetooth | Háptica estéreo | Sí | Vibración probada en ARC Raiders con la 1.0.1. Gatillos **sin probar** en un mando real |
| DualSense Edge por Bluetooth | Háptica estéreo | Sí | **Sin probar** |
| Xbox por Bluetooth | Dos motores, grave y agudo | No | **Sin probar** en un mando real |
| Xbox Series por cable | Dos motores, grave y agudo | No | Vibración probada fuera del juego |
| DualSense por cable | No actúa | No | El juego ya usa su propia háptica |
| Xbox 360 y mandos virtuales (Steam Input, ViGEm) | No actúa | No | Se ignoran para no duplicar la vibración |

Hace falta Windows 10 u 11 de 64 bits.

## Próximos objetivos

- Confirmar la vibración de Xbox por Bluetooth.
- Dar soporte a mandos de otras marcas, más allá de los oficiales de Sony y Microsoft. Todavía no está disponible.

¿Tienes un mando de otra marca? [Abre un issue](https://github.com/Jusa644/VibRaider/issues) con el modelo y cómo se conecta.

## Limitaciones

- El perfil ARC Raiders solo reacciona a lo que suena en Windows. No sabe quién hace un sonido ni dónde está.
- Con auriculares Bluetooth el sonido llega más tarde que la vibración. Para que coincidan, usa auriculares con cable o con receptor USB.
- Escucha todo lo que suena en la salida elegida: la música o un chat de voz también pueden hacer vibrar el mando. Con **Ignorar** puedes dejar fuera un programa.
- Al usar **Ignorar**, la vibración llega unos 40 ms más tarde y se escuchan todas las salidas de Windows a la vez, así que «Audio de» queda desactivado. Solo se puede ignorar un programa. Está probado en Windows 11; si tu Windows no lo permite, el programa te avisa.
- Si el juego envía su propia vibración al mando de Xbox o sus propios efectos a los gatillos, compite con el programa. Desactiva uno de los dos.
- Si la vibración es muy fuerte durante muchos segundos seguidos, el programa la baja poco a poco para cuidar los motores. Reduce el esfuerzo, pero no puede descartar el desgaste.
- Los auriculares Bluetooth y un Wi-Fi de 2,4 GHz muy cargado pueden competir con el mando por la señal y causar pequeños cortes.
- Si el programa se cierra a la fuerza, los gatillos pueden quedarse duros hasta que apagues y enciendas el mando.

## Juegos con anti-cheat

**Nadie puede garantizar que un anti-cheat no marque este programa.** Embark Studios no lo ha aprobado. Úsalo bajo tu responsabilidad.

Qué hace y qué no hace:

| | Solo vibración (por defecto) | Con gatillos PS5 |
|---|---|---|
| Accede al juego, a sus archivos o a su memoria | No | No |
| Instala drivers o pide permisos de administrador | No | No |
| Crea mandos virtuales o simula botones | No | No |
| Se conecta a internet | No | No |
| Mira los nombres de los programas abiertos | Solo si usas «Ignorar» | Solo si usas «Ignorar» |
| Lee lo que pulsas en el DualSense | No | Sí, para saber cuánto aprietas R2 |
| Puede influir en cómo aprietas el gatillo | No | Sí, el gatillo vibra y ofrece resistencia |

ARC Raiders [analiza los patrones de uso del mando](https://arcraiders.com/news/ensuring-fair-play), así que **deja los gatillos PS5 apagados al jugar en línea**. Si no quieres correr ningún riesgo, usa el cable y la háptica del propio juego, o pregunta antes a su soporte.

## Ayuda y apoyo

¿Algo no funciona, tienes una idea o lo has probado con otro mando o juego? [Abre un issue](../../issues) y cuéntamelo. Ayuda mucho que incluyas:

- Tu mando y si está conectado por Bluetooth.
- El juego.
- Lo que pone el programa debajo de DualSense, Xbox y Sonido.

También puedes apoyar el proyecto con una estrella, compartiéndolo o proponiendo mejoras en el código.

## Compilar

Ejecuta `compilar.cmd`. Usa el compilador de C# que ya trae Windows y deja el programa en `build\`.

Pruebas sin mando:

```powershell
Start-Process build\VibRaider.exe -ArgumentList '--autotest','resultado.txt' -Wait
```

Prueba con el mando conectado (vibra un segundo y medio y escucha 5):

```powershell
Start-Process build\VibRaider.exe -ArgumentList '--diagnostico','resultado.txt' -Wait
```

## Créditos

- [SAxense](https://github.com/egormanga/SAxense), de Sdore: formato de la háptica por Bluetooth.
- [TriggerEffectGenerator](https://gist.github.com/Nielk1/6d54cc2c00d2201ccb8c2720ad7538db), de Nielk1: efectos de los gatillos.
- [hid-playstation](https://github.com/torvalds/linux/blob/master/drivers/hid/hid-playstation.c), de Linux: estructura de los informes.

Proyecto no oficial, sin relación con Sony, Microsoft ni Embark Studios. Licencia [MIT](LICENSE).
