# Práctica Reconocimiento de Habla — Interfaces Inteligentes

## Hablar con un personaje usando Whisper

El objetivo de esta práctica es crear un personaje con el que se habla en voz alta. Se mantiene pulsada la barra espaciadora, se dice una frase y el personaje contesta. Si se le pide, también salta, gira o cambia de color.

Cada turno de conversación recorre cuatro partes:

1. **Transcripción:** se graba la voz y Whisper la convierte en texto.
2. **Construcción del prompt:** se junta la frase con las instrucciones del personaje.
3. **Obtención de la respuesta:** el prompt se envía al servicio de chat.
4. **Identificación de la intención:** se lee qué quería el jugador y el personaje actúa.

Whisper se ejecuta dentro de Unity (opción B del minitutorial) y el modelo de lenguaje está en el servidor de la ULL. La opción A, con Whisper en un servidor, también está programada y se elige desde el Inspector.

## Ejercicio previo. Probar el servicio desde PowerShell

**Enunciado:** Comprobar que el servicio de chat responde y ver qué recibe y qué devuelve, ejecutando los ficheros `.bat`.

**Descripción de lo realizado:**

| Fichero | Qué envía |
|---|---|
| `prueba-llm.bat` | Solo un mensaje `user`, sin personalidad |
| `personaje-1.bat` | Un mensaje `system` que define a Pixel, un mensaje `user` y los parámetros `temperature`, `max_tokens` y `top_p` |
| `personaje-2.bat` | Lo mismo, pero con el JSON entre comillas simples y repartido en varias líneas |

`personaje-2.bat` no funciona en Windows. Las comillas simples no agrupan texto en `cmd` y las líneas del JSON no terminan en `^`, así que `curl` no recibe la petición completa. Ese formato es el de una terminal de Linux o macOS. En Windows hay que usar el de `personaje-1.bat`, con las comillas escapadas como `\"`.

Respuestas del servidor de la ULL, en `choices[0].message.content`:

| Fichero | Respuesta |
|---|---|
| `prueba-llm.bat` | «¡Hola! Estoy bien, gracias. ¿Y tú? ¿En qué puedo ayudarte hoy?» |
| `personaje-1.bat` | «¡Hola! Me llamo Pixel.» |

Sin mensaje `system`, el modelo contesta como un asistente genérico. Con él, contesta como el personaje.

La ruta `/v1/models` del servidor solo muestra `llama3.1:8b` y `deepseek-coder:6.7b`. No aparece ningún modelo de Whisper, y por eso la transcripción se hace en local.

## Minitutorial. Comprobar Whisper

**Enunciado:** Preparar un proyecto de Unity que grabe la voz y la pase a texto con Whisper, y confirmarlo con un script de prueba.

**Archivos:** [ComprobarWhisperLocal.cs](Assets/Scripts/ComprobarWhisperLocal.cs), [ComprobarWhisper.cs](Assets/Scripts/ComprobarWhisper.cs) y `Assets/Scenes/ComprobarWhisper.unity`.

**Descripción de lo realizado:**

1. Se ha instalado el paquete `whisper.unity` desde su URL de Git.
2. Se ha guardado el modelo `ggml-base.bin` en `Assets/StreamingAssets/Whisper`.
3. Se ha creado el objeto `Whisper` con esta configuración:

| Componente | Campo | Valor |
|---|---|---|
| Whisper Manager | Model Path | `Whisper/ggml-base.bin` |
| Whisper Manager | Language | `es` |
| Whisper Manager | Translate To English | desactivado |
| Whisper Manager | Init On Awake | activado |
| Microphone Record | Frequency | `16000` |
| Microphone Record | Echo | desactivado |

Al pulsar Play se graban 4 segundos y la transcripción aparece en la consola. La comprobación del servidor (opción A) está en el objeto `WhisperServidor`, desactivado.

## Práctica. El personaje que escucha

**Archivos:** [PersonajeQueEscucha.cs](Assets/Scripts/PersonajeQueEscucha.cs) y `Assets/Scenes/Conversacion.unity`.

### Escena

| Objeto | Descripción |
|---|---|
| `Personaje` | Cápsula en (0, 1, 0). Se le han añadido dos ojos para que se note cuándo gira |
| `Suelo` | Plano |
| `TextoPersonaje` y `TextoJugador` | Textos TextMeshPro, arriba y abajo |
| `Whisper` | Componente `WhisperManager` |
| `Conversacion` | Scripts `PersonajeQueEscucha` y `VozPersonaje` |

### Parte 1. Transcripción

