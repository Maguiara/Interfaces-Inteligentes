using System.IO;
using UnityEditor;
using UnityEngine;

// Pone Project Settings > Player > Active Input Handling en "Both" para que
// funcione Input.GetAxis (Input Manager antiguo) sin romper el nuevo Input System.
// Unity necesita reiniciarse para aplicar el cambio.
[InitializeOnLoad]
public static class ConfigurarInputAntiguo
{
    const int Both = 2; // 0 = Input Manager antiguo, 1 = Input System nuevo, 2 = ambos

    static ConfigurarInputAntiguo()
    {
        EditorApplication.delayCall += Aplicar;
    }

    [MenuItem("Practica 4/Activar Input.GetAxis (Both)")]
    static void Aplicar()
    {
        Object[] ajustes = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (ajustes.Length == 0) return;

        SerializedObject so = new SerializedObject(ajustes[0]);
        SerializedProperty prop = so.FindProperty("activeInputHandler");
        if (prop == null || prop.intValue == Both) return;

        prop.intValue = Both;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log("[Practica4] Active Input Handling = Both. Reinicia Unity para aplicarlo.");

        if (EditorUtility.DisplayDialog("Practica 4",
                "Se ha cambiado Active Input Handling a \"Both\" para que funcione Input.GetAxis.\nUnity tiene que reiniciarse para aplicarlo.",
                "Reiniciar ahora", "Más tarde"))
        {
            EditorApplication.OpenProject(Directory.GetCurrentDirectory());
        }
    }
}
