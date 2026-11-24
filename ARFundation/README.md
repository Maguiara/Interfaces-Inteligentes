# Práctica AR Foundation — Interfaces Inteligentes

## Juego de realidad aumentada: coche, paquetes y arañas

Esta práctica desarrolla una aplicación de realidad aumentada para Android con Unity, AR Foundation y ARCore. El jugador detecta el suelo con la cámara del móvil, coloca un coche sobre él y lo conduce con una retícula para recoger paquetes. Además de la mecánica del codelab de Google, se ha añadido una araña que resta puntos y una interfaz con la puntuación.

El trabajo parte del paquete inicial del codelab *Create an AR game using Unity's AR Foundation* (`codelab-starter-package.unitypackage`). Sus scripts se han completado y adaptado a AR Foundation 6 y al nuevo Input System de Unity 6.

## Ejercicio 1. Instalación y configuración de AR Foundation

**Enunciado:** Instalar AR Foundation y ARCore, configurar el proyecto para Android y preparar URP para mostrar la imagen de la cámara.

**Archivos y configuración:** `Packages/manifest.json`, `Assets/XR`, `Assets/Settings/Mobile_Renderer.asset` y [ARCodelabSetup.cs](Editor/ARCodelabSetup.cs).

**Descripción de lo realizado:**

Se ha creado un proyecto independiente con Unity 6.6 y Universal Render Pipeline (URP). Se han añadido los paquetes de AR desde Package Manager en las versiones que acompañan al editor.

| Componente | Versión |
|---|---|
| Unity Editor | `6000.6.3f1` |
| AR Foundation | `6.6.2` |
| Google ARCore XR Plugin | `6.6.2` |
| Input System | `1.20.0` |
| Universal Render Pipeline | `17.6.0` |

En XR Plug-in Management se ha asignado **ARCore** a la plataforma Android. En Standalone se ha activado **XR Simulation**, que permite probar la escena en el editor sin móvil. Al instalar los paquetes se crea la carpeta `Assets/XR` con los loaders y los ajustes de ARCore y de la simulación.

La configuración del Player sigue las indicaciones de las diapositivas y de la validación del proyecto:

| Ajuste | Valor |
|---|---|
| Plataforma | Android |
| Minimum API Level | 29 (las diapositivas piden 24 como mínimo) |
| Arquitectura | ARM64 |
| Scripting Backend | IL2CPP |
| Graphics APIs | Solo OpenGLES3 (Vulkan desactivado) |

Para URP se ha añadido **AR Background Renderer Feature** a `Mobile_Renderer` y a `PC_Renderer`. Sin esta característica, la cámara no muestra la imagen real del entorno y el fondo aparece negro.

### Automatización con ARCodelabSetup

Siguiendo la forma de trabajo de prácticas anteriores, se ha creado la herramienta de editor `ARCodelabSetup.cs`. Se ejecuta una sola vez al compilar por primera vez y también está disponible en el menú **AR Codelab → Configurar todo**. Realiza estos pasos:

1. Cambia la plataforma a Android y aplica los ajustes del Player de la tabla anterior.
2. Asigna el loader de ARCore a Android y el de XR Simulation a Standalone.
3. Añade `ARBackgroundRendererFeature` a los renderers de URP si aún no lo tienen.
4. Genera el prefab de la araña a partir del modelo importado (ejercicio 4).
5. Construye la escena `Assets/Scenes/ARCarScene.unity` y la deja como primera escena de la compilación.

Cada paso se ejecuta por separado, de modo que un fallo en uno se muestra en la consola sin detener los demás.

## Ejercicio 2. Escena AR y detección de planos

**Enunciado:** Montar una escena con AR Session y XR Origin, detectar las superficies horizontales y señalar con una retícula el punto del plano al que apunta la cámara.

**Archivos:** [DrivingSurfaceManager.cs](DrivingSurfaceManager.cs) y [ReticleBehaviour.cs](ReticleBehaviour.cs).

**Descripción de lo realizado:**

Se ha eliminado la Main Camera inicial y se han añadido los objetos **AR Session** y **XR Origin (Mobile AR)**. El XR Origin incluye la cámara AR con `ARCameraManager`, `ARCameraBackground` y `TrackedPoseDriver`, que mueve la cámara virtual igual que el móvil.

Sobre el XR Origin se han añadido los managers de AR Foundation:

| Componente | Función |
|---|---|
| AR Session | Controla el ciclo de vida de la sesión AR; sin él no hay seguimiento |
| XR Origin | Convierte las poses del dispositivo al sistema de coordenadas de Unity |
| AR Plane Manager | Detecta planos horizontales e instancia `Driving Surface Plane` sobre cada uno |
| AR Raycast Manager | Lanza rayos contra los planos detectados |
| DrivingSurfaceManager | Bloquea el plano de juego y oculta los demás |

### Retícula

`ReticleBehaviour.cs` completa el TODO del codelab. En cada `Update()` lanza un raycast desde el centro de la pantalla con `ARRaycastManager.Raycast()` y el filtro `TrackableType.PlaneWithinBounds`. Si alcanza un plano, coloca la retícula en el punto de impacto y guarda ese plano en `CurrentPlane`; si no, oculta el modelo de la retícula.