Al pulsar espacio, `Microphone.Start` graba a 16.000 muestras por segundo durante un máximo de 30 segundos, que son la frecuencia y el tamaño de fragmento con los que trabaja Whisper. Al soltar, las muestras se pasan a `GetTextAsync` y una corrutina espera el resultado con `WaitUntil`, de modo que la escena no se congela.

Si se desactiva `usarWhisperLocal`, las muestras se empaquetan como WAV y se envían al servidor en un formulario, como en el guion.

### Parte 2. Construcción del prompt

El prompt contiene un mensaje `system` con las instrucciones del personaje, los mensajes anteriores y un mensaje `user` con la frase nueva. Las instrucciones piden un JSON con dos campos: la intención, elegida de una lista cerrada, y la respuesta.

### Parte 3. Obtención de la respuesta

El prompt se envía por POST a `/v1/chat/completions` con la clave en la cabecera `Authorization`. El texto del modelo llega en `choices[0].message.content`.

### Parte 4. Identificación de la intención

Se toma lo que hay entre la última `{` y la última `}`, por si el modelo añade texto alrededor, y se convierte en un objeto `Intencion`. Un `switch` decide la acción:

| Intención | Acción |
|---|---|
| `saltar` | Da un salto |
| `girar` | Da una vuelta completa |
| `ponerse_rojo` | Se vuelve rojo |
| `ponerse_azul` | Se vuelve azul |
| `saludar`, `presentarse`, `despedirse`, `otra` | Solo habla |

### Cambios respecto al código del guion

- Si se mantiene la tecla más de 30 segundos, la grabación se para sola y `Microphone.GetPosition` deja de servir para saber cuánto se ha grabado. En ese caso se usa el audio completo.
- Con silencio, Whisper escribe cosas como `[Música]`. `QuitarRuidos` elimina lo que va entre corchetes, paréntesis o asteriscos para no enviarlo al chat.
- Si el servidor no responde, el personaje lo indica en vez de decir que no ha entendido la frase.

- El JSON se busca desde la última `{`, no desde la primera. En las pruebas el modelo repitió una vez el prompt entero antes de contestar, y si la copia incluye el JSON de ejemplo la lectura del guion falla.

**Gif de demostración:**

![Conversación con Pixel](gifs/pixel.gif)

Las respuestas son las del modelo del servidor de la ULL. Para esta prueba las frases del jugador se han generado con una voz sintética y se han pasado directamente a Whisper.

## Ampliaciones

### 1. Nuevas intenciones

Se ha añadido `girar` a la lista de las instrucciones y su `case` en el `switch`. La corrutina `Girar` da una vuelta de 360° en un segundo.

### 2. Otra personalidad

El script tiene una lista de personalidades editable desde el Inspector. Con la tecla 1 se habla con Pixel, simpático, y con la 2 con Gorlan, un guardián serio y desconfiado. Las dos comparten el formato JSON y la lista de intenciones, así que solo cambia la forma de hablar. Al cambiar de personaje se borra la memoria.

Respuestas de los dos personajes a las mismas frases:

| Frase | Intención | Pixel | Gorlan |
|---|---|---|---|
| Hola, ¿cómo te llamas? | `presentarse` | Soy Pixel, un personaje de este mundo virtual. | Soy Gorlan, el guardián de la puerta. ¿Qué deseas en Valdenor? |
| Por favor, salta muy alto. | `saltar` | ¡Vale, ¡esto es emocionante! \*salto exagerado\* | Sea, forastero. Pero solo una vez. Y no esperes que te lo haga de nuevo. |
| Gira sobre ti mismo. | `girar` | Genial, estoy girando alrededor de mí mismo... wow, qué vértigo. | Bueno, muy bien. No veo nada interesante en tus movimientos. |
| Ponte de color rojo. | `ponerse_rojo` | Ahora estoy cubierto de un hermoso tono rojizo. | ¿Qué tontería es esta? Pues hazlo, pero no esperes que me divierta viéndote así. |
| Ahora ponte azul. | `ponerse_azul` | Me he transformado en una especie de globo de colores azules brillantes. | Muy bien, forastero. Ya has terminado tu espectáculo de colores |
| ¿De qué color te has puesto primero? | `otra` | Fue rojo, me acuerdo. Me gusta cambiar de color. | Me puse rojo, y después azul. ¿Es una pregunta difícil para alguien como tú? |
| Adiós, hasta mañana. | `despedirse` | Hasta luego, ¡que tengas un día divertido y llena de aventuras! | Adiós, forastero. Que los dioses te protejan en tu viaje. |

La intención fue la correcta en los 14 turnos con ambos personajes: la personalidad cambia el tono, no la clasificación. Al girar y ponerse rojo, Gorlan contesta como si fuera el jugador quien lo hace, un error de coherencia del modelo que no afecta a la acción.

