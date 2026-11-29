using UnityEngine;

// Pure local art. Reuses existing baked Low Poly People waves; never reads speech or votes.
public sealed class FinaleBalconyPresentation : MonoBehaviour
{
    public RallyCrowdModels Models;
    private RallyImportedCrowd crowd;
    private float celebrationTime;
    public bool Celebrating { get; private set; }
    public int Spectators => Models != null && Models.Valid ? 100 : 0;
    public int DrawCalls => crowd?.DrawCalls ?? 0;
    public static readonly Bounds CrowdBounds = new Bounds(new Vector3(0, 1.5f, 157), new Vector3(22, 5, 22));
    private void Awake() { if (Models != null && Models.Valid) crowd = new RallyImportedCrowd(Models, CrowdBounds); }
    public void Celebrate(bool active, float time)
    {
        Celebrating = active; celebrationTime = time;
        // TextMesh signage can draw through distant walls: retire the entire local art after the speech.
        if (gameObject.activeSelf != active) gameObject.SetActive(active);
    }
    private void LateUpdate()
    {
        if (crowd == null || !Celebrating) return;
        crowd.Begin();
        for (int i = 0; i < 100; i++)
            crowd.Add(i, new Vector3((i % 10 - 4.5f) * 1.8f, 0, 149 + i / 10 * 1.7f), Quaternion.Euler(0, 180, 0), 2, celebrationTime);
        crowd.Draw(celebrationTime);
    }
}
