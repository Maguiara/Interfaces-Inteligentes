# Práctica Vuforia — Interfaces Inteligentes

## Realidad aumentada con dos objetivos de seguimiento

Esta práctica desarrolla una aplicación de realidad aumentada en Unity con Vuforia Engine. La cámara reconoce dos imágenes objetivo y, sobre cada una de ellas, renderiza un objeto 3D diferente: un coche sobre la imagen `CocheNegro` y un cubo sobre la imagen `Astronaut`.

Las pruebas se han realizado en el editor con la webcam del ordenador, mostrando las imágenes objetivo en la pantalla de un móvil, tal como propone el enunciado.

## Ejercicio 1. Creación del proyecto e instalación de Vuforia

**Enunciado:** Crear un proyecto nuevo en Unity, agregar el paquete de Vuforia y sustituir la Main Camera por el prefab ARCamera.

**Archivos y configuración:** `Packages/manifest.json`, `Packages/com.ptc.vuforia.engine-11.4.4.tgz`, `Assets/Editor/Migration/AddVuforiaEnginePackage.cs` y `Assets/Scenes/SampleScene.unity`.

**Descripción de lo realizado:**

Se ha creado un proyecto independiente de las prácticas anteriores, con Unity 6.6 y Universal Render Pipeline (URP). El nombre del proyecto no contiene espacios, siguiendo la recomendación del enunciado.

| Componente | Versión |
|---|---|
| Unity Editor | `6000.6.3f1` |
| Vuforia Engine | `11.4.4` |
| Universal Render Pipeline | `17.6.0` |
| Input System | `1.20.0` |

El enunciado describe la integración de Vuforia en Unity 2017.2 mediante `vuforia-unity-xx-yy-zz.unitypackage` y la opción de XR Settings. En las versiones actuales, Vuforia se distribuye como paquete de Unity: al importar el `.unitypackage` descargado de Vuforia, el script `AddVuforiaEnginePackage.cs` copia el archivo `com.ptc.vuforia.engine-11.4.4.tgz` a `Packages/` y lo registra en `manifest.json` como dependencia local. Ya no es necesario activar Vuforia en Player Settings; sus objetos aparecen en el menú `GameObject > Vuforia Engine`.

En la escena se ha eliminado la Main Camera original y se ha añadido `ARCamera`. Este objeto contiene:

| Componente | Función |
|---|---|
| Camera y Audio Listener | Única cámara y único receptor de audio de la escena |
| Vuforia Behaviour | Inicializa Vuforia y gestiona la imagen de la cámara física |
| Default Initialization Error Handler | Muestra los errores de inicialización, como una licencia no válida |
| Universal Additional Camera Data | Datos de cámara necesarios para URP |

`ARCamera` conserva la etiqueta `MainCamera`, por lo que no existe duplicidad de cámaras ni de Audio Listeners. La escena se completa con una luz direccional y un Global Volume.

## Ejercicio 2. Clave de licencia

**Enunciado:** Crear una clave de licencia en el gestor de licencias de Vuforia y añadirla al proyecto.

**Archivo:** `Assets/Resources/VuforiaConfiguration.asset`.

**Descripción de lo realizado:**

Se ha generado una licencia básica en el License Manager del portal de desarrolladores de Vuforia. La clave se ha introducido desde el botón `Open Vuforia Engine configuration` del componente Vuforia Behaviour de `ARCamera`.

En las versiones actuales la clave no se guarda en el propio componente, sino en el recurso `VuforiaConfiguration`, compartido por todas las escenas del proyecto. La clave es personal y no se reproduce en este documento.

## Ejercicio 3. Objetivos de seguimiento

**Enunciado:** Añadir objetivos de imagen a la escena y asociar a cada uno la imagen que debe seguir.

**Archivos:** `Assets/Targets/CocheNegro.png` y `Assets/Astronaut.jpg`.

**Descripción de lo realizado:**