![Conversación con Gorlan](gifs/gorlan.gif)

### 3. Memoria

Los turnos se guardan en una lista y se envían en cada petición: las frases del jugador con el papel `user` y las del personaje con `assistant`. Las respuestas se guardan con su JSON completo para que el modelo siga viendo ejemplos del formato pedido. La pregunta «¿De qué color te has puesto primero?» de la tabla anterior comprueba que funciona: los dos personajes recuerdan que fue el rojo. Solo se conservan los 10 últimos mensajes (`mensajesMemoria`) para que el prompt no crezca sin límite.

### 4. Vocabulario para Whisper

El campo `vocabulario` contiene los nombres propios del juego. Se envía como `prompt` al servidor o como `initialPrompt` a Whisper local.

Se ha probado con la frase «Pixel, vamos a ver a Gorlan a la puerta de Valdenor», dicha por una voz sintética:

| Vocabulario | Transcripción del último nombre |
|---|---|
| Vacío | Boldanet |
| `Pixel, Gorlan, Valdenor.` | Boldan |
| Frase completa con los tres nombres | Voldane |

«Pixel» y «Gorlan» se transcriben bien en los tres casos. El vocabulario cambia el resultado, pero con el modelo `base` y esta voz no ha bastado para acertar «Valdenor». El vocabulario orienta al decoder, no le obliga a elegir esas palabras.

### 5. Voz del personaje

**Archivo:** [VozPersonaje.cs](Assets/Scripts/VozPersonaje.cs).

Unity no incluye síntesis de voz, así que se usa la voz en español de Windows (`System.Speech`) desde un proceso de PowerShell oculto. La frase se envía por la entrada estándar y nunca forma parte del comando, para que un texto escrito por el modelo no se pueda ejecutar. Al empezar a grabar se corta la voz, para que el micrófono no la recoja. Solo funciona en Windows.

## Relación con la teoría

| En el código | En la teoría |
|---|---|
| `Microphone.Start(null, false, 30, 16000)` | Whisper trabaja a 16 kHz y en fragmentos de 30 s |
| `language = "es"` | Token de idioma que recibe el decoder |
| Whisper devuelve texto | Transformer encoder-decoder con atención cruzada sobre el audio |
| El servicio de chat responde | Transformer de solo decoder: predice P(wᵢ \| contexto) a partir de texto |
| `temperature` y `top_p` | Modifican la distribución de la que se elige cada token |
| Mensajes `system`, `user` y `assistant` | Contexto con el que se predice cada token |
| Lista cerrada de intenciones | Clasificación de la intención, como en los sistemas de diálogo clásicos |

## Herramienta de editor

**Archivo:** [ConstructorEscenaVoz.cs](Assets/Editor/ConstructorEscenaVoz.cs).

El menú **Reconocimiento de habla → Crear escenas** genera las dos escenas con sus objetos, materiales y referencias ya conectadas.

## Configuración del proyecto

| Componente | Versión o valor |
|---|---|
| Unity Editor | `6000.6.3f1` |
| Universal Render Pipeline | `17.6.0` |
| Active Input Handling | Input System |
| Allow downloads over HTTP | Always allowed |
| Url Chat | `http://gpu1.esit.ull.es:4000/v1/chat/completions` |
| Modelo Chat | `ollama/llama3.1:8b` |

La tabla del guion pone la ruta de chat también en Url Whisper. Para transcribir, la ruta correcta es `/v1/audio/transcriptions`, que es la que lleva el proyecto.

## Ejecución

Como en las prácticas anteriores, el repositorio contiene los scripts, el informe y los gifs, no el proyecto completo. Las escenas se generan desde el menú **Reconocimiento de habla → Crear escenas**. En el código publicado la clave del servidor aparece como `MI-CLAVE`: hay que poner la del guion en el campo Clave Api.

1. Descargar [ggml-base.bin](https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base.bin) y guardarlo en `Assets/StreamingAssets/Whisper`. No está en el repositorio porque supera el límite de tamaño de GitHub.
2. Conectarse a la red de la ULL o a su VPN: el servidor de chat no es accesible desde fuera.
3. Abrir el proyecto con Unity `6000.6.3f1` y la escena `Assets/Scenes/Conversacion.unity`.
4. Pulsar Play y dar el foco a la ventana Game.

| Tecla | Acción |
|---|---|
| Espacio (mantener) | Hablar |
| 1 | Pixel |
| 2 | Gorlan, el guardián |

Windows debe permitir a Unity usar el micrófono.
