using System.IO;
using UnityEngine;

// Va en el objeto que hace de pantalla (necesita un Renderer).
// S -> muestra en la pantalla lo que capta la webcam
// P -> para la captura de vídeo
// X -> guarda un fotograma como PNG en la carpeta "Capturas" del proyecto
public class TV : MonoBehaviour
{
    // Declaración de variables: Material, WebCamTexture y String para
    // almacenar el path del directorio donde almacenar las imágenes.
    private Material tvMaterial;
    private WebCamTexture webcamTexture;
    private string savePath;

    int captureCounter = 1;

    // Ejercicio 5: fotogramas capturados conservados en memoria como imágenes fijas
    public System.Collections.Generic.List<Texture2D> capturas = new System.Collections.Generic.List<Texture2D>();

    // Start is called before the first frame update
    void Start()
    {
        // Inicializar el material al que posteriormente se asignará cada imagen-frame de la cámara.
        // Es necesario obtener el Renderer del objeto sobre el que se pinta, y acceder a su material.
        tvMaterial = GetComponent<Renderer>().material;

        // Usar el constructor de WebCamTexture para inicializar una variable de ese tipo.
        webcamTexture = new WebCamTexture();
        if (WebCamTexture.devices.Length == 0)
            Debug.LogWarning("No se ha encontrado ninguna webcam.");

        // Carpeta "Capturas" junto a Assets; los ficheros serán captura1.png, captura2.png...
        string carpeta = Path.Combine(Application.dataPath, "..", "Capturas");
        Directory.CreateDirectory(carpeta);
        savePath = Path.Combine(carpeta, "captura");
        // Mostrar el nombre de la camara en consola
        if (webcamTexture != null && webcamTexture.deviceName != null)
            Debug.Log("Cámara encontrada: " + webcamTexture.deviceName);
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKey("s"))
        {
            // Asignar a la mainTexture del material lo que capta la cámara e iniciar la captura
            tvMaterial.mainTexture = webcamTexture;
            tvMaterial.color = Color.white; // la pantalla empieza en negro (apagada)
            webcamTexture.Play();
        }
        if (Input.GetKey("p"))
        {
            // Parar la captura de vídeo
            webcamTexture.Stop();
        }
        if (Input.GetKeyDown("x") && webcamTexture.isPlaying)
        {
            // Tomar fotogramas: crear una Texture2D y pasarle la imagen-frame de la cámara
            // como un bloque de píxeles
            Texture2D snapshot = new Texture2D(webcamTexture.width, webcamTexture.height);
            snapshot.SetPixels(webcamTexture.GetPixels());
            snapshot.Apply();

            // Conservarla en memoria como imagen fija
            capturas.Add(snapshot);

            // Almacenar la textura en un fichero
            System.IO.File.WriteAllBytes(savePath + captureCounter.ToString() + ".png", snapshot.EncodeToPNG());
            Debug.Log("Fotograma " + captureCounter + " guardado en " + savePath + captureCounter + ".png (" + capturas.Count + " en memoria)");
            captureCounter++;
        }
    }

    void OnDestroy()
    {
        if (webcamTexture != null) webcamTexture.Stop();
    }
}
