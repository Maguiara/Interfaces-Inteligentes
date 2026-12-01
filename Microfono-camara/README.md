# Práctica Micrófono y Cámara — Interfaces Inteligentes

## Componentes de entrada: micrófono y cámara

El objetivo de esta práctica es utilizar componentes de entrada con Unity: el micrófono y la cámara del ordenador. Se reproducen sonidos como respuesta a eventos de la escena, se capta el audio del micrófono para reproducirlo por unos altavoces virtuales y se muestra la imagen de la webcam en la pantalla de una televisión, con la posibilidad de capturar fotogramas.

Las escenas se han desarrollado en el mismo proyecto que la práctica anterior y reutilizan sus guerreros y su script de movimiento. Para no montar cada escena a mano, se ha ampliado la herramienta de editor `ConstructorEscenaPractica4`, que genera automáticamente las tres escenas de esta práctica.

Todas las pruebas se han realizado en el editor, con el micrófono y la webcam del portátil.

## Ejercicio 1. Sonido al alcanzar un objetivo

**Enunciado:** Utilizar la escena de los guerreros y activar la reproducción de alguno de los sonidos incluidos en la carpeta adjunta cuando un guerrero alcanza algún objetivo. Para reproducir sonido en una aplicación Unity es necesario utilizar un objeto AudioSource. El objeto AudioSource reproduce el sonido que contiene un AudioClip, que podemos instanciar arrastrando desde el editor el asset con el clip de audio que esté importado en la escena.

**Archivos:** [SonidoObjetivo.cs](Assets/Scripts/SonidoObjetivo.cs), [MovimientoJugador.cs](Assets/Scripts/MovimientoJugador.cs) y `Assets/Scenes/EscenaSimple.unity`.

**Descripción de lo realizado:**

Se ha preparado una escena con los guerreros de los paquetes Mini Legion: un guerrero que controla el jugador y otro estático que hace de objetivo.

| Objeto | Modelo | Etiqueta | Componentes |
|---|---|---|---|
| `Jugador` | `FootmanHP` | `Jugador` | Rigidbody, collider, `MovimientoJugador`, AudioSource y `SonidoObjetivo` |
| `Estatico` | `FreeLichPolyart` | `Objetivo` | Collider y Rigidbody, sin scripts |

`MovimientoJugador.cs` desplaza al guerrero con WASD mediante `Rigidbody.MovePosition()` en `FixedUpdate()`. El vector de entrada se normaliza para que la velocidad en diagonal no sea mayor y el personaje se orienta al instante en la dirección de avance.

Los sonidos de la carpeta adjunta se han importado en `Assets/Sonidos`. El AudioClip `katana-370403.mp3` se ha arrastrado desde el editor al AudioSource del guerrero, con `Play On Awake` desactivado para que no suene al iniciar la escena.

`SonidoObjetivo.cs` obtiene el AudioSource en `Start()`. En `OnCollisionEnter()` comprueba si el objeto alcanzado tiene la etiqueta `Objetivo` y, en ese caso, llama a `audioSource.Play()`.

El guerrero objetivo no tiene ningún script que lo mueva, pero conserva el Rigidbody del prefab. Por eso, al chocar, el jugador lo empuja.

Se ha utilizado una escena simplificada con dos guerreros, en lugar de la escena completa de la práctica anterior, para aislar la mecánica del sonido. El script funciona igual en cualquier guerrero que tenga un AudioSource y colisione con objetos etiquetados como `Objetivo`.

**Gif de demostración:**

![El guerrero alcanza al objetivo y se reproduce el sonido](gifs/Ejercicio1.gif)

El GIF no contiene audio; el sonido de la katana suena en el momento del choque.

## Ejercicio 2. Reproducción del micrófono

**Enunciado:** Del mismo modo que podemos reproducir un sonido previamente grabado, podemos hacer que se reproduzca el AudioClip que genera el micrófono utilizando la función `Microphone.Start`. Crear una escena en la que estés en un espacio abierto en el que habrá una pantalla central con altavoces que, al pulsar la tecla R, reproduzcan el sonido que se obtenga por el micrófono del dispositivo.

**Archivos:** [Microfono.cs](Assets/Scripts/Microfono.cs) y `Assets/Scenes/EscenaMicrofono.unity`.

**Descripción de lo realizado:**

La escena representa un espacio abierto con una televisión sobre un mueble en el centro y un altavoz a cada lado. El jugador puede moverse con WASD dentro del espacio.

El objeto `Altavoces` contiene el AudioSource y el script `Microfono`, que sigue la plantilla `Recorder` del enunciado. Sus hijos `AltavozIzq` y `AltavozDer` son los modelos de altavoz de la Asset Store y tienen una función visual.

En `Start()` se recupera el AudioSource de los altavoces y se inicia la recogida de audio con `Microphone.Start(null, true, 10, 44100)`. El AudioClip que devuelve se asigna al AudioSource, configurado en bucle:

