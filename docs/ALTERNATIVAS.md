# Otras soluciones

*[English](ALTERNATIVES.md)*

Hay dos caminos: **imitar** la háptica a partir del sonido, como este proyecto, o **recuperar la original** haciendo creer al juego que el DualSense está conectado por cable.

Las alternativas de la tabla no se han probado aquí. La información sale de sus propias páginas.

| Solución | Háptica original | Qué necesita | Inconveniente |
|---|---|---|---|
| Este proyecto | No | Nada | Es una aproximación |
| [dualsense-bt-audio](https://github.com/Ememas07/dualsense-bt-audio) | No, usa el sonido de Windows | Nada | También es una aproximación. Usa además el altavoz del mando |
| [DualSense Client](https://github.com/DualSenseClient/DualSenseClient) | Sí, con su mando virtual. Sin él, usa el sonido | .NET 10. Para el mando virtual, un driver | Es más completo, pero con más opciones que configurar |
| Cable USB | Sí | Un cable | El cable |
| [DS5Dongle](https://github.com/awalol/DS5Dongle) | Sí | Una Raspberry Pi Pico 2 W | Hay que comprar y programar la placa |
| [DS-HapticLink](https://github.com/SURTUR-00/DS-HapticLink), [ds5haptics](https://github.com/alvarezdanielroberto-droid/ds5haptics), [DS5 Untethered](https://github.com/Midzer00/ds5-untethered) | Sí | Un mando virtual por USB (usbip-win2) | Instalan un driver |
| DSX | Según su versión | Programa de terceros | Comprueba qué ofrece tu versión |

## Por qué este proyecto no usa un mando virtual

Es la única forma de tener por software la háptica exacta y los gatillos que decide el juego. A cambio exige un driver, y en juegos con anti-cheat a nivel de kernel un dispositivo virtual puede levantar sospechas. Aquí se prefirió no instalar nada.

## Ideas pendientes

- Escuchar solo el sonido del juego (*process loopback* de Windows 10 2004 o posterior), para que la música y los chats no hagan vibrar el mando.
- Vibración en los gatillos de Xbox. XInput no la permite.
- Perfiles por juego.
