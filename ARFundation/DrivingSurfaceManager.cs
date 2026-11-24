using UnityEngine;
using UnityEngine.XR.ARFoundation;

/**
 * Bloquea el plano sobre el que se coloca el coche y oculta el resto.
 * Adaptado a AR Foundation 6 (trackablesChanged en lugar de planesChanged).
 */
public class DrivingSurfaceManager : MonoBehaviour
{
    public ARPlaneManager PlaneManager;
    public ARRaycastManager RaycastManager;
    public ARPlane LockedPlane;

    public void LockPlane(ARPlane keepPlane)
    {
        foreach (var plane in PlaneManager.trackables)
        {
            if (plane != keepPlane)
            {
                plane.gameObject.SetActive(false);
            }
        }

        LockedPlane = keepPlane;
        PlaneManager.trackablesChanged.AddListener(DisableNewPlanes);
    }

    private void Awake()
    {
        if (PlaneManager == null) PlaneManager = GetComponent<ARPlaneManager>();
        if (RaycastManager == null) RaycastManager = GetComponent<ARRaycastManager>();
    }

    private void Update()
    {
        if (LockedPlane != null && LockedPlane.subsumedBy != null)
        {
            LockedPlane = LockedPlane.subsumedBy;
        }
    }

    private void OnDestroy()
    {
        if (PlaneManager != null) PlaneManager.trackablesChanged.RemoveListener(DisableNewPlanes);
    }

    private void DisableNewPlanes(ARTrackablesChangedEventArgs<ARPlane> args)
    {
        foreach (var plane in args.added)
        {
            plane.gameObject.SetActive(false);
        }
    }
}
