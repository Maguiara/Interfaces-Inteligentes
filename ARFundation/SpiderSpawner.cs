using UnityEngine;
using UnityEngine.XR.ARFoundation;

/**
 * Igual que PackageSpawner pero para la araña: cuando no hay araña,
 * crea una en un punto aleatorio del plano bloqueado.
 */
public class SpiderSpawner : MonoBehaviour
{
    public DrivingSurfaceManager DrivingSurfaceManager;
    public SpiderBehaviour Spider;
    public GameObject SpiderPrefab;

    public void SpawnSpider(ARPlane plane)
    {
        var spiderClone = Instantiate(SpiderPrefab);
        spiderClone.transform.position = PackageSpawner.FindRandomLocation(plane);
        Spider = spiderClone.GetComponent<SpiderBehaviour>();
    }

    private void Update()
    {
        var lockedPlane = DrivingSurfaceManager.LockedPlane;
        if (lockedPlane != null && Spider == null)
        {
            SpawnSpider(lockedPlane);
        }
    }
}
