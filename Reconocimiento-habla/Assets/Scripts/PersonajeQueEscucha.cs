using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using Whisper;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Va en el objeto vacío "Conversacion".
// Espacio (mantener) -> graba la voz; al soltar, el personaje contesta.
// 1 / 2 -> cambia de personalidad (Pixel / guardián).
// Parte del código del guion de la práctica; lo añadido está marcado como AMPLIACIÓN.
public class PersonajeQueEscucha : MonoBehaviour
{
    // ===== AJUSTES (se rellenan en el inspector) =====
    [Header("Whisper")]
    [Tooltip("Activado: opción B, Whisper dentro de Unity. Desactivado: opción A, servidor.")]
    public bool usarWhisperLocal = true;
    public WhisperManager whisperLocal;
    public string urlWhisper = "http://gpu1.esit.ull.es:4000/v1/audio/transcriptions";
    public string modeloWhisper = "whisper-1";

    [Header("Servidor de chat")]
    public string urlChat = "http://gpu1.esit.ull.es:4000/v1/chat/completions";
    public string modeloChat = "ollama/llama3.1:8b";
    public string claveApi = "MI-CLAVE";

    // AMPLIACIÓN 2: cada personalidad tiene sus propias instrucciones
    [Serializable]
    public class Personalidad
    {
        public string nombre;
        [TextArea(6, 14)] public string instrucciones;
    }

    [Header("Personaje")]
    public Personalidad[] personalidades;
    public Renderer personaje;
    public TMP_Text textoPersonaje;
    public TMP_Text textoJugador;

    [Header("Ampliaciones")]
    [Tooltip("Ampliación 3: cuántos mensajes anteriores se envían en cada petición (0 = sin memoria).")]
    public int mensajesMemoria = 10;
    [Tooltip("Ampliación 4: nombres propios del juego, para que Whisper los transcriba mejor.")]
    public string vocabulario = "Pixel, Gorlan, Valdenor.";
    [Tooltip("Ampliación 5: voz del personaje. Si está vacío, solo escribe.")]
    public VozPersonaje voz;

    // ===== FORMATOS JSON que enviamos y recibimos =====
    [Serializable] class RespuestaWhisper { public string text; }
    [Serializable] class Mensaje { public string role; public string content; }
    [Serializable] class PeticionChat { public string model; public float temperature; public float top_p; public int max_tokens; public Mensaje[] messages; }
    [Serializable] class Opcion { public Mensaje message; }
    [Serializable] class RespuestaChat { public Opcion[] choices; }
    [Serializable] class Intencion { public string intencion; public string respuesta; }

    const int SegundosMaximos = 30;   // el tamaño de fragmento de Whisper
    const int Frecuencia = 16000;     // la frecuencia con la que trabaja Whisper

    AudioClip grabacion;      // el audio mientras grabamos
    bool ocupado;             // true mientras se procesa un turno
    string fraseJugador;      // resultado de la Parte 1
    string respuestaModelo;   // resultado de la Parte 3
    int personalidadActual;
    readonly List<Mensaje> memoria = new List<Mensaje>();   // AMPLIACIÓN 3

    void Start()
    {
        CambiarPersonalidad(0);
        if (Microphone.devices.Length == 0)
            textoPersonaje.text = "No se encuentra ningún micrófono.";
    }

    void Update()
    {
        // Pulsar: empieza a grabar (16.000 muestras/s, máximo 30 s)
        if (EspacioPulsado() && !ocupado && grabacion == null && Microphone.devices.Length > 0)
        {
            if (voz != null) voz.Callar();   // para que el micrófono no grabe al personaje
            grabacion = Microphone.Start(null, false, SegundosMaximos, Frecuencia);
            textoJugador.text = "(Escuchando...)";
        }
        // Soltar: empieza el turno de conversación
        else if (EspacioSoltado() && grabacion != null)
        {
            int frecuencia = grabacion.frequency;
            StartCoroutine(Conversar(TerminarGrabacion(), frecuencia));
        }

        if (!ocupado && grabacion == null)
        {
            if (NumeroPulsado(1)) CambiarPersonalidad(0);
            if (NumeroPulsado(2)) CambiarPersonalidad(1);
        }
    }

