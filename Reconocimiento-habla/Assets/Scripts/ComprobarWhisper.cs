using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class ComprobarWhisper : MonoBehaviour
{
    public string urlWhisper = "http://MI-SERVIDOR/v1/audio/transcriptions";
    public string modeloWhisper = "whisper-1";
    public string claveApi = "";   // déjalo vacío si el servidor no pide clave
    public int segundos = 4;

    [System.Serializable] class RespuestaWhisper { public string text; }

    IEnumerator Start()
    {
        // 1. ¿Hay micrófono?
        if (Microphone.devices.Length == 0) { Debug.LogError("No se encuentra ningún micrófono."); yield break; }
        Debug.Log("Micrófono: " + Microphone.devices[0] + ". Habla durante " + segundos + " segundos...");

        // 2. Grabar
        AudioClip clip = Microphone.Start(null, false, segundos, 16000);
        yield return new WaitForSeconds(segundos);
        Microphone.End(null);
        float[] datos = new float[clip.samples];
        clip.GetData(datos, 0);

        // 3. Enviar a Whisper
        var formulario = new WWWForm();
        formulario.AddBinaryData("file", ConvertirAWav(datos, clip.frequency), "prueba.wav", "audio/wav");
        formulario.AddField("model", modeloWhisper);
        formulario.AddField("language", "es");

        using (var peticion = UnityWebRequest.Post(urlWhisper, formulario))
        {
            if (claveApi != "") peticion.SetRequestHeader("Authorization", "Bearer " + claveApi);
            yield return peticion.SendWebRequest();

            // 4. Resultado
            if (peticion.result == UnityWebRequest.Result.Success)
                Debug.Log("Whisper ha entendido: " + JsonUtility.FromJson<RespuestaWhisper>(peticion.downloadHandler.text).text);
            else
                Debug.LogError("Error: " + peticion.error + "\n" + peticion.downloadHandler.text);
        }
    }

    static byte[] ConvertirAWav(float[] muestras, int frecuencia)
    {
        using (var memoria = new MemoryStream())
        using (var w = new BinaryWriter(memoria))
        {
            int bytesAudio = muestras.Length * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytesAudio);
            w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16);
            w.Write((short)1); w.Write((short)1);
            w.Write(frecuencia); w.Write(frecuencia * 2);
            w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytesAudio);
            foreach (float m in muestras) w.Write((short)(Mathf.Clamp(m, -1f, 1f) * short.MaxValue));
            w.Flush();
            return memoria.ToArray();
        }
    }
}