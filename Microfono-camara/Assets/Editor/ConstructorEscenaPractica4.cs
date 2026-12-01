using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Construye la escena "Practica4Escena" automáticamente.
// Menú: Practica 4 > Crear escena. La primera vez que Unity compila este script la crea sola.
[InitializeOnLoad]
public static class ConstructorEscenaPractica4
{
    const string Carpeta = "Assets/Practica4";
    const string CarpetaGen = "Assets/Practica4/Generado";
    const string RutaEscena = "Assets/Scenes/Practica4Escena.unity";

    const string PrefabJugador = "Assets/Mini Legion Footman PBR HP Polyart/Prefabs/FootmanHP.prefab";
    const string PrefabTipo1 = "Assets/Mini Legion Footman PBR HP Polyart/Prefabs/FootmanPolyart.prefab";
    const string PrefabTipo2 = "Assets/Mini Legion Lich PBR HP Polyart/Prefabs/FreeLichPolyart.prefab";

    static readonly Dictionary<Material, Material> conversiones = new Dictionary<Material, Material>();

    static ConstructorEscenaPractica4()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(RutaEscena))
                CrearEscena();
            else if (!File.Exists(RutaEscenaSimple))
                CrearEscenaSimple();
            else if (!File.Exists(RutaEscenaMicrofono))
                CrearEscenaMicrofono();
            else if (!File.Exists(RutaEscenaCamara))
                CrearEscenaCamara();
        };
    }

    const string RutaEscenaCamara = "Assets/Scenes/EscenaCamara.unity";

    // Ejercicio 3: una tele cuya pantalla muestra lo que capta la webcam (WebCamTexture).
    [MenuItem("Practica 4/Crear escena cámara")]
    public static void CrearEscenaCamara()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene abierta = SceneManager.GetSceneAt(i);
            if (abierta.isDirty && !string.IsNullOrEmpty(abierta.path))
                EditorSceneManager.SaveScene(abierta);
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CrearCarpeta(Carpeta);
        CrearCarpeta(CarpetaGen);
        conversiones.Clear();

        Scene escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        Primitiva(PrimitiveType.Plane, "Suelo", Vector3.zero, new Vector3(5, 1, 5), new Color(0.33f, 0.55f, 0.23f), null);

        // Tele importada sobre un mueble
        GameObject tele = new GameObject("Tele");
        Hijo(tele, Primitiva(PrimitiveType.Cube, "Mueble", Vector3.zero, new Vector3(9f, 1f, 1.5f), new Color(0.3f, 0.2f, 0.12f), null), new Vector3(0, 0.5f, 6));
        GameObject modelo = ColocarModelo("Assets/TV LED 30¨/TV LED 30¨/TV LED 30¨ Variant.prefab", "ModeloTV", tele, 8f, true, new Vector3(0, 1f, 6));

        // Pantalla: un Quad delante de la tele con material Unlit; aquí se pinta la webcam
        float ancho = 7.2f;
        Vector3 centro = new Vector3(0, 1f + ancho * 9f / 16f / 2f + 0.6f, 5.2f);
        if (modelo != null)
        {
            Bounds b = Limites(modelo);
            ancho = b.size.x * 0.92f;
            float alto = ancho * 9f / 16f;
            centro = new Vector3(b.center.x, b.max.y - alto / 2f - b.size.x * 0.04f, b.min.z - 0.02f);

            // Buscar la superficie real de la pantalla con un rayo (colliders temporales en el modelo),
            // para que el Quad quede pegado al cristal y no delante del pie de la tele.
            var temporales = new List<MeshCollider>();
            foreach (MeshFilter mf in modelo.GetComponentsInChildren<MeshFilter>())
            {
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                temporales.Add(mc);
            }
            Physics.SyncTransforms();
            if (Physics.Raycast(new Vector3(centro.x, centro.y, b.min.z - 5f), Vector3.forward, out RaycastHit hit, 20f))
                centro.z = hit.point.z - 0.02f;
            foreach (MeshCollider mc in temporales) Object.DestroyImmediate(mc);
        }
        GameObject pantalla = GameObject.CreatePrimitive(PrimitiveType.Quad);
        pantalla.name = "Pantalla";
        pantalla.transform.SetParent(tele.transform, true);
        pantalla.transform.position = centro;
        pantalla.transform.localScale = new Vector3(ancho, ancho * 9f / 16f, 1f);
        Object.DestroyImmediate(pantalla.GetComponent<Collider>());
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        Material matPantalla = new Material(unlit != null ? unlit : ShaderLit());
        matPantalla.SetColor("_BaseColor", Color.black); // apagada hasta pulsar S (TV.cs la pone en blanco)
        Guardar(matPantalla, CarpetaGen + "/PantallaWebcam.mat");
        pantalla.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(CarpetaGen + "/PantallaWebcam.mat");
        pantalla.AddComponent<TV>();

        // Cámara fija mirando a la tele
        Camera cam = Camera.main;
        cam.transform.position = new Vector3(0, 4, -8);
        cam.transform.LookAt(centro);

        EditorSceneManager.SaveScene(escena, RutaEscenaCamara);
        AgregarABuild(RutaEscenaCamara);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = pantalla;
        Debug.Log("[Practica4] Escena cámara creada en " + RutaEscenaCamara);
    }

    const string RutaEscenaMicrofono = "Assets/Scenes/EscenaMicrofono.unity";

    // Ejercicio 2: espacio abierto con una pantalla central y altavoces que,
    // al pulsar R, reproducen lo que capta el micrófono.
    [MenuItem("Practica 4/Crear escena micrófono")]
    public static void CrearEscenaMicrofono()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene abierta = SceneManager.GetSceneAt(i);
            if (abierta.isDirty && !string.IsNullOrEmpty(abierta.path))
                EditorSceneManager.SaveScene(abierta);
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CrearCarpeta(Carpeta);
        CrearCarpeta(CarpetaGen);
        AsegurarTag("Jugador");
        conversiones.Clear();

        Scene escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Espacio abierto
        Primitiva(PrimitiveType.Plane, "Suelo", Vector3.zero, new Vector3(5, 1, 5), new Color(0.33f, 0.55f, 0.23f), null);

        // Pantalla central: la tele importada (TV LED 30¨) sobre un mueble
        GameObject pantalla = new GameObject("Pantalla");
        pantalla.transform.position = new Vector3(0, 0, 6);
        Hijo(pantalla, Primitiva(PrimitiveType.Cube, "Mueble", Vector3.zero, new Vector3(9f, 1f, 1.5f), new Color(0.3f, 0.2f, 0.12f), null), new Vector3(0, 0.5f, 0));
        ColocarModelo("Assets/TV LED 30¨/TV LED 30¨/TV LED 30¨ Variant.prefab", "Tele", pantalla, 8f, true, new Vector3(0, 1f, 6)); // encima del mueble

        // Altavoces: un objeto con AudioSource + script Microfono, y dos cajas de altavoz como hijos
        GameObject altavoces = new GameObject("Altavoces");
        altavoces.transform.position = new Vector3(0, 0, 6);
        AudioSource audio = altavoces.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.loop = true;
        altavoces.AddComponent<Microfono>();
        // Altavoces importados (JustPlay/Computer devices/Speakers) a cada lado de la tele
        string prefabAltavoz = null;
        foreach (string guid in AssetDatabase.FindAssets("Speakers t:Prefab", new[] { "Assets/JustPlay" }))
            prefabAltavoz = AssetDatabase.GUIDToAssetPath(guid);
        foreach (float x in new[] { -6f, 6f })
            ColocarModelo(prefabAltavoz, x < 0 ? "AltavozIzq" : "AltavozDer", altavoces, 2.5f, false, new Vector3(x, 0, 6));

        // El usuario dentro del espacio
        GameObject jugador = Personaje(PrefabJugador, "Jugador", "Jugador", new Vector3(0, 0, -2), null);
        jugador.AddComponent<MovimientoJugador>();

        // Cámara fija mirando a la pantalla
        Camera cam = Camera.main;
        cam.transform.position = new Vector3(0, 5, -12);
        cam.transform.LookAt(new Vector3(0, 2.5f, 4));

        EditorSceneManager.SaveScene(escena, RutaEscenaMicrofono);
        AgregarABuild(RutaEscenaMicrofono);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = altavoces;
        Debug.Log("[Practica4] Escena micrófono creada en " + RutaEscenaMicrofono);
    }

    // Instancia un prefab, lo escala para que mida "tamano" (ancho si porAncho, si no alto)
    // y lo apoya con su base en "base" (posición en el mundo).
    static GameObject ColocarModelo(string rutaPrefab, string nombre, GameObject padre, float tamano, bool porAncho, Vector3 baseMundo)
    {
        GameObject prefab = rutaPrefab != null ? AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab) : null;
        if (prefab == null)
        {
            Debug.LogWarning("[Practica4] No se encontró el prefab " + rutaPrefab);
            return null;
        }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = nombre;
        go.transform.SetParent(padre.transform, true);
        ConvertirMaterialesURP(go);

        Bounds b = Limites(go);
        float actual = porAncho ? Mathf.Max(b.size.x, b.size.z) : b.size.y;
        if (actual > 0.0001f) go.transform.localScale *= tamano / actual;

        b = Limites(go);
        go.transform.position += baseMundo - new Vector3(b.center.x, b.min.y, b.center.z);
        return go;
    }

    static Bounds Limites(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void Hijo(GameObject padre, GameObject hijo, Vector3 posLocal)
    {
        hijo.transform.SetParent(padre.transform, false);
        hijo.transform.localPosition = posLocal;
    }

    const string RutaEscenaSimple = "Assets/Scenes/EscenaSimple.unity";

    // Escena mínima: suelo, un muñeco que se mueve con WASD y otro estático.
    [MenuItem("Practica 4/Crear escena simple")]
    public static void CrearEscenaSimple()
    {
        // Guarda la escena abierta (si ya tiene ruta) antes de cambiar de escena
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene abierta = SceneManager.GetSceneAt(i);
            if (abierta.isDirty && !string.IsNullOrEmpty(abierta.path))
                EditorSceneManager.SaveScene(abierta);
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CrearCarpeta(Carpeta);
        CrearCarpeta(CarpetaGen);
        AsegurarTag("Jugador");
        AsegurarTag("Objetivo");
        conversiones.Clear();

        Scene escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Suelo
        GameObject suelo = Primitiva(PrimitiveType.Plane, "Suelo", Vector3.zero, new Vector3(3, 1, 3), new Color(0.33f, 0.55f, 0.23f), null);

        // Muñeco que se mueve con WASD
        GameObject jugador = Personaje(PrefabJugador, "Jugador", "Jugador", new Vector3(-3, 0, 0), null);
        jugador.AddComponent<MovimientoJugador>();

        // Sonido al alcanzar el objetivo: AudioSource con el AudioClip de la carpeta Sonidos
        AudioSource audio = jugador.AddComponent<AudioSource>();
        audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sonidos/sword-slash-315218.mp3");
        audio.playOnAwake = false;
        jugador.AddComponent<SonidoObjetivo>();

        // Muñeco estático (objetivo): solo collider, sin Rigidbody ni scripts
        GameObject estatico = Personaje(PrefabTipo2, "Estatico", "Objetivo", new Vector3(3, 0, 0), null);
        Object.DestroyImmediate(estatico.GetComponent<Rigidbody>());
        estatico.transform.rotation = Quaternion.Euler(0, -90, 0);

        // Cámara fija
        Camera cam = Camera.main;
        cam.transform.position = new Vector3(0, 10, -12);
        cam.transform.LookAt(Vector3.zero);

        EditorSceneManager.SaveScene(escena, RutaEscenaSimple);
        AgregarABuild(RutaEscenaSimple);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = jugador;
        Debug.Log("[Practica4] Escena simple creada en " + RutaEscenaSimple);
    }

    [MenuItem("Practica 4/Crear escena")]
    public static void CrearEscena()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CrearCarpeta(Carpeta);
        CrearCarpeta(CarpetaGen);
        foreach (string tag in new[] { "Jugador", "tipo 1", "tipo 2", "Cubo", "Cilindro" })
            AsegurarTag(tag);
        conversiones.Clear();

        Scene escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        Terrain terreno = CrearTerreno();
        Decorar(terreno);

        // Objetos de referencia
        GameObject cilindro = Primitiva(PrimitiveType.Cylinder, "Cilindro", new Vector3(-8, 0, 6), new Vector3(1.5f, 1.2f, 1.5f), new Color(0.2f, 0.45f, 1f), terreno);
        cilindro.tag = "Cilindro";
        GameObject cubo = Primitiva(PrimitiveType.Cube, "Cubo", new Vector3(8, 0, 6), new Vector3(1.6f, 1.6f, 1.6f), new Color(1f, 0.85f, 0.1f), terreno);
        cubo.tag = "Cubo";

        // Jugador
        GameObject jugador = Personaje(PrefabJugador, "Jugador", "Jugador", new Vector3(0, 0, -4), terreno);
        jugador.AddComponent<MovimientoJugador>();
        NotificadorJugador notificador = jugador.AddComponent<NotificadorJugador>();

        // Tipo 1 (Footman)
        GameObject t1a = Personaje(PrefabTipo1, "Tipo1_A", "tipo 1", new Vector3(-10, 0, -10), terreno);
        GameObject t1b = Personaje(PrefabTipo1, "Tipo1_B", "tipo 1", new Vector3(10, 0, -10), terreno);
        Tenir(t1a, new Color(1f, 0.7f, 0.7f));
        Tenir(t1b, new Color(1f, 0.7f, 0.7f));

        // Tipo 2 (Lich)
        GameObject t2a = Personaje(PrefabTipo2, "Tipo2_A", "tipo 2", new Vector3(-6, 0, 14), terreno);
        GameObject t2b = Personaje(PrefabTipo2, "Tipo2_B", "tipo 2", new Vector3(6, 0, 14), terreno);
        foreach (var (go, objetivo) in new[] { (t2a, t1a), (t2b, t1b) })
        {
            PerseguidorTipo2 p = go.AddComponent<PerseguidorTipo2>();
            p.notificador = notificador;
            p.objetivoTipo1 = objetivo.transform;
            go.transform.rotation = Quaternion.Euler(0, 180, 0);
        }

        // Cámara fija que ve toda la zona de juego
        Camera cam = Camera.main;
        cam.transform.position = new Vector3(0, 26, -30);
        cam.transform.LookAt(new Vector3(0, 0, 2));
        cam.fieldOfView = 55f;

        // Luz
        Light luz = Object.FindAnyObjectByType<Light>();
        if (luz != null)
        {
            luz.transform.rotation = Quaternion.Euler(45, -30, 0);
            luz.shadows = LightShadows.Soft;
        }

        // UI sencilla
        GameObject ui = new GameObject("IndicadorEstado");
        ui.AddComponent<IndicadorEstado>().notificador = notificador;

        EditorSceneManager.SaveScene(escena, RutaEscena);
        AgregarABuild(RutaEscena);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = jugador;
        Debug.Log("[Practica4] Escena creada en " + RutaEscena);
    }

    // ---------------- Terreno ----------------

    static Terrain CrearTerreno()
    {
        const float tam = 60f, alto = 8f;
        TerrainData datos = new TerrainData { heightmapResolution = 129 };
        datos.size = new Vector3(tam, alto, tam);

        int res = datos.heightmapResolution;
        float[,] alturas = new float[res, res];
        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float u = x / (float)(res - 1) - 0.5f, v = y / (float)(res - 1) - 0.5f;
                float borde = Mathf.Clamp01((Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) - 0.36f) / 0.14f); // colinas en el borde
                float ruido = Mathf.PerlinNoise(x * 0.07f, y * 0.07f);
                alturas[y, x] = borde * borde * (0.4f + 0.6f * ruido);
            }
        datos.SetHeights(0, 0, alturas);

        TerrainLayer hierba = CapaTerreno("Hierba", new Color(0.33f, 0.55f, 0.23f), new Color(0.27f, 0.47f, 0.18f));
        TerrainLayer tierra = CapaTerreno("Tierra", new Color(0.55f, 0.43f, 0.28f), new Color(0.48f, 0.37f, 0.24f));
        datos.terrainLayers = new[] { hierba, tierra };

        // Camino de tierra en forma de cruz por el centro
        datos.alphamapResolution = 128;
        int ar = datos.alphamapResolution;
        float[,,] mapa = new float[ar, ar, 2];
        for (int y = 0; y < ar; y++)
            for (int x = 0; x < ar; x++)
            {
                float u = x / (float)(ar - 1) - 0.5f, v = y / (float)(ar - 1) - 0.5f;
                float camino = Mathf.Clamp01(1f - Mathf.Min(Mathf.Abs(u), Mathf.Abs(v)) / 0.03f);
                camino = Mathf.Max(camino, Mathf.Clamp01(1f - Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 0.12f) / 0.025f));
                mapa[y, x, 0] = 1f - camino;
                mapa[y, x, 1] = camino;
            }
        datos.SetAlphamaps(0, 0, mapa);

        Guardar(datos, CarpetaGen + "/Terreno.asset");

        GameObject go = Terrain.CreateTerrainGameObject(datos);
        go.name = "Terreno";
        go.transform.position = new Vector3(-tam / 2f, 0, -tam / 2f);
        Terrain terreno = go.GetComponent<Terrain>();
        if (GraphicsSettings.currentRenderPipeline != null && GraphicsSettings.currentRenderPipeline.defaultTerrainMaterial != null)
            terreno.materialTemplate = GraphicsSettings.currentRenderPipeline.defaultTerrainMaterial;
        return terreno;
    }

    static TerrainLayer CapaTerreno(string nombre, Color a, Color b)
    {
        const int n = 64;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = nombre + "Tex", wrapMode = TextureWrapMode.Repeat };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                tex.SetPixel(x, y, Color.Lerp(a, b, Mathf.PerlinNoise(x * 0.25f, y * 0.25f)));
        tex.Apply();
        string rutaTex = CarpetaGen + "/" + nombre + ".png";
        File.WriteAllBytes(rutaTex, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(rutaTex);

        TerrainLayer capa = new TerrainLayer
        {
            diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaTex),
            tileSize = new Vector2(4, 4)
        };
        Guardar(capa, CarpetaGen + "/" + nombre + ".terrainlayer");
        return AssetDatabase.LoadAssetAtPath<TerrainLayer>(CarpetaGen + "/" + nombre + ".terrainlayer");
    }

    // ---------------- Decoración ----------------

    static void Decorar(Terrain terreno)
    {
        GameObject deco = new GameObject("Decoracion");
        Random.State estado = Random.state;
        Random.InitState(4);

        Vector3[] arboles =
        {
            new Vector3(-18, 0, -16), new Vector3(-20, 0, 2), new Vector3(-17, 0, 18), new Vector3(-3, 0, 21),
            new Vector3(14, 0, 20), new Vector3(20, 0, 5), new Vector3(18, 0, -14), new Vector3(2, 0, -20),
            new Vector3(-12, 0, -21), new Vector3(12, 0, -21)
        };
        foreach (Vector3 p in arboles)
        {
            GameObject arbol = new GameObject("Arbol");
            arbol.transform.SetParent(deco.transform);
            arbol.transform.position = EnSuelo(p, terreno);
            float s = Random.Range(0.8f, 1.3f);
            GameObject tronco = Primitiva(PrimitiveType.Cylinder, "Tronco", Vector3.zero, new Vector3(0.4f, 1.2f, 0.4f) * s, new Color(0.4f, 0.26f, 0.13f), null);
            tronco.transform.SetParent(arbol.transform, false);
            tronco.transform.localPosition = new Vector3(0, 1.2f * s, 0);
            GameObject copa = Primitiva(PrimitiveType.Sphere, "Copa", Vector3.zero, new Vector3(2.2f, 2.4f, 2.2f) * s, new Color(0.15f, 0.45f, 0.15f), null);
            copa.transform.SetParent(arbol.transform, false);
            copa.transform.localPosition = new Vector3(0, 3.2f * s, 0);
            Object.DestroyImmediate(copa.GetComponent<Collider>());
        }

        Vector3[] rocas =
        {
            new Vector3(-13, 0, 0), new Vector3(15, 0, -4), new Vector3(-6, 0, -15),
            new Vector3(9, 0, 15), new Vector3(-15, 0, 12), new Vector3(4, 0, 4)
        };
        foreach (Vector3 p in rocas)
        {
            Vector3 escala = new Vector3(Random.Range(0.8f, 1.6f), Random.Range(0.5f, 0.9f), Random.Range(0.8f, 1.6f));
            GameObject roca = Primitiva(PrimitiveType.Sphere, "Roca", EnSuelo(p, terreno) + Vector3.up * escala.y * 0.25f, escala, new Color(0.5f, 0.5f, 0.52f), null);
            roca.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
            roca.transform.SetParent(deco.transform);
        }

        // Valla baja alrededor de la zona de juego
        for (int i = -9; i <= 9; i++)
        {
            foreach (Vector3 p in new[] { new Vector3(i * 2.4f, 0, 24), new Vector3(i * 2.4f, 0, -24), new Vector3(24, 0, i * 2.4f), new Vector3(-24, 0, i * 2.4f) })
            {
                GameObject poste = Primitiva(PrimitiveType.Cube, "Poste", EnSuelo(p, terreno) + Vector3.up * 0.5f, new Vector3(0.2f, 1f, 0.2f), new Color(0.55f, 0.38f, 0.2f), null);
                poste.transform.SetParent(deco.transform);
            }
        }

        Random.state = estado;
    }

    // ---------------- Utilidades ----------------

    static GameObject Personaje(string rutaPrefab, string nombre, string tag, Vector3 pos, Terrain terreno)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
        GameObject go = prefab != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(prefab)
            : GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = nombre;
        go.tag = tag;
        go.transform.position = EnSuelo(pos, terreno) + Vector3.up * 0.05f;

        ConvertirMaterialesURP(go);
        // Sin animaciones: se desactiva el Animator de la instancia (el prefab original no se toca)
        foreach (Animator a in go.GetComponentsInChildren<Animator>())
        {
            a.applyRootMotion = false;
            a.enabled = false;
        }

        // Collider ajustado al modelo
        Bounds b = new Bounds(go.transform.position + Vector3.up, Vector3.one);
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        }
        if (go.GetComponent<Collider>() == null)
        {
            CapsuleCollider c = go.AddComponent<CapsuleCollider>();
            float altura = Mathf.Clamp(b.size.y, 1f, 3f);
            c.height = altura;
            c.radius = Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) * 0.35f, 0.3f, 0.7f);
            c.center = new Vector3(0, altura / 2f, 0);
        }

        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb == null) rb = go.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        return go;
    }

    static GameObject Primitiva(PrimitiveType tipo, string nombre, Vector3 pos, Vector3 escala, Color color, Terrain terreno)
    {
        GameObject go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        go.transform.localScale = escala;
        if (terreno != null)
        {
            float mitad = tipo == PrimitiveType.Cylinder ? escala.y : escala.y * 0.5f;
            go.transform.position = EnSuelo(pos, terreno) + Vector3.up * mitad;
        }
        else go.transform.position = pos;
        go.GetComponent<Renderer>().sharedMaterial = MaterialColor(color);
        return go;
    }

    static readonly Dictionary<Color, Material> materialesColor = new Dictionary<Color, Material>();
    static Material MaterialColor(Color c)
    {
        if (materialesColor.TryGetValue(c, out Material m) && m != null) return m;
        m = new Material(ShaderLit());
        m.SetColor("_BaseColor", c);
        m.color = c;
        string ruta = CarpetaGen + "/Color_" + ColorUtility.ToHtmlStringRGB(c) + ".mat";
        Guardar(m, ruta);
        m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        materialesColor[c] = m;
        return m;
    }

    // Los paquetes Mini Legion traen materiales "Standard" (Built-in) que en URP se ven rosas.
    static void ConvertirMaterialesURP(GameObject go)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material orig = mats[i];
                if (orig == null) continue;
                string sh = orig.shader.name;
                // Todo lo que no sea de URP (Standard, Autodesk Interactive de Built-in, Legacy...) se ve rosa
                bool esBuiltIn = !sh.StartsWith("Universal Render Pipeline") && !sh.StartsWith("Shader Graphs/");
                if (!esBuiltIn) continue;
                if (!conversiones.TryGetValue(orig, out Material nuevo) || nuevo == null)
                {
                    string ruta = CarpetaGen + "/" + orig.name + "_" + Mathf.Abs(AssetDatabase.GetAssetPath(orig).GetHashCode()) + "_URP.mat";
                    nuevo = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                    if (nuevo == null)
                    {
                        nuevo = new Material(ShaderLit());
                        if (orig.HasProperty("_MainTex") && orig.GetTexture("_MainTex") != null)
                            nuevo.SetTexture("_BaseMap", orig.GetTexture("_MainTex"));
                        if (orig.HasProperty("_Color"))
                            nuevo.SetColor("_BaseColor", orig.GetColor("_Color"));
                        if (orig.HasProperty("_BumpMap") && orig.GetTexture("_BumpMap") != null)
                        {
                            nuevo.SetTexture("_BumpMap", orig.GetTexture("_BumpMap"));
                            nuevo.EnableKeyword("_NORMALMAP");
                        }
                        if (orig.HasProperty("_MetallicGlossMap") && orig.GetTexture("_MetallicGlossMap") != null)
                        {
                            nuevo.SetTexture("_MetallicGlossMap", orig.GetTexture("_MetallicGlossMap"));
                            nuevo.EnableKeyword("_METALLICSPECGLOSSMAP");
                        }
                        nuevo.SetFloat("_Smoothness", 0.3f);
                        Guardar(nuevo, ruta);
                        nuevo = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                    }
                    conversiones[orig] = nuevo;
                }
                mats[i] = nuevo;
            }
            r.sharedMaterials = mats;
        }
    }

    // Tinte para distinguir a los de tipo 1 del jugador (ambos son Footman).
    static void Tenir(GameObject go, Color tinte)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string ruta = CarpetaGen + "/" + mats[i].name + "_Tipo1.mat";
                Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                if (m == null)
                {
                    m = new Material(mats[i]);
                    m.SetColor("_BaseColor", tinte);
                    Guardar(m, ruta);
                    m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                }
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
    }

    static Shader ShaderLit()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        return s != null ? s : Shader.Find("Standard");
    }

    static Vector3 EnSuelo(Vector3 p, Terrain t)
    {
        if (t == null) return p;
        return new Vector3(p.x, t.SampleHeight(p) + t.transform.position.y, p.z);
    }

    static void Guardar(Object obj, string ruta)
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(ruta) != null) AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CreateAsset(obj, ruta);
    }

    static void CrearCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
        AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
    }

    static void AsegurarTag(string tag)
    {
        SerializedObject tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = tm.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tm.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AgregarABuild(string ruta)
    {
        List<EditorBuildSettingsScene> escenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (escenas.Exists(e => e.path == ruta)) return;
        escenas.Add(new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = escenas.ToArray();
    }
}