    // ===== EL TURNO COMPLETO: las cuatro partes en orden =====
    IEnumerator Conversar(float[] muestras, int frecuencia)
    {
        ocupado = true;
        fraseJugador = null;
        respuestaModelo = null;

        // Parte 1: transcripción
        textoJugador.text = "(Transcribiendo...)";
        if (usarWhisperLocal)
            yield return TranscribirLocal(muestras, frecuencia);
        else
            yield return TranscribirServidor(ConvertirAWav(muestras, frecuencia));

        fraseJugador = QuitarRuidos(fraseJugador);
        if (string.IsNullOrWhiteSpace(fraseJugador))
        {
            textoJugador.text = "";
            Decir("No te he oído bien. ¿Puedes repetirlo?");
            ocupado = false;
            yield break;
        }
        textoJugador.text = "Tú: " + fraseJugador;

        // Parte 2: construcción del prompt
        string prompt = ConstruirPrompt(fraseJugador);

        // Parte 3: obtención de la respuesta
        textoPersonaje.text = "(Pensando...)";
        yield return ObtenerRespuesta(prompt);
        if (respuestaModelo == null)
        {
            textoPersonaje.text = "No puedo conectar con el servidor de chat. ¿Estás en la red de la ULL?";
            ocupado = false;
            yield break;
        }
        Recordar(fraseJugador, respuestaModelo);

        // Parte 4: identificación de la intención
        Intencion intencion = IdentificarIntencion(respuestaModelo);
        Actuar(intencion);

        ocupado = false;
    }

    // ===== PARTE 1: TRANSCRIPCIÓN =====

    // Opción B: Whisper dentro de Unity (paquete whisper.unity)
    IEnumerator TranscribirLocal(float[] muestras, int frecuencia)
    {
        whisperLocal.initialPrompt = vocabulario;   // AMPLIACIÓN 4
        var tarea = whisperLocal.GetTextAsync(muestras, frecuencia, 1);
        yield return new WaitUntil(() => tarea.IsCompleted);

        if (tarea.IsFaulted || tarea.Result == null)
            Debug.LogError("Whisper no ha podido transcribir. ¿Está el modelo en StreamingAssets?");
        else
            fraseJugador = tarea.Result.Result.Trim();
    }

    // Opción A: Whisper en un servidor
    IEnumerator TranscribirServidor(byte[] wav)
    {
        var formulario = new WWWForm();
        formulario.AddBinaryData("file", wav, "voz.wav", "audio/wav");  // el audio
        formulario.AddField("model", modeloWhisper);                     // qué modelo usar
        formulario.AddField("language", "es");                           // idioma: español
        formulario.AddField("prompt", vocabulario, Encoding.UTF8);       // AMPLIACIÓN 4

        using (var peticion = UnityWebRequest.Post(urlWhisper, formulario))
        {
            peticion.SetRequestHeader("Authorization", "Bearer " + claveApi);  // la clave
            yield return peticion.SendWebRequest();   // esperamos a Whisper

            if (peticion.result == UnityWebRequest.Result.Success)
                fraseJugador = JsonUtility.FromJson<RespuestaWhisper>(peticion.downloadHandler.text).text.Trim();
            else
                Debug.LogError("Error de Whisper: " + peticion.error);
        }
    }

    // ===== PARTE 2: CONSTRUCCIÓN DEL PROMPT =====
    string ConstruirPrompt(string frase)
    {
        var mensajes = new List<Mensaje>();
        mensajes.Add(new Mensaje { role = "system", content = personalidades[personalidadActual].instrucciones });  // quién es el personaje
        mensajes.AddRange(memoria);                                          // AMPLIACIÓN 3: lo hablado antes
        mensajes.Add(new Mensaje { role = "user", content = frase });        // qué ha dicho el jugador

        var prompt = new PeticionChat
        {
            model = modeloChat,
            temperature = 0.7f,   // algo de variedad, como en el ejercicio previo
            top_p = 0.9f,
            max_tokens = 200,     // margen para que el JSON no se corte
            messages = mensajes.ToArray()
        };
        return JsonUtility.ToJson(prompt);   // lo convertimos en texto JSON para enviarlo
    }

    // AMPLIACIÓN 3: guarda el turno y descarta los mensajes más antiguos.
    // La respuesta se guarda como JSON para que el modelo mantenga el formato.
    void Recordar(string frase, string respuesta)
    {
        memoria.Add(new Mensaje { role = "user", content = frase });
        memoria.Add(new Mensaje { role = "assistant", content = respuesta });
        while (memoria.Count > mensajesMemoria)
            memoria.RemoveRange(0, 2);
    }

