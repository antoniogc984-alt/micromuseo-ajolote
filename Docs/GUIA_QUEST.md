# Guía para el día con el visor

Lista corta para aprovechar el tiempo con el Quest 2 compartido.

## Antes de ponértelo
- [ ] Visor y controles con carga; correas de muñeca puestas.
- [ ] Área despejada a los lados y arriba; límite de seguridad configurado (fijo o sentado).
- [ ] El modo desarrollador lo activa quien administra el visor.
- [ ] Cable **USB-C de datos** (no solo de carga).

## Versión web (no necesita cable)
1. Conecta el visor al wifi.
2. Abre **Navegador** y escribe: `antoniogc984-alt.github.io/micromuseo-ajolote`
3. Pulsa **Iniciar experiencia** y acepta el permiso de VR.
4. Recorrido completo: Comenzar → 3 piezas → volver a seleccionar una (no debe sumar) → cierre → Volver a empezar → Silenciar.

## Versión Unity (con cable)
1. Conecta el visor a la computadora por USB-C.
2. En el visor acepta **Permitir depuración USB** (marca «Permitir siempre desde esta computadora»).
3. En la computadora, `adb devices` debe mostrar el visor como `device`. **Toma captura de esta salida: es la evidencia de «dispositivo reconocido».**
4. Instala: `adb install -r Unity/Builds/MicromuseoAjolote.apk`
5. En el visor: **Biblioteca → Orígenes desconocidos → Micromuseo del Ajolote**.
6. Haz el mismo recorrido completo.

## Grabar la evidencia (video de 1 a 2 minutos)
- **En el visor:** botón Meta → barra universal → **Cámara → Grabar video**. Se guarda en el visor; se baja con `adb pull /sdcard/Oculus/VideoShots/ .`
- Graba las dos versiones y muestra: instrucciones, las tres piezas, una selección repetida, el cierre y el reinicio.
- No muestres datos de la cuenta ni contraseñas.

## Qué anotar en la bitácora
- Si el texto se lee bien a esa distancia.
- Si el volumen es cómodo y si se distingue de dónde viene el sonido de cada pieza.
- Si apuntar a las piezas y botones es fácil.
- Cualquier mareo o incomodidad, y la mejora que hagas después.
