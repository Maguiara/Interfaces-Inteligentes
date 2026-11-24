using UnityEngine;
using UnityEngine.InputSystem;

/**
 * Crea el coche (CarBehaviour) al tocar la pantalla sobre un plano.
 * Usa el nuevo Input System (Unity 6 lo trae activo por defecto).
 */
public class CarManager : MonoBehaviour
{
    public GameObject CarPrefab;
    public ReticleBehaviour Reticle;
    public DrivingSurfaceManager DrivingSurfaceManager;

    public CarBehaviour Car;

    private void Update()
    {
        if (Car == null && WasTapped() && Reticle.CurrentPlane != null)
        {
            var obj = Instantiate(CarPrefab);
            Car = obj.GetComponent<CarBehaviour>();
            Car.Reticle = Reticle;
            Car.transform.position = Reticle.transform.position;
            DrivingSurfaceManager.LockPlane(Reticle.CurrentPlane);
        }
    }

    private static bool WasTapped()
    {
        // Pointer cubre tanto la pantalla táctil como el ratón (para probar en el editor).
        return Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
    }
}
