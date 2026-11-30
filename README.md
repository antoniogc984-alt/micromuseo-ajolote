# Micromuseo del Ajolote

Experiencia breve de realidad virtual para **Meta Quest 2** sobre el ajolote de Xochimilco, en dos implementaciones que comparten concepto, modelos, sonidos y textos:

| Versión | Tecnología | Cómo se usa |
|---|---|---|
| **Unity** (`Unity/`) | Unity 6000.6 + OpenXR + XR Interaction Toolkit 3.7 | APK Android instalada en el visor |
| **Web** (`Web/`) | HTML + JavaScript + A-Frame 1.8 / WebXR | Abrir en el navegador del Quest: **https://antoniogc984-alt.github.io/micromuseo-ajolote/** |

## La experiencia (2 a 3 minutos)

1. **Bienvenida**: panel con instrucciones breves y botón *Comenzar*.
2. **Tres piezas** frente a la persona, accesibles desde una posición fija:
   - **El ajolote**: modelo 3D del *Ambystoma mexicanum* (neotenia, branquias externas).
   - **Regeneración**: doble hélice de ADN (regenera patas, cola, corazón y cerebro).
   - **Xochimilco**: trajinera sobre el canal con lirios (hábitat y peligro crítico).
3. Al seleccionar cada pieza: aparece su **ficha**, el modelo **da un salto y gira lentamente**, el aro del pedestal **se ilumina** y suena un **audio espacial** que sale del propio modelo.
4. **Progreso**: cada pieza cuenta una sola vez (seleccionarla de nuevo no suma). Al explorar las tres aparece el **cierre**.
5. **Atril de control** (siempre visible): progreso *n / 3*, **Reiniciar** y **Silenciar / Activar sonido**.

### Controles

| Acción | Control |
|---|---|
| Apuntar | Mover cualquiera de los dos controles (rayo rosa) |
| Seleccionar | **Gatillo** (índice) |
| Salir | Botón **Meta/Oculus** del control derecho |

No hay desplazamiento: se recorre sentado o de pie en un solo lugar.

## Estructura del repositorio

```
Web/                      Versión WebXR (se publica tal cual en GitHub Pages)
  index.html              Escena A-Frame
  js/componentes.js       Paneles, botones, mural y piezas
  js/museo.js             Lógica: bienvenida, progreso sin duplicados, cierre, reinicio, audio
  assets/contenido.json   Textos (los usa también Unity)
  assets/models/*.glb     Modelos glTF
  assets/audio/*.ogg      Sonidos
Unity/                    Proyecto Unity (sin Library/Temp)
  Assets/Micromuseo/      Scripts, escena, modelos FBX, audio, contenido.json, mural
  Packages/ ProjectSettings/
Recursos/                 Fuentes para regenerar los recursos
  blender/modelos.py      Modelado procedural de las tres piezas (Blender 5.2) → .glb y .fbx
  audio-src/sintetizar.py Síntesis de todos los sonidos (Python + NumPy) → .ogg
Docs/                     Ficha técnica, bitácora, reflexión y guía de prueba en el visor
```

## Ejecutar

### Web
- **En el Quest 2**: abrir el navegador, ir a la URL de arriba, pulsar **Iniciar experiencia** (habilita el audio y entra a VR) y aceptar el permiso de realidad virtual.
- **En computadora** (solo ensayo): `cd Web && python3 -m http.server 8000` y abrir `http://localhost:8000`. WebXR requiere HTTPS en el visor; localhost sirve para ensayar con el mouse.

### Unity
1. Abrir `Unity/` con **Unity 6000.6.11f1** que tenga **Android Build Support** (OpenJDK, SDK y NDK).
2. Menú **Micromuseo → 1. Configurar proyecto para Quest** (Android, IL2CPP, ARM64, OpenXR con Meta Quest Support y Oculus Touch Controller Profile).
3. Menú **Micromuseo → 2. Construir escena** (genera `Assets/Micromuseo/Escenas/Micromuseo.unity`).
4. Conectar el visor por USB-C con depuración USB aceptada y usar **File → Build And Run**, o **Micromuseo → 3. Generar APK** e instalar con `adb install -r Unity/Builds/MicromuseoAjolote.apk`.

El APK compilado se publica en la sección **Releases** del repositorio.

## Créditos

- Concepto, modelos 3D, mural, sonidos y código: **[TU NOMBRE COMPLETO]**, con asistencia de IA (ver abajo).
- Modelos 3D generados por script en **Blender** (`Recursos/blender/modelos.py`); no se usaron modelos de terceros.
- Sonidos sintetizados con **Python/NumPy** (`Recursos/audio-src/sintetizar.py`); no se usaron grabaciones de terceros.
- Bibliotecas: [A-Frame](https://aframe.io) (MIT), Unity XR Interaction Toolkit y OpenXR Plugin (Unity Companion License), TextMeshPro.
- Datos sobre el ajolote: CONABIO, UICN (Lista Roja: *Ambystoma mexicanum*, en peligro crítico) y Nowoshilow et al. (2018), *The axolotl genome and the evolution of key tissue formation regulators*, Nature 554.

## Uso de IA

Se usó un asistente de IA (Claude) para generar el código de modelado procedural en Blender, la síntesis de audio, la escena A-Frame, los scripts de Unity y el borrador de la documentación. Todo se revisó, se probó y se ajustó; las decisiones de diseño, la validación en el visor y la reflexión son propias. Detalle en `Docs/FICHA_TECNICA.md`.
