using UnityEngine;

/**
 * Marca un objeto como araña (equivalente a PackageBehaviour).
 * Mientras no tengas un modelo de araña, tiñe el modelo para distinguirlo del paquete.
 * Si pones un modelo de araña de verdad, desmarca TintModel.
 */
public class SpiderBehaviour : MonoBehaviour
{
    public bool TintModel = true;
    public Color Tint = new Color(0.15f, 0.05f, 0.05f);

    private void Start()
    {
        if (!TintModel) return;
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            r.material.color = Tint;
        }
    }
}
