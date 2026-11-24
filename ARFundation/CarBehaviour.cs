using UnityEngine;

/**
 * El coche sigue a la retícula. Al tocar un paquete (tag "Package") suma 1 punto,
 * al tocar una araña (tag "Spider") resta 1. En ambos casos el objeto se destruye
 * y su spawner crea otro en una posición aleatoria del plano bloqueado.
 */
public class CarBehaviour : MonoBehaviour
{
    public ReticleBehaviour Reticle;
    public float Speed = 1.2f;

    private void Update()
    {
        var trackingPosition = Reticle.transform.position;
        if (Vector3.Distance(trackingPosition, transform.position) < 0.1)
        {
            return;
        }

        var lookRotation = Quaternion.LookRotation(trackingPosition - transform.position);
        transform.rotation =
            Quaternion.Lerp(transform.rotation, lookRotation, Time.deltaTime * 10f);
        transform.position =
            Vector3.MoveTowards(transform.position, trackingPosition, Speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Package"))
        {
            ScoreManager.Instance?.AddPoints(1);
            Collect(other);
        }
        else if (other.CompareTag("Spider"))
        {
            ScoreManager.Instance?.AddPoints(-1);
            Collect(other);
        }
    }

    private static void Collect(Collider other)
    {
        // Desactivar el collider evita contar dos veces antes de que Destroy se aplique.
        other.enabled = false;
        Destroy(other.gameObject);
    }
}
