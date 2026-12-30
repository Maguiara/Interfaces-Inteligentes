using System;
using System.Diagnostics;
using System.Text;
using UnityEngine;

// AMPLIACIÓN 5: el personaje habla con la voz en español que trae Windows.
// Unity no incluye síntesis de voz, así que se lanza un PowerShell oculto que usa
// System.Speech. La frase se envía por la entrada estándar, nunca dentro del comando,
// para que el texto que escribe el modelo no se pueda ejecutar.
public class VozPersonaje : MonoBehaviour
{
    [Tooltip("Velocidad de la voz: de -10 (lenta) a 10 (rápida).")]
    [Range(-10, 10)] public int velocidad = 1;

    Process proceso;

    public void Hablar(string frase)
    {
        Callar();
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        string comando =
            "[Console]::InputEncoding = New-Object Text.UTF8Encoding $false;" +
            "Add-Type -AssemblyName System.Speech;" +
            "$v = New-Object System.Speech.Synthesis.SpeechSynthesizer;" +
            "$v.SelectVoiceByHints('NotSet', 'NotSet', 0, [Globalization.CultureInfo]'es-ES');" +
            "$v.Rate = " + velocidad + ";" +
            "$v.Speak([Console]::In.ReadToEnd())";
        try
        {
            proceso = Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -Command \"" + comando + "\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true
            });
            byte[] datos = Encoding.UTF8.GetBytes(frase);
            proceso.StandardInput.BaseStream.Write(datos, 0, datos.Length);
            proceso.StandardInput.Close();
        }
        catch (Exception e) { UnityEngine.Debug.LogWarning("No se ha podido usar la voz: " + e.Message); }
#endif
    }

    // Corta la frase anterior
    public void Callar()
    {
        if (proceso == null) return;
        try { if (!proceso.HasExited) proceso.Kill(); } catch { }
        proceso.Dispose();
        proceso = null;
    }

    void OnDisable() { Callar(); }
}
