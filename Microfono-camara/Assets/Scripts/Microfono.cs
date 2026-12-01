using UnityEngine;

// Va en los altavoces (objeto con AudioSource).
// R -> reproduce por los altavoces lo que capta el micrófono.
// T -> finaliza la captación de audio por el micrófono.
[RequireComponent(typeof(AudioSource))]
public class Microfono : MonoBehaviour
{
    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();

        audioSource.clip = Microphone.Start(null, true, 10, 44100);
        audioSource.loop = true;
    }

    void Update()
    {
        // En cada frame verificar si se ha pulsado la tecla para reproducir el audio del micrófono
        if (Input.GetKeyDown(KeyCode.R))
        {
            // Reproducir el clip que se ha vinculado al AudioSource
            audioSource.Play();
        }

        // En cada frame verificar si el usuario ha decidido parar el micrófono
        if (Input.GetKeyDown(KeyCode.T))
        {
            // Finalizar la captación de audio por el micrófono
            Microphone.End(null);
            audioSource.Stop();
        }
    }
}
