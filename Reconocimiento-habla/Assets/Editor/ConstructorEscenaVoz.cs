using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Whisper;
using Whisper.Utils;

// Genera las escenas de la práctica desde el menú "Reconocimiento de habla".
public static class ConstructorEscenaVoz
{
    const string RutaConversacion = "Assets/Scenes/Conversacion.unity";
    const string RutaComprobar = "Assets/Scenes/ComprobarWhisper.unity";
    const string RutaMateriales = "Assets/Materiales";

    const string Formato =
        "Responde SOLO con un JSON con dos campos:\n" +
        "- \"intencion\": lo que quiere el jugador. Elige una de estas: saludar, presentarse, " +
        "saltar, girar, ponerse_rojo, ponerse_azul, despedirse, otra.\n" +
        "- \"respuesta\": lo que le dices al jugador, en español, en una o dos frases cortas.\n";

    [MenuItem("Reconocimiento de habla/Crear escenas")]
    public static void CrearEscenas()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory(RutaMateriales);
        AssetDatabase.Refresh();

        CrearComprobar();
        CrearConversacion();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaConversacion, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Escenas creadas: " + RutaConversacion + " y " + RutaComprobar);
    }

    // Escena del minitutorial: graba 4 segundos y escribe la transcripción en la consola
    static void CrearComprobar()
    {
        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var whisper = CrearWhisper();
        var microfono = whisper.gameObject.AddComponent<MicrophoneRecord>();
        microfono.frequency = 16000;
        microfono.echo = false;
        var local = whisper.gameObject.AddComponent<ComprobarWhisperLocal>();
        local.whisper = whisper;
        local.microfono = microfono;

        // La comprobación del servidor (opción A) queda preparada pero desactivada
        var remoto = new GameObject("WhisperServidor").AddComponent<ComprobarWhisper>();
        remoto.urlWhisper = "http://gpu1.esit.ull.es:4000/v1/audio/transcriptions";
        remoto.claveApi = "MI-CLAVE";
        remoto.gameObject.SetActive(false);
        EditorSceneManager.SaveScene(escena, RutaComprobar);
    }

    static void CrearConversacion()
    {
        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var camara = Camera.main;
        camara.transform.SetPositionAndRotation(new Vector3(0, 2f, -6f), Quaternion.Euler(6, 0, 0));

        // Suelo y personaje
        var suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
        suelo.name = "Suelo";
        suelo.GetComponent<Renderer>().sharedMaterial = CrearMaterial("Suelo", new Color(0.35f, 0.55f, 0.4f));

        var personaje = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        personaje.name = "Personaje";
        personaje.transform.position = new Vector3(0, 1, 0);
        personaje.GetComponent<Renderer>().sharedMaterial = CrearMaterial("Personaje", new Color(0.95f, 0.8f, 0.3f));
        // Los ojos permiten ver hacia dónde mira cuando gira
        var negro = CrearMaterial("Ojos", new Color(0.05f, 0.05f, 0.05f));
        foreach (float x in new[] { -0.17f, 0.17f })
        {
            var ojo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ojo.name = "Ojo";
            Object.DestroyImmediate(ojo.GetComponent<Collider>());
            ojo.transform.SetParent(personaje.transform, false);
            ojo.transform.localPosition = new Vector3(x, 0.55f, -0.43f);
            ojo.transform.localScale = new Vector3(0.14f, 0.1f, 0.14f);
            ojo.GetComponent<Renderer>().sharedMaterial = negro;
        }

        // Textos
        var lienzo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        lienzo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var escalador = lienzo.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920, 1080);
        escalador.matchWidthOrHeight = 0.5f;
        var textoPersonaje = CrearTexto(lienzo.transform, "TextoPersonaje", 1f, -40, 170, 46, Color.white);
        var textoJugador = CrearTexto(lienzo.transform, "TextoJugador", 0f, 100, 130, 40, new Color(1f, 0.92f, 0.6f));
        var ayuda = CrearTexto(lienzo.transform, "TextoAyuda", 0f, 20, 60, 28, Color.white);
        ayuda.text = "Espacio (mantener): hablar     1: Pixel     2: Gorlan, el guardián";

        // Conversación
        var objeto = new GameObject("Conversacion");
        var c = objeto.AddComponent<PersonajeQueEscucha>();
        c.whisperLocal = CrearWhisper();
        c.voz = objeto.AddComponent<VozPersonaje>();
        c.personaje = personaje.GetComponent<Renderer>();
        c.textoPersonaje = textoPersonaje;
        c.textoJugador = textoJugador;
        c.personalidades = new[]
        {
            new PersonajeQueEscucha.Personalidad
            {
                nombre = "Pixel",
                instrucciones = "Eres Pixel, un personaje simpático de un videojuego que habla con el jugador.\n" +
                    Formato + "Ejemplo: {\"intencion\": \"saltar\", \"respuesta\": \"¡Allá voy!\"}"
            },
            new PersonajeQueEscucha.Personalidad
            {
                nombre = "Gorlan, el guardián",
                instrucciones = "Eres Gorlan, el viejo guardián de la puerta de Valdenor en un videojuego. " +
                    "Hablas con el jugador de forma seria, solemne y algo desconfiada, tratándolo de \"forastero\". " +
                    "Aunque refunfuñes, haces lo que te pide.\n" +
                    Formato + "Ejemplo: {\"intencion\": \"saltar\", \"respuesta\": \"Sea, forastero. Pero solo una vez.\"}"
            }
        };
        EditorSceneManager.SaveScene(escena, RutaConversacion);
    }

    // WhisperManager guarda parte de sus ajustes como privados: se rellenan como en el inspector
    static WhisperManager CrearWhisper()
    {
        var manager = new GameObject("Whisper").AddComponent<WhisperManager>();
        var so = new SerializedObject(manager);
        so.FindProperty("modelPath").stringValue = "Whisper/ggml-base.bin";
        so.FindProperty("initOnAwake").boolValue = true;
        so.FindProperty("language").stringValue = "es";
        so.FindProperty("translateToEnglish").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        return manager;
    }

    // Texto centrado sobre una banda oscura, pegado arriba (borde = 1) o abajo (borde = 0)
    static TMP_Text CrearTexto(Transform padre, string nombre, float borde, float y, float alto, float tamano, Color color)
    {
        var fondo = new GameObject("Fondo" + nombre, typeof(Image));
        fondo.transform.SetParent(padre, false);
        fondo.GetComponent<Image>().color = new Color(0, 0, 0, 0.55f);
        var rf = fondo.GetComponent<RectTransform>();
        rf.anchorMin = new Vector2(0.1f, borde);
        rf.anchorMax = new Vector2(0.9f, borde);
        rf.pivot = new Vector2(0.5f, borde);
        rf.anchoredPosition = new Vector2(0, y);
        rf.sizeDelta = new Vector2(0, alto);

        var texto = new GameObject(nombre).AddComponent<TextMeshProUGUI>();
        texto.transform.SetParent(fondo.transform, false);
        texto.rectTransform.anchorMin = Vector2.zero;
        texto.rectTransform.anchorMax = Vector2.one;
        texto.rectTransform.offsetMin = new Vector2(24, 6);
        texto.rectTransform.offsetMax = new Vector2(-24, -6);
        texto.alignment = TextAlignmentOptions.Center;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 20;
        texto.fontSizeMax = tamano;
        texto.color = color;
        return texto;
    }

    static Material CrearMaterial(string nombre, Color color)
    {
        string ruta = RutaMateriales + "/" + nombre + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, ruta);
        }
        material.color = color;
        EditorUtility.SetDirty(material);
        return material;
    }
}
