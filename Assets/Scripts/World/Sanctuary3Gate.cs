using UnityEngine;

/// <summary>
/// UNA COMPUERTA DEL SANTUARIO 3 (regla E14; PB-171 lote M9, docs/areas/santuario3.md §Compuertas). Fuera, la hoja de acero a ras del
/// suelo con su botón naranja «Entrar»; dentro, al fondo del túnel de 48 m, «Salir». Al pasar se cambia de sitio (la nave es más ancha
/// que la montaña y está en otra parte del plano, como en CodeShip, donde además sale la pantalla de carga).
/// El destino es una posición fija (<see cref="Sanctuary3Rule.TunnelStart"/> / <see cref="Sanctuary3Rule.GateOutsideArrival"/>), no una
/// referencia: así cada parte de la escena se rehace sola sin romper la otra.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Sanctuary3Gate : MonoBehaviour, IInteractable
{
    public string id = "sur";
    /// <summary>true: la hoja de dentro («Salir»); false: la de fuera («Entrar»).</summary>
    public bool inside;
    public Vector3 target;
    public float targetYaw;

    public string InteractLabel => inside ? $"Salir por la compuerta {id}" : $"Entrar por la compuerta {id}";
    public bool CanInteract => !ChoiceDialog.IsOpen;

    public void Interact()
    {
        GameObject p = GameObject.FindWithTag("Player");   // solo al pulsar, no por fotograma
        if (p != null) Send(p.transform);
    }

    /// <summary>Lleva a <paramref name="who"/> al otro lado de la compuerta, mirando hacia donde se sigue.</summary>
    public void Send(Transform who)
    {
        if (who == null) return;
        WorkdayDirector.Teleport(who, target);
        who.rotation = Quaternion.Euler(0f, targetYaw, 0f);
        Debug.Log($"[S3] Compuerta {id}: {(inside ? "sale" : "entra")} «{who.name}».");
    }

    // Como la salida de los mundos (WorldExitPortal): al acercarse, el diálogo para pasar.
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || ChoiceDialog.IsOpen) return;
        ChoiceDialog.Show(inside ? "Compuerta del santuario 3" : "La montaña", new[] { inside ? "Salir" : "Entrar", "Seguir aquí" },
            i => { if (i == 0) Send(other.transform); }, null, transform, 6f);
    }
}