Se han añadido dos objetos `ImageTarget` desde `GameObject > Vuforia Engine > Image Target`. Cada uno dispone de los componentes Image Target Behaviour, Image Target Preview y Default Observer Event Handler.

En lugar de crear una base de datos en el Target Manager e importarla como paquete, se ha utilizado el tipo de objetivo **From Image**, disponible en Vuforia 10 y posteriores. Con esta opción se asigna directamente una textura del proyecto al Image Target y Vuforia genera el objetivo al iniciar la aplicación. Por ello, `mDataSetPath` queda vacío y no son necesarias la carpeta `Editor/QCAR/ImageTargetTextures` ni las casillas Load y Activate del antiguo Database Load Behaviour.

| Objetivo | Imagen | Ancho físico | Alto físico |
|---|---|---|---|
| `CocheNegro` | `Assets/Targets/CocheNegro.png` | 0,135 m | 0,2 m |
| `Astronaut` | `Assets/Astronaut.jpg` | 0,116 m | 0,2 m |

El tamaño indicado en el Image Target debe aproximarse al tamaño real con el que se muestra la imagen, ya que Vuforia lo utiliza para calcular la escala y la distancia del contenido aumentado.

La imagen del astronauta es la proporcionada en el campus virtual, recomendada por no presentar problemas de reconocimiento. La imagen del coche se ha elegido por tener contornos y contrastes definidos, sin patrones repetitivos.

## Ejercicio 4. Objetos 3D asociados a cada objetivo

**Enunciado:** Asociar a cada objetivo de seguimiento un objeto 3D diferente que se renderice al detectarlo.

**Archivos:** `Assets/Floreswa/Prefabs/free_sedan_low_black.prefab` y `Assets/Scenes/SampleScene.unity`.

**Descripción de lo realizado:**

Cada objeto 3D se ha colocado como hijo de su Image Target. El componente Default Observer Event Handler activa los renderers, colliders y canvas de los hijos cuando el objetivo se detecta y los desactiva cuando se pierde, sin necesidad de código adicional.

| Objetivo | Objeto 3D | Configuración |
|---|---|---|
| `CocheNegro` | `free_sedan_low_black`, coche de la Asset Store | Escala 0,01 dentro de un Image Target de escala 20 |
| `Astronaut` | `Cube`, primitiva de Unity | Escala 0,1, desplazado ligeramente sobre la imagen |

El modelo del coche procede del paquete de la carpeta `Assets/Floreswa`, que incluye varias variantes del sedán con sus materiales. Se ha utilizado la versión de baja poligonización en color negro, acorde con la imagen objetivo. Su escala se ha ajustado para que ocupe aproximadamente la superficie de la imagen.

En la configuración de Vuforia el número máximo de Image Targets simultáneos es `1`. Ambos objetivos se reconocen, pero se siguen de uno en uno: para ver los dos objetos a la vez habría que aumentar `Max Simultaneous Tracked Images` en Vuforia Engine Configuration.

### Script de reacción a la detección

El proyecto incluye [ReaccionObjetivo.cs](Assets/Scripts/ReaccionObjetivo.cs), preparado para conectarse a los eventos `On Target Found` y `On Target Lost` del Default Observer Event Handler:

| Método | Resultado |
|---|---|
| `AlDetectar()` | Empieza a girar el objeto sobre su eje Y y reproduce un sonido opcional |
| `AlPerder()` | Detiene el giro y el sonido |

La velocidad de giro es configurable desde el Inspector (90 grados por segundo por defecto). En la escena guardada este script no está añadido a ningún objeto y los eventos de los Image Targets están vacíos, por lo que el comportamiento entregado es la aparición y desaparición de los modelos que proporciona Vuforia. Para utilizarlo basta con añadirlo al objeto 3D y enlazar sus métodos en los eventos del Image Target correspondiente.

## Organización del proyecto