Una vez bloqueado el plano de juego, solo se aceptan los impactos sobre ese plano, comparando su `trackableId`. Así el coche no puede salir hacia otras superficies.

### Bloqueo del plano

`DrivingSurfaceManager.LockPlane()` recorre `PlaneManager.trackables` y desactiva todos los planos menos el elegido. Después se suscribe al evento de cambios para ocultar también los planos que se detecten más tarde.

En AR Foundation 6 el evento `planesChanged` del codelab ya no existe y se ha sustituido por `trackablesChanged`, que entrega un `ARTrackablesChangedEventArgs<ARPlane>` con las listas `added`, `updated` y `removed`. Este es el patrón de las diapositivas: en `added` se oculta el plano nuevo. Si ARCore fusiona el plano bloqueado con otro, `subsumedBy` indica el plano resultante y la referencia se actualiza en `Update()`.

## Ejercicio 3. Coche, paquetes y estimación de luz

**Enunciado:** Colocar el coche al tocar la pantalla sobre un plano, hacer que siga a la retícula, generar paquetes en posiciones aleatorias del plano y ajustar la iluminación virtual a la luz real.

**Archivos:** [CarManager.cs](CarManager.cs), [CarBehaviour.cs](CarBehaviour.cs), [PackageSpawner.cs](PackageSpawner.cs), [PackageBehaviour.cs](PackageBehaviour.cs) y [LightEstimation.cs](LightEstimation.cs).

**Descripción de lo realizado:**

### Creación del coche

`CarManager.cs` instancia `Car Prefab` en la posición de la retícula cuando se toca la pantalla, siempre que la retícula esté sobre un plano y todavía no exista un coche. A continuación bloquea ese plano con `DrivingSurfaceManager.LockPlane()`.

Unity 6 tiene activado solo el nuevo Input System, por lo que `Input.GetMouseButtonDown()` del codelab lanza una excepción. El toque se detecta con `Pointer.current.press.wasPressedThisFrame`, que funciona con la pantalla táctil del móvil y con el ratón en el editor.

### Movimiento del coche

`CarBehaviour.cs` mueve el coche hacia la retícula con `Vector3.MoveTowards()` a una velocidad de 1,2 m/s y lo gira con `Quaternion.Lerp()` hacia la dirección de avance. Se detiene cuando está a menos de 10 cm de la retícula para evitar giros bruscos.

### Paquetes

`PackageSpawner.cs` comprueba en cada frame si hay un plano bloqueado y si el paquete actual ya no existe. En ese caso crea uno nuevo en un punto aleatorio del plano.

`FindRandomLocation()` elige un triángulo de la malla del plano (`ARPlaneMeshVisualizer.mesh`) y un punto aleatorio en su interior, que después convierte a coordenadas del mundo con `TransformPoint()`. La versión original elegía un índice suelto del array de triángulos y podía leer fuera del array de vértices; se ha corregido para tomar siempre un triángulo completo de tres índices.

### Estimación de iluminación

`LightEstimation.cs` completa el TODO del codelab. Se suscribe a `ARCameraManager.frameReceived` y, en cada frame de la cámara, aplica a la luz direccional los valores disponibles en `ARLightEstimationData`: brillo, temperatura de color, corrección de color, dirección y color de la luz principal y armónicos esféricos para la luz ambiental. Cada valor se comprueba con `HasValue`, porque ARCore no proporciona todos en todos los modos.

En el `AR Camera Manager` se han activado los modos **Ambient Spherical Harmonics**, **Main Light Direction** y **Main Light Intensity**. El script se desuscribe del evento en `OnDestroy()`.

## Ejercicio 4. Arañas, puntuación e interfaz

**Enunciado:** Añadir un segundo tipo de objeto que reste puntos al tocarlo y mostrar la puntuación en pantalla.

**Archivos:** [SpiderSpawner.cs](SpiderSpawner.cs), [SpiderBehaviour.cs](SpiderBehaviour.cs), [ScoreManager.cs](ScoreManager.cs) y [CarBehaviour.cs](CarBehaviour.cs).

**Descripción de lo realizado:**

Se han creado las etiquetas `Package` y `Spider`. `Package Prefab` tiene la etiqueta `Package`, y el nuevo `Spider Prefab` la etiqueta `Spider`.

El `Spider Prefab` utiliza el modelo `Spider_Fuga_Baby` del paquete *Spiders* de Bizulka Production. La opción **AR Codelab → Usar modelo de araña** de `ARCodelabSetup` busca el modelo, elimina sus colliders, lo escala al tamaño del paquete, lo apoya sobre el plano y añade un `BoxCollider` en modo **Is Trigger** ajustado a su volumen. El prefab se guarda en la misma ruta para conservar las referencias de la escena.

`SpiderBehaviour.cs` identifica a la araña, igual que `PackageBehaviour`. Si no hay un modelo de araña, tiñe el modelo de oscuro para distinguirlo del paquete; con el modelo importado, `TintModel` queda desactivado.

