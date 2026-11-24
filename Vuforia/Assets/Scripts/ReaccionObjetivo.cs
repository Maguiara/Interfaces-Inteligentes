using UnityEngine;

// Se conecta a los eventos On Target Found / On Target Lost del
// DefaultObserverEventHandler de cada ImageTarget.
public class ReaccionObjetivo : MonoBehaviour
{
    [Tooltip("Grados por segundo que gira el objeto mientras se ve el objetivo")]
    public float velocidadGiro = 90f;

    [Tooltip("Sonido opcional que suena al detectar el objetivo")]
    public AudioSource sonido;

    bool detectado;

    void Update()
    {
        if (detectado)
            transform.Rotate(0f, velocidadGiro * Time.deltaTime, 0f, Space.Self);
    }

    public void AlDetectar()
    {
        detectado = true;
        if (sonido != null) sonido.Play();
        Debug.Log(name + ": objetivo detectado");
    }

    public void AlPerder()
    {
        detectado = false;
        if (sonido != null) sonido.Stop();
        Debug.Log(name + ": objetivo perdido");
    }
}
