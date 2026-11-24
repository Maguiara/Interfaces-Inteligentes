using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

/**
 * Automatiza la configuración del codelab de AR Foundation:
 *   menú  AR Codelab → Configurar todo
 *   menú  AR Codelab → Usar modelo de araña
 * Se ejecuta solo una vez automáticamente al compilar por primera vez.
 */
[InitializeOnLoad]
public static class ARCodelabSetup
{
    const string Pkg = "Assets/Starter Package/";
    const string ScenePath = "Assets/Scenes/ARCarScene.unity";
    const string DoneMarker = "Library/ARCodelabSetupDone";

    static ARCodelabSetup()
    {
        if (File.Exists(DoneMarker)) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(DoneMarker)) return;
            File.WriteAllText(DoneMarker, "ok");
            ConfigureAll();
        };
    }

    static void Log(string msg) => Debug.Log("[ARCodelab] " + msg);

    [MenuItem("AR Codelab/Configurar todo")]
    public static void ConfigureAll()
    {
        Step("Plataforma y Player Settings", ConfigurePlatform);
        Step("XR Plug-in Management (ARCore + XR Simulation)", ConfigureXR);
        Step("URP AR Background", () =>
        {
            AddARBackground("Assets/Settings/Mobile_Renderer.asset");
            AddARBackground("Assets/Settings/PC_Renderer.asset");
        });
        Step("Modelo de araña", () => UseSpiderModel(false));
        Step("Escena", BuildScene);
        AssetDatabase.SaveAssets();
        Log("CONFIGURACIÓN TERMINADA");
    }

    static void Step(string name, System.Action action)
    {
        try { action(); Log("OK: " + name); }
        catch (System.Exception e) { Debug.LogError("[ARCodelab] FALLO en " + name + ": " + e); }
    }

    // ---------- 1. Plataforma ----------
    static void ConfigurePlatform()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        if ((int)PlayerSettings.Android.minSdkVersion < 26)
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
    }

    // ---------- 2. XR ----------
    static void ConfigureXR()
    {
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
        if (perTarget == null) throw new System.Exception("No hay XRGeneralSettingsPerBuildTarget; abre Project Settings > XR Plug-in Management una vez.");

        Assign(perTarget, BuildTargetGroup.Android, "UnityEngine.XR.ARCore.ARCoreLoader");
        Assign(perTarget, BuildTargetGroup.Standalone, "UnityEngine.XR.Simulation.SimulationLoader");
    }

    static void Assign(XRGeneralSettingsPerBuildTarget perTarget, BuildTargetGroup group, string loader)
    {
        var settings = perTarget.SettingsForBuildTarget(group);
        if (settings == null || settings.Manager == null)
        {
            Debug.LogWarning("[ARCodelab] Sin settings XR para " + group + "; actívalo a mano en XR Plug-in Management.");
            return;
        }
        if (settings.Manager.activeLoaders.Any(l => l != null && l.GetType().FullName == loader)) return;
        XRPackageMetadataStore.AssignLoader(settings.Manager, loader, group);
    }

    // ---------- 3. URP ----------
    static void AddARBackground(string path)
    {
        var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
        if (data == null || data.rendererFeatures.Any(f => f is ARBackgroundRendererFeature)) return;

        var feature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
        feature.name = "ARBackgroundRendererFeature";
        AssetDatabase.AddObjectToAsset(feature, data);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);

        var so = new SerializedObject(data);
        var features = so.FindProperty("m_RendererFeatures");
        var map = so.FindProperty("m_RendererFeatureMap");
        features.arraySize++;
        features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
        map.arraySize++;
        map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(data);
    }

    // ---------- 4. Araña ----------
    [MenuItem("AR Codelab/Usar modelo de araña")]
    static void UseSpiderModelMenu() => UseSpiderModel(true);

    static void UseSpiderModel(bool verbose)
    {
        var model = AssetDatabase.FindAssets("spider t:GameObject")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => !p.StartsWith(Pkg))
            .OrderBy(p => p.EndsWith(".prefab") ? 0 : 1) // preferimos prefabs del asset
            .Select(p => AssetDatabase.LoadAssetAtPath<GameObject>(p))
            .FirstOrDefault(g => g != null && g.GetComponentInChildren<Renderer>() != null);

        if (model == null)
        {
            var msg = "No hay ningún modelo con 'spider' en el nombre. Importa el asset de araña " +
                      "(Window > Package Manager > My Assets > Download/Import) y usa AR Codelab > Usar modelo de araña.";
            Debug.LogWarning("[ARCodelab] " + msg);
            if (verbose) EditorUtility.DisplayDialog("AR Codelab", msg, "OK");
            return;
        }

        // Tamaño de referencia: el del paquete.
        float targetSize = MaxExtent(AssetDatabase.LoadAssetAtPath<GameObject>(Pkg + "Package Prefab.prefab"));
        if (targetSize <= 0) targetSize = 0.2f;

        var root = new GameObject("Spider Prefab") { tag = "Spider" };
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        foreach (var c in visual.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

        float size = MaxExtent(visual);
        if (size > 0) visual.transform.localScale *= targetSize / size;

        // Apoyar la araña sobre el plano (y = 0) y ajustar el collider trigger.
        var b = Bounds(root);
        visual.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
        b = Bounds(root);
        var box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = b.center;
        box.size = b.size;

        var sb = root.AddComponent<SpiderBehaviour>();
        sb.TintModel = false;

        PrefabUtility.SaveAsPrefabAsset(root, Pkg + "Spider Prefab.prefab"); // mismo GUID
        Object.DestroyImmediate(root);
        Log("Spider Prefab usa ahora el modelo: " + AssetDatabase.GetAssetPath(model));
        if (verbose) EditorUtility.DisplayDialog("AR Codelab", "Spider Prefab actualizado con " + model.name, "OK");
    }

    static float MaxExtent(GameObject prefab)
    {
        if (prefab == null) return 0;
        bool temp = !prefab.scene.IsValid();
        var go = temp ? (GameObject)Object.Instantiate(prefab) : prefab;
        var s = Bounds(go).size;
        if (temp) Object.DestroyImmediate(go);
        return Mathf.Max(s.x, s.y, s.z);
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // ---------- 5. Escena ----------
    static void BuildScene()
    {
        var current = EditorSceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(current.path) && current.isDirty &&
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Selection.activeObject = null;
        if (!EditorApplication.ExecuteMenuItem("GameObject/XR/AR Session"))
            new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));
        Selection.activeObject = null;
        bool menuOk = EditorApplication.ExecuteMenuItem("GameObject/XR/XR Origin (Mobile AR)");
        var origin = Object.FindFirstObjectByType<XROrigin>(FindObjectsInactive.Include);
        Log("Menú XR Origin: " + menuOk + ", encontrado: " + (origin != null));
        if (origin == null) origin = CreateXROrigin();
        if (Object.FindFirstObjectByType<ARSession>(FindObjectsInactive.Include) == null)
            new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));
        var originGo = origin.gameObject;

        var planes = GetOrAdd<ARPlaneManager>(originGo);
        planes.planePrefab = Load(Pkg + "Driving Surface Plane.prefab");
        planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        var raycast = GetOrAdd<ARRaycastManager>(originGo);
        var surface = GetOrAdd<DrivingSurfaceManager>(originGo);
        surface.PlaneManager = planes;
        surface.RaycastManager = raycast;

        // Retícula
        var reticleGo = (GameObject)PrefabUtility.InstantiatePrefab(Load(Pkg + "Reticle Prefab.prefab"));
        var reticle = GetOrAdd<ReticleBehaviour>(reticleGo); // el prefab no lo trae
        reticle.DrivingSurfaceManager = surface;
        PrefabUtility.RecordPrefabInstancePropertyModifications(reticle);

        // Managers
        var carManager = new GameObject("Car Manager").AddComponent<CarManager>();
        carManager.CarPrefab = Load(Pkg + "Car Prefab.prefab");
        carManager.Reticle = reticle;
        carManager.DrivingSurfaceManager = surface;

        var packageSpawner = new GameObject("Package Spawner").AddComponent<PackageSpawner>();
        packageSpawner.DrivingSurfaceManager = surface;
        packageSpawner.PackagePrefab = Load(Pkg + "Package Prefab.prefab");

        var spiderSpawner = new GameObject("Spider Spawner").AddComponent<SpiderSpawner>();
        spiderSpawner.DrivingSurfaceManager = surface;
        spiderSpawner.SpiderPrefab = Load(Pkg + "Spider Prefab.prefab");

        new GameObject("Score Manager").AddComponent<ScoreManager>();

        // Luz con estimación de iluminación
        var cam = origin.Camera;
        var camManager = cam.GetComponent<ARCameraManager>();
        camManager.requestedLightEstimation =
            UnityEngine.XR.ARFoundation.LightEstimation.MainLightDirection |
            UnityEngine.XR.ARFoundation.LightEstimation.MainLightIntensity |
            UnityEngine.XR.ARFoundation.LightEstimation.AmbientSphericalHarmonics;

        var lightGo = new GameObject("Directional Light");
        lightGo.transform.rotation = Quaternion.Euler(50, -30, 0);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
        var estimation = lightGo.AddComponent<LightEstimation>();
        estimation.ARCameraManager = camManager;
        estimation.Light = light;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Log("Escena creada en " + ScenePath);
    }

    // Equivalente a GameObject > XR > XR Origin (Mobile AR)
    static XROrigin CreateXROrigin()
    {
        var originGo = new GameObject("XR Origin (Mobile AR)");
        var origin = originGo.AddComponent<XROrigin>();
        var offset = new GameObject("Camera Offset");
        offset.transform.SetParent(originGo.transform, false);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        camGo.transform.SetParent(offset.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 20f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<ARCameraManager>();
        camGo.AddComponent<ARCameraBackground>();

        var tpd = camGo.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
        tpd.positionInput = new UnityEngine.InputSystem.InputActionProperty(
            new UnityEngine.InputSystem.InputAction("Position", binding: "<HandheldARInputDevice>/devicePosition"));
        tpd.rotationInput = new UnityEngine.InputSystem.InputActionProperty(
            new UnityEngine.InputSystem.InputAction("Rotation", binding: "<HandheldARInputDevice>/deviceRotation"));

        origin.Camera = cam;
        origin.CameraFloorOffsetObject = offset;
        Log("XR Origin creado a mano");
        return origin;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>(); // en el editor puede ser un "null falso": no usar ??
        return c != null ? c : go.AddComponent<T>();
    }

    static GameObject Load(string path)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (go == null) throw new System.Exception("No encuentro " + path);
        return go;
    }
}
