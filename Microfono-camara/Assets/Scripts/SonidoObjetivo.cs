using UnityEngine;

// Va en el guerrero. Cuando alcanza (colisiona con) un objeto con la etiqueta "Objetivo",
// reproduce el AudioClip asignado en su AudioSource.
[RequireComponent(typeof(AudioSource))]
public class SonidoObjetivo : MonoBehaviour
{
    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Objetivo"))
        {
            audioSource.Play();
        }
    }
}
