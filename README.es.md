<div align="center">

[English](README.md) | **Español**

<img src="logo/portada.gif" width="560" alt="Personaje con casco sujetando un mando que vibra">

# VibRaider: vibración del mando en ARC Raiders por Bluetooth

**Siente ARC Raiders en PC también sin cable.**<br>
Vibración para mandos DualSense (PS5) y Xbox en Windows. También funciona con otros juegos.

<a href="../../releases/latest"><img src="logo/descargar.svg" width="340" alt="Descargar gratis"></a>

[ARC Raiders](#tu-mando-no-vibra-en-arc-raiders-en-pc) · [Cómo se usa](#uso) · [La ventana](#la-ventana-parte-por-parte) · [Actualizaciones](#actualizaciones) · [Compatibilidad](#compatibilidad) · [Ayuda](#ayuda-y-apoyo)

</div>

## Por qué creé esta herramienta

Jugando a ARC Raiders en PC me di cuenta de que la vibración del DualSense solo me funcionaba con el mando conectado por cable. Por Bluetooth no vibraba nada. Con el mando de Xbox Series S/X me encontré con lo mismo: ningún tipo de vibración.

Como no encontré una solución nativa en el juego, me animé a crear esta herramienta. La comparto gratis y con todo el código, por si a ti te pasa lo mismo.

## ¿Tu mando no vibra en ARC Raiders en PC?

Si juegas a ARC Raiders con el mando sin cable y no notas nada, esto es lo que puede hacer VibRaider:

| Tu caso | Con VibRaider |
|---|---|
| DualSense (PS5) por Bluetooth, sin vibración | Vibra con el sonido del juego. Probado en ARC Raiders con la 1.0.4 |
| Mando de Xbox Series X\|S por Bluetooth, sin vibración | Es compatible, pero aún no se ha probado en un mando real por Bluetooth |
| DualSense por cable | No lo necesitas: el juego ya usa su propia háptica |

Elige el perfil **ARC Raiders** para notar pasos suaves, ráfagas más marcadas, explosiones más graves y menos vibración con las voces.

Es una herramienta no oficial. Antes de usarla, lee el apartado sobre [juegos con anti-cheat](#juegos-con-anti-cheat).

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
3. Pulsa **Probar vibración**: vibra primero el lado izquierdo y luego el derecho. Después [ajusta las barras](#cómo-ajustar-las-barras) a tu gusto.
4. Minimízalo y juega. Se queda junto al reloj: doble clic para volver a abrirlo, o clic derecho para salir.

> El programa no está firmado, así que Windows puede mostrar un aviso al abrirlo. Si prefieres no fiarte, revisa el código y compílalo tú.

## La ventana, parte por parte

<p align="center"><img src="docs/ventana.png" width="760" alt="Ventana de VibRaider con ocho números: estado, perfil, audio de, ignorar, retraso, probar vibración, barras y gatillos PS5"></p>

| | Parte | Para qué sirve |
|---|---|---|
| **1** | Estado | Te dice si todo va bien. Verde: funciona. Gris: desactivado o sin conectar. Naranja: hay cortes en la vibración. Rojo: falla el sonido. Con los interruptores eliges qué mandos vibran, y la barra de abajo muestra la vibración en directo |
| **2** | Perfil | **General** sirve para cualquier juego. **ARC Raiders** añade pasos suaves, ráfagas más marcadas, explosiones más graves y menos vibración con las voces. Cada perfil recuerda sus propias barras |
| **3** | Audio de | Qué salida de Windows escucha. Por defecto sigue la que estés usando. Con mezcladores que crean sus propias salidas, como SteelSeries Sonar, elige el canal del juego |
| **4** | Ignorar | Deja fuera el sonido de un programa, como la música o un chat de voz. Mira sus [límites](#limitaciones) |
| **5** | Retraso | Hace que la vibración espere un poco, hasta 400 ms, para que coincida con el sonido de unos auriculares Bluetooth. **Calibrar** te ayuda a [encontrar el valor](#auriculares-bluetooth) |
| **6** | Probar vibración | Hace vibrar primero el lado izquierdo y luego el derecho. Sirve para comprobar el mando sin abrir el juego |
| **7** | Barras | Cambian cómo se siente la vibración. **Restablecer** devuelve las del perfil elegido a su valor inicial |
| **8** | Gatillos PS5 | Resistencia en L2 y R2, y retroceso en R2 cuando está apretado **y** suena un golpe a la vez. Es experimental: [déjalos apagados al jugar en línea](#juegos-con-anti-cheat) |

### Cómo ajustar las barras

Empieza con los valores iniciales y mueve una barra cada vez. El cambio se nota al momento y se guarda solo.

| Barra | Qué controla | Súbela si… | Bájala si… |
|---|---|---|---|
| Intensidad | La fuerza general | La vibración se siente floja | Resulta molesta |
| Frecuencia máxima | Hasta qué frecuencia vibra de forma continua | Quieres más detalle | Notas un zumbido |
| Ignorar sonidos flojos | El volumen mínimo para que vibre | Vibra todo el rato | Se pierden sonidos suaves, como los pasos |
| Detalle de golpes | El ataque seco de disparos e impactos (solo DualSense) | Los disparos se sienten blandos | Los golpes son demasiado secos |

### Auriculares Bluetooth

Con auriculares Bluetooth el sonido suele llegar más tarde que la vibración. Para igualarlos:

1. Ponte los auriculares, conecta el mando y pausa la música o el vídeo.
2. Pulsa **Calibrar**. Suena un «toc» cada segundo y el mando vibra con él.
3. Mueve la barra: súbela si sientes el golpe antes de oírlo, y bájala si lo sientes después.
4. Cuando coincidan, pulsa **Parar**. El valor se guarda solo y sirve para los dos perfiles.

Si usas cable o un receptor USB, lo normal es dejarla en 0.

### Modo oscuro

La ventana usa el tema, claro u oscuro, que tenga Windows al abrirla. En este ejemplo también se ignora Spotify: su música ya no hace vibrar el mando, y el estado del sonido lo indica.

<p align="center"><img src="docs/ventana-oscura.png" width="760" alt="Ventana de VibRaider en modo oscuro, ignorando el sonido de Spotify"></p>

## Actualizaciones

| Versión | Novedades |
|---|---|
| **1.0.4** | Barra de retraso con botón para calibrarla, pensada para auriculares Bluetooth, y seis arreglos |
| 1.0.3 | Ventana nueva con modo oscuro, opción para ignorar el sonido de un programa, barras propias en cada perfil y prueba por lados |
| 1.0.2 | Protección de los motores, vibración más suave cuando el Bluetooth se satura y menos consumo en reposo |
| 1.0.1 | Perfil ARC Raiders (experimental), selector «Audio de» para elegir la salida de sonido y menos retraso en mandos de Xbox |
| 1.0.0 | Primera versión |

**La 1.0.4 está probada en ARC Raiders** con un DualSense por Bluetooth. La barra de retraso y su botón solo se han comprobado sin mando.

**[Ver todas las versiones y descargas](../../releases)**

Para actualizar, cierra VibRaider y cambia tu `VibRaider.exe` por el nuevo. Si lo dejas en la misma carpeta, conservas tus ajustes.

**En desarrollo:** una beta experimental que usa IA de forma local para mejorar la detección del audio. Está enfocada en ARC Raiders, y después quiero trabajar en una versión «general» para todos los juegos. Todavía no tiene fecha.

## Compatibilidad

| Mando | Vibración | Gatillos | Estado |
|---|---|---|---|
| DualSense por Bluetooth | Háptica estéreo | Sí | Vibración probada en ARC Raiders con la 1.0.4. Gatillos **sin probar** en un mando real |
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
- Con auriculares Bluetooth el sonido suele llegar más tarde que la vibración. Puedes [igualarlos](#auriculares-bluetooth) con la barra de retraso, o usar auriculares con cable o con receptor USB.
- Si hay dos DualSense conectados, solo vibra uno.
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

Prueba con el mando conectado (vibra un segundo y medio, escucha 5 y activa los gatillos mientras dura):

```powershell
Start-Process build\VibRaider.exe -ArgumentList '--diagnostico','resultado.txt' -Wait
```

## Créditos

- [SAxense](https://github.com/egormanga/SAxense), de Sdore: formato de la háptica por Bluetooth.
- [TriggerEffectGenerator](https://gist.github.com/Nielk1/6d54cc2c00d2201ccb8c2720ad7538db), de Nielk1: efectos de los gatillos.
- [hid-playstation](https://github.com/torvalds/linux/blob/master/drivers/hid/hid-playstation.c), de Linux: estructura de los informes.

Proyecto no oficial, sin relación con Sony, Microsoft ni Embark Studios. Licencia [MIT](LICENSE).