    // ===== PARTE 3: OBTENCIÓN DE LA RESPUESTA =====
    IEnumerator ObtenerRespuesta(string prompt)
    {
        using (var peticion = new UnityWebRequest(urlChat, "POST"))
        {
            peticion.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(prompt));
            peticion.downloadHandler = new DownloadHandlerBuffer();
            peticion.SetRequestHeader("Content-Type", "application/json");
            peticion.SetRequestHeader("Authorization", "Bearer " + claveApi);

            yield return peticion.SendWebRequest();   // esperamos al modelo

            if (peticion.result == UnityWebRequest.Result.Success)
                respuestaModelo = JsonUtility.FromJson<RespuestaChat>(peticion.downloadHandler.text).choices[0].message.content;
            else
                Debug.LogError("Error del chat: " + peticion.error);
        }
    }

    // ===== PARTE 4: IDENTIFICACIÓN DE LA INTENCIÓN =====
    Intencion IdentificarIntencion(string texto)
    {
        Intencion i = null;
        try
        {
            // Nos quedamos con lo que hay entre la última { y la última }: a veces el modelo
            // repite el prompt, con su ejemplo en JSON, antes de contestar
            int inicio = texto.LastIndexOf('{'), fin = texto.LastIndexOf('}');
            i = JsonUtility.FromJson<Intencion>(texto.Substring(inicio, fin - inicio + 1));
        }
        catch { }

        // Si el modelo no devolvió un JSON válido, usamos una respuesta por defecto
        if (i == null || string.IsNullOrEmpty(i.respuesta))
            i = new Intencion { intencion = "otra", respuesta = "Perdona, no te he entendido." };
        return i;
    }

    void Actuar(Intencion i)
    {
        Debug.Log("Intención: " + i.intencion);
        switch (i.intencion)
        {
            case "saltar":       StartCoroutine(Saltar());                break;
            case "girar":        StartCoroutine(Girar());                 break;   // AMPLIACIÓN 1
            case "ponerse_rojo": personaje.material.color = Color.red;  break;
            case "ponerse_azul": personaje.material.color = Color.blue; break;
        }
        Decir(i.respuesta);
    }

    // ===== FUNCIONES DE AYUDA =====

    // Escribe la frase y, si hay voz, también la dice (AMPLIACIÓN 5)
    void Decir(string frase)
    {
        textoPersonaje.text = frase;
        if (voz != null) voz.Hablar(frase);
    }

    // Con silencio o ruido Whisper escribe cosas como "[Música]": no son palabras del jugador
    static string QuitarRuidos(string texto)
    {
        return texto == null ? null : Regex.Replace(texto, @"\[[^\]]*\]|\([^)]*\)|\*[^*]*\*", "").Trim();
    }

    // AMPLIACIÓN 2: cambia las instrucciones y olvida la conversación anterior
    void CambiarPersonalidad(int indice)
    {
        if (indice >= personalidades.Length) return;
        personalidadActual = indice;
        memoria.Clear();
        textoJugador.text = "";
        textoPersonaje.text = "Soy " + personalidades[indice].nombre + ". Mantén pulsada la barra espaciadora y háblame.";
    }

    // Para el micrófono y devuelve las muestras grabadas
    float[] TerminarGrabacion()
    {
        // Si se han superado los 30 s la grabación ya se ha parado sola y está completa
        int muestras = Microphone.IsRecording(null) ? Microphone.GetPosition(null) : grabacion.samples;
        float[] datos = new float[Mathf.Max(muestras, 1)];   // el micrófono graba en mono
        grabacion.GetData(datos, 0);
        Microphone.End(null);
        Destroy(grabacion);
        grabacion = null;
        return datos;
    }

    // Escribe la cabecera WAV (44 bytes) y las muestras en 16 bits
    static byte[] ConvertirAWav(float[] muestras, int frecuencia)
    {
        using (var memoriaWav = new MemoryStream())
        using (var w = new BinaryWriter(memoriaWav))
        {
            int bytesAudio = muestras.Length * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytesAudio);
            w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16);
            w.Write((short)1);          // formato PCM
            w.Write((short)1);          // 1 canal (mono)
            w.Write(frecuencia);        // muestras por segundo
            w.Write(frecuencia * 2);    // bytes por segundo
            w.Write((short)2);          // bytes por muestra
            w.Write((short)16);         // bits por muestra
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytesAudio);
            foreach (float m in muestras)
                w.Write((short)(Mathf.Clamp(m, -1f, 1f) * short.MaxValue));
            w.Flush();
            return memoriaWav.ToArray();
        }
    }

    IEnumerator Saltar()
    {
        Vector3 inicio = personaje.transform.position;
        for (float t = 0; t < 0.5f; t += Time.deltaTime)
        {
            personaje.transform.position = inicio + Vector3.up * Mathf.Sin(t / 0.5f * Mathf.PI) * 1.5f;
            yield return null;
        }
        personaje.transform.position = inicio;
    }

    // AMPLIACIÓN 1: una vuelta completa en un segundo
    IEnumerator Girar()
    {
        Quaternion inicio = personaje.transform.rotation;
        for (float t = 0; t < 1f; t += Time.deltaTime)
        {
            personaje.transform.rotation = inicio * Quaternion.Euler(0, 360f * t, 0);
            yield return null;
        }
        personaje.transform.rotation = inicio;
    }

    // Teclado, con el sistema de entrada nuevo o el clásico
    static bool EspacioPulsado()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    static bool EspacioSoltado()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasReleasedThisFrame;
#else
        return Input.GetKeyUp(KeyCode.Space);
#endif
    }

    static bool NumeroPulsado(int numero)
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current[Key.Digit1 + (numero - 1)].wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Alpha0 + numero);
#endif
    }
}