| Parámetro | Valor | Significado |
|---|---|---|
| Entrada | `null` | Micrófono predeterminado del sistema |
| Bucle | `true` | Al alcanzar la duración máxima se vuelve al principio |
| Duración | 10 s | Duración máxima del AudioClip generado |
| Frecuencia | 44 100 Hz | Frecuencia de muestreo recomendada |

En `Update()` se comprueban las dos condiciones de la plantilla:

| Tecla | Acción |
|---|---|
| R | `audioSource.Play()`: reproduce por los altavoces el clip vinculado al micrófono |
| T | `Microphone.End(null)` y `audioSource.Stop()`: finaliza la captación de audio |

La reproducción va con un pequeño retraso respecto a la voz, porque el AudioSource lee el búfer desde el principio mientras el micrófono sigue escribiendo en él. Tras pulsar T, para volver a captar audio hay que reiniciar la escena, ya que `Microphone.Start()` solo se llama en `Start()`.

El script usa el micrófono predeterminado y no consulta `Microphone.devices` antes de empezar, como recomienda la nota del enunciado. Si no hubiera ningún micrófono, Unity mostraría un error en la consola y los altavoces no reproducirían nada.

**Gif de demostración:**

![Escena con la pantalla central y los altavoces](gifs/Ejercicio2.gif)

El GIF no contiene audio. Muestra la escena después de pulsar R, mientras el jugador se mueve por el espacio; al final se pulsa T.

## Ejercicio 3. Imagen de la cámara en la pantalla

**Enunciado:** Utilizar lo que capta la cámara para reproducirlo en una pantalla ubicada en la escena anterior. Para ver las imágenes grabadas debe asociarse el objeto WebCamTexture al atributo `mainTexture` de un material y seguidamente llamar a la función `Play()` de dicho objeto. A través del objeto Renderer del elemento que se use como pantalla se accede a la propiedad `material` y a su `mainTexture` se le asigna lo que capta la cámara. Para pausar la reproducción basta llamar a la función `Pause()` y, para detenerla, a la función `Stop()`.

**Archivos:** [TV.cs](Assets/Scripts/TV.cs) y `Assets/Scenes/EscenaCamara.unity`.

**Descripción de lo realizado:**

Se ha utilizado la misma televisión `TV LED 30¨` de la escena del micrófono, sobre el mismo mueble. Delante del cristal del modelo se ha colocado un Quad llamado `Pantalla`, con proporción 16:9 y el material `PantallaWebcam`. Este material usa el shader *Universal Render Pipeline/Unlit*, para que la imagen no se vea afectada por la iluminación de la escena. Al empezar está en negro, simulando la televisión apagada.

El script `TV.cs` completa la plantilla del enunciado y está en el objeto `Pantalla`. En `Start()` obtiene el material a través del Renderer y crea un `WebCamTexture` con su constructor.

| Tecla | Acción |
|---|---|
| S | Asigna el `WebCamTexture` a `mainTexture` del material, lo pone en blanco y llama a `Play()` |
| P | Llama a `Stop()`; la pantalla queda congelada en el último fotograma |

Al destruir el objeto se detiene la cámara en `OnDestroy()`, para que no quede ocupada al salir del modo Play.

La televisión se ha montado en una escena propia, `EscenaCamara`, con la misma disposición que la escena del micrófono pero sin los altavoces. Así se pueden probar la cámara y el micrófono por separado. Para tenerlo todo en una sola escena basta con añadir el Quad `Pantalla` con `TV.cs` delante de la televisión de `EscenaMicrofono`.

La tecla P detiene la captura con `Stop()`; la pausa con `Pause()` que menciona el enunciado no se ha asignado a ninguna tecla.

**Gif de demostración:**

![La televisión muestra la imagen de la webcam al pulsar S](gifs/Ejercicio3.gif)

En el GIF se pulsa S para encender la cámara, X para capturar un fotograma y P para detenerla, con lo que la imagen queda congelada.

## Ejercicio 4. Nombre de la cámara en la consola

**Enunciado:** Se debe mostrar el nombre de la cámara en la consola.

**Archivo:** [TV.cs](Assets/Scripts/TV.cs).

**Descripción de lo realizado:**

En `Start()`, después de crear el `WebCamTexture`, se escribe en la consola su propiedad `deviceName` con el mensaje `Cámara encontrada: <nombre>`.

Siguiendo la nota del enunciado, antes se consulta `WebCamTexture.devices`. Si la lista está vacía se muestra el aviso `No se ha encontrado ninguna webcam.`. El script utiliza siempre la cámara predeterminada; no permite elegir entre varias.

## Ejercicio 5. Captura de fotogramas

**Enunciado:** Debe ser posible capturar fotogramas aislados y conservarlos en memoria como imágenes fijas. Se debe crear un objeto para la textura, Texture2D, pasarle la imagen-frame de la cámara como un bloque de píxeles y finalmente almacenar en un fichero dicha textura.

**Archivo:** [TV.cs](Assets/Scripts/TV.cs).