```text
Assets/
├── Scenes/
│   └── SampleScene.unity
├── Scripts/
│   └── ReaccionObjetivo.cs
├── Targets/
│   └── CocheNegro.png
├── Astronaut.jpg
├── Floreswa/
│   ├── Materials/
│   ├── Models/
│   └── Prefabs/
├── Resources/
│   └── VuforiaConfiguration.asset
└── Editor/
    ├── BuildAndroid.cs
    └── Migration/
        └── AddVuforiaEnginePackage.cs
Packages/
└── com.ptc.vuforia.engine-11.4.4.tgz
Builds/
└── PracticaVuforia.apk
Gifs/
```

## Ejecución

1. Abrir el proyecto con Unity `6000.6.3f1`. Si Vuforia no aparece instalado, comprobar que `Packages/com.ptc.vuforia.engine-11.4.4.tgz` existe y está referenciado en `manifest.json`.
2. Abrir `Assets/Scenes/SampleScene.unity`.
3. Comprobar en `ARCamera > Vuforia Behaviour > Open Vuforia Engine configuration` que hay una clave de licencia válida y que la webcam está seleccionada como dispositivo de cámara.
4. Pulsar Play. La ventana Game muestra la imagen de la webcam.
5. Abrir en el móvil `CocheNegro.png` o `Astronaut.jpg` y mostrarlo a la webcam. Sobre la imagen debe aparecer el coche o el cubo respectivamente, y desaparecer al retirarla.

## Compilación del APK

**Archivo:** [BuildAndroid.cs](Assets/Editor/BuildAndroid.cs).

El APK se genera desde el menú `Build > Android APK` o en modo batch:

```text
Unity.exe -batchmode -quit -projectPath <ruta del proyecto> -buildTarget Android -executeMethod BuildAndroid.Build
```

El script cambia la plataforma a Android, aplica la configuración de la tabla y compila la escena habilitada en Build Profiles en `Builds/PracticaVuforia.apk`.

| Parámetro | Valor |
|---|---|
| Identificador | `com.ull.practicavuforia` |
| Backend de scripting | IL2CPP |
| Arquitectura | ARM64 |
| API mínima | Android 10.0 (API 29) |
| Formato | APK, sin App Bundle ni exportación a Gradle |

La API mínima del proyecto era la 26 y el primer intento de compilación falló: Vuforia Engine 11 exige Android 10.0 (API 29) o superior. Por tanto, la aplicación no se instala en móviles con versiones anteriores.

Para probarla, instalar el APK en el móvil, aceptar el permiso de cámara al abrir la aplicación y enfocar las imágenes objetivo, mostradas en la pantalla del ordenador o impresas.

## Comprobaciones y estado de la práctica

Se ha comprobado en el editor, con la webcam, que cada imagen activa su propio objeto 3D y que este sigue la posición y la orientación del móvil. Las demostraciones se encuentran en la carpeta `Gifs/`.

Se ha generado el APK `Builds/PracticaVuforia.apk`, que compila sin errores. Este documento no da por validado su funcionamiento en el móvil hasta instalarlo y probarlo con las imágenes impresas o mostradas en otra pantalla. La carpeta `PracticaVuforia_BackUpThisFolder_ButDontShipItWithYourGame` que genera Unity no es necesaria para instalar la aplicación.

No se ha generado una compilación para iOS. En ese caso habría que evitar espacios en los nombres de los objetivos, como advierte el enunciado.

## Referencias

- [Vuforia Engine: Getting Started in Unity](https://developer.vuforia.com/library/unity-getting-started).
- [Image Targets from Image](https://developer.vuforia.com/library/objects/image-targets).
- [License Manager de Vuforia](https://developer.vuforia.com/develop/licenses).

El modelo del coche y el resto de recursos externos mantienen sus respectivas licencias.

## Demostración de la práctica

### Objetivo `CocheNegro`

![Demostración del objetivo del coche](Gifs/demostracion%20coche.gif)

### Objetivo `Astronaut`

![Demostración del objetivo del astronauta](Gifs/demostracion%20astronauta.gif)
