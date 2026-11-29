using UnityEngine;

// Local visual wrapper only. Original colliders, spawns and movement bounds remain intact.
public sealed class RallyVisualDressing : MonoBehaviour
{
    [SerializeField] private GameObject dressing;
    public GameObject Dressing => dressing;
    void Awake()
    {
        if(dressing==null)return; // Safe original prototype fallback.
        foreach(var renderer in GetComponentsInChildren<Renderer>())renderer.enabled=false;
        Instantiate(dressing,transform,false);
    }
}