`SpiderSpawner.cs` sigue el mismo esquema que `PackageSpawner` y reutiliza su `FindRandomLocation()`: si hay un plano bloqueado y no existe ninguna araña, crea una en un punto aleatorio del plano.

### Colisiones y puntuación

El coche tiene `Rigidbody` y los objetos tienen collider trigger, por lo que el contacto se detecta con `OnTriggerEnter()` en `CarBehaviour`:

| Etiqueta | Puntos | Resultado |
|---|---|---|
| `Package` | +1 | Se destruye el paquete y el spawner crea otro |
| `Spider` | −1 | Se destruye la araña y el spawner crea otra |

Antes de llamar a `Destroy()` se desactiva el collider del objeto para que no se cuente dos veces en el mismo frame. Al quedar la referencia del spawner a `null`, en el siguiente `Update()` se genera un objeto nuevo.

`ScoreManager.cs` sigue el patrón singleton (`ScoreManager.Instance`). Guarda la puntuación y actualiza el texto `Puntos: N` en cada cambio con `AddPoints()`. Admite un texto TextMeshPro asignado desde el Inspector. Si no se asigna, crea su propio Canvas en Screen Space - Overlay con un texto en la esquina superior izquierda.

## Escena y componentes principales

| Objeto | Componentes | Función |
|---|---|---|
| AR Session | `ARSession`, `ARInputManager` | Sesión AR |
| XR Origin | `XROrigin`, `ARPlaneManager`, `ARRaycastManager`, `DrivingSurfaceManager` | Seguimiento, planos y raycast |
| Main Camera | `ARCameraManager`, `ARCameraBackground`, `TrackedPoseDriver` | Imagen de la cámara y pose del móvil |
| Reticle | `ReticleBehaviour` | Punto de destino sobre el plano |
| Car Manager | `CarManager` | Creación del coche |
| Package Spawner | `PackageSpawner` | Generación de paquetes |
| Spider Spawner | `SpiderSpawner` | Generación de arañas |
| Score Manager | `ScoreManager` | Puntuación e interfaz |
| Directional Light | `Light`, `LightEstimation` | Iluminación según el entorno real |

## Recursos utilizados

| Recurso | Uso en la práctica |
|---|---|
| Starter package del codelab de Google | Modelos y prefabs del coche, el paquete, la retícula y el plano, y scripts base |
| Spiders — Bizulka Production | Modelo `Spider_Fuga_Baby` de la araña |

Los recursos externos mantienen sus respectivas licencias. Los scripts del codelab conservan su licencia Apache 2.0 de Google.

## Ejecución y compilación

1. Abrir el proyecto con Unity `6000.6.3f1` con Android Build Support instalado.
2. Si es la primera apertura, esperar a que `ARCodelabSetup` termine y comprobar en la consola el mensaje `CONFIGURACIÓN TERMINADA`. Se puede repetir desde **AR Codelab → Configurar todo**.
3. Abrir `Assets/Scenes/ARCarScene.unity`.
4. **Prueba en el editor:** con XR Simulation activo en Standalone, pulsar Play. La cámara se mueve con el ratón y WASD, y un clic coloca el coche.
5. **Prueba en el móvil:** activar las opciones de desarrollador y la depuración USB, y pulsar **Build And Run**. El dispositivo debe ser compatible con ARCore y tener instalado Google Play Services for AR.
6. Mover el móvil despacio hacia el suelo hasta que aparezcan los planos, tocar la pantalla para colocar el coche y apuntar con la retícula para conducirlo.

La compilación generada es `prueba ARFundation.apk`. La carpeta `BackUpThisFolder_ButDontShipItWithYourGame` no es necesaria para instalar la aplicación.

## Incidencias y comprobaciones

- **API de AR Foundation 6:** `planesChanged` ya no existe y se ha sustituido por `trackablesChanged`.
- **Input System:** el `Input` antiguo está desactivado en Unity 6; el toque se lee con `Pointer.current`.
- **Fondo negro en la cámara:** se resolvió añadiendo AR Background Renderer Feature a los renderers de URP.
- **Error en FindRandomLocation:** el índice aleatorio podía salirse del array de vértices; ahora se elige un triángulo completo.
- **Reimportar el starter package:** volver a importar `codelab-starter-package.unitypackage` sobrescribiría los scripts modificados, por lo que no debe hacerse.

La aplicación se ha probado en un móvil Android: se detecta el suelo, se coloca el coche, este sigue a la retícula y la puntuación aumenta al recoger los paquetes. La grabación de la demostración muestra la recogida de paquetes; la resta de puntos al tocar una araña no aparece en ella.

## Referencias

- [Codelab de Google: Create an AR game using Unity's AR Foundation](https://codelabs.developers.google.com/arcore-unity-ar-foundation).
- [Configuración del proyecto para ARCore](https://docs.unity3d.com/Packages/com.unity.xr.arcore@6.0/manual/project-configuration-arcore.html).

## Demostración de la aplicación

![Demostración del coche recogiendo paquetes y arañas en AR](gifs/demostracion.gif)
