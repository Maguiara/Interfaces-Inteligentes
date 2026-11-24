using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/**
 * Retícula: lanza un raycast desde el centro de la pantalla contra los planos
 * detectados y se coloca en el punto de impacto (paso "Raycast" del codelab).
 */
public class ReticleBehaviour : MonoBehaviour
{
    public GameObject Child;
    public DrivingSurfaceManager DrivingSurfaceManager;

    public ARPlane CurrentPlane;

    private static readonly List<ARRaycastHit> s_Hits = new List<ARRaycastHit>();

    private void Start()
    {
        Child = transform.GetChild(0).gameObject;
    }

    private void Update()
    {
        var screenCenter = Camera.main.ViewportToScreenPoint(new Vector3(0.5f, 0.5f));
        DrivingSurfaceManager.RaycastManager.Raycast(screenCenter, s_Hits, TrackableType.PlaneWithinBounds);

        CurrentPlane = null;
        ARRaycastHit? hit = null;
        var lockedPlane = DrivingSurfaceManager.LockedPlane;
        foreach (var h in s_Hits)
        {
            // Sin plano bloqueado vale el primero; con plano bloqueado, solo ese.
            if (lockedPlane == null || h.trackableId == lockedPlane.trackableId)
            {
                hit = h;
                break;
            }
        }

        if (hit.HasValue)
        {
            CurrentPlane = DrivingSurfaceManager.PlaneManager.GetPlane(hit.Value.trackableId);
            transform.position = hit.Value.pose.position;
        }

        Child.SetActive(CurrentPlane != null);
    }
}
