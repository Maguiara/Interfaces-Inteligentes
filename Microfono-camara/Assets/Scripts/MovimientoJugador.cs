using UnityEngine;

// Movimiento del jugador con WASD usando Rigidbody, como en moverCubo.cs.
// Al pulsar una tecla, el muñeco mira al instante hacia esa dirección.
public class MovimientoJugador : MonoBehaviour
{
    public float velocidad = 5f;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        float moveHorizontal = Input.GetAxisRaw("Horizontal");
        float moveVertical = Input.GetAxisRaw("Vertical");

        Vector3 movimiento = new Vector3(moveHorizontal, 0f, moveVertical).normalized;
        rb.MovePosition(rb.position + movimiento * velocidad * Time.fixedDeltaTime);

        if (movimiento != Vector3.zero)
        {
            transform.forward = movimiento; // giro instantáneo
        }
    }
}