**Descripción de lo realizado:**

Al pulsar X, si la cámara está activa, se sigue el código propuesto en el enunciado:

1. Se crea una `Texture2D` con el ancho y el alto del `WebCamTexture`.
2. Se le pasa el fotograma actual como bloque de píxeles con `SetPixels(webcamTexture.GetPixels())`.
3. Se aplican los cambios con `Apply()`.
4. Se codifica con `EncodeToPNG()` y se guarda con `File.WriteAllBytes()`.

La ruta de guardado (`savePath`) se prepara en `Start()`: es la carpeta `Capturas`, situada junto a `Assets` y creada automáticamente si no existe. Los ficheros se numeran con `captureCounter`: `captura1.png`, `captura2.png`…

Para conservar las imágenes en memoria, cada `Texture2D` se añade también a la lista pública `capturas`, que puede consultarse en el Inspector. Cada textura es una copia independiente del vídeo, de modo que conserva la imagen del momento en que se tomó aunque la cámara siga funcionando. La consola indica la ruta de cada captura y cuántas hay en memoria.

Se ha utilizado `Input.GetKeyDown("x")` en lugar del `Input.GetKey("x")` de la plantilla. Con `GetKey` se guardaría una imagen en cada frame mientras la tecla siguiera pulsada; con `GetKeyDown` se obtiene un único fotograma por pulsación.

Durante las pruebas se han generado `captura1.png` y `captura2.png` en la carpeta `Capturas` del proyecto. No se incluyen en el repositorio porque muestran a personas.

## Herramientas de editor

### ConstructorEscenaPractica4

**Archivo:** [ConstructorEscenaPractica4.cs](Assets/Editor/ConstructorEscenaPractica4.cs).

Esta herramienta, iniciada en la práctica anterior, se ha ampliado con tres nuevas opciones en el menú **Practica 4**:

| Opción | Escena generada |
|---|---|
| Crear escena simple | `EscenaSimple.unity` (ejercicio 1) |
| Crear escena micrófono | `EscenaMicrofono.unity` (ejercicio 2) |
| Crear escena cámara | `EscenaCamara.unity` (ejercicios 3 a 5) |

Al compilar, crea automáticamente las escenas que no existan. Cada opción crea las etiquetas necesarias, coloca los personajes y modelos, los escala y apoya sobre el suelo, convierte sus materiales a URP Lit, añade los componentes y scripts y guarda la escena en Build Profiles.

Para ajustar la pantalla a la televisión, la herramienta añade colliders temporales al modelo y lanza un rayo hacia él para encontrar la superficie del cristal. Coloca el Quad justo delante y después elimina esos colliders.

El archivo también contiene la construcción de la escena de la práctica anterior, que usa scripts que no forman parte de esta carpeta.

### ConfigurarInputAntiguo

**Archivo:** [ConfigurarInputAntiguo.cs](Assets/Editor/ConfigurarInputAntiguo.cs).

El proyecto de Unity 6 tenía activado solo el nuevo Input System, con lo que `Input.GetKeyDown()` e `Input.GetAxisRaw()` de las plantillas lanzaban una excepción. Este script cambia **Project Settings → Player → Active Input Handling** a **Both** al cargar el editor y ofrece reiniciar Unity para aplicarlo. También está disponible en **Practica 4 → Activar Input.GetAxis (Both)**.

## Configuración del proyecto

| Componente | Versión o valor |
|---|---|
| Unity Editor | `6000.6.3f1` |
| Universal Render Pipeline | `17.6.0` |
| Input System | `1.20.0` |
| Active Input Handling | Both |

## Recursos utilizados

| Recurso | Uso en la práctica |
|---|---|
| Mini Legion Footman y Mini Legion Lich (PBR HP Polyart) | Guerrero del jugador y guerrero objetivo |
| Sonidos de la carpeta adjunta (`katana`, `sword-slash`, `relaxing-music-viking-horn`) | Sonido al alcanzar el objetivo |
| TV LED 30¨ | Televisión de las escenas del micrófono y de la cámara |
| JustPlay — Computer devices (Speakers) | Altavoces de la escena del micrófono |

Los recursos externos mantienen sus respectivas licencias.

## Ejecución

1. Abrir el proyecto con Unity `6000.6.3f1`. Si Unity pide reiniciarse para cambiar Active Input Handling, aceptar.
2. Abrir la escena del ejercicio desde `Assets/Scenes` o regenerarla desde el menú **Practica 4**.
3. Pulsar Play y dar el foco a la ventana Game.

| Escena | Controles |
|---|---|
| `EscenaSimple` | WASD para llevar al guerrero hasta el objetivo |
| `EscenaMicrofono` | R para escuchar el micrófono, T para terminar la captación, WASD para moverse |
| `EscenaCamara` | S para encender la cámara, P para pararla, X para capturar un fotograma |

Windows debe permitir a Unity usar el micrófono y la cámara. Para evitar acoples, es preferible probar el micrófono con auriculares.
