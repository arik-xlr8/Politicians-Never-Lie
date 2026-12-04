using UnityEngine;
using UnityEngine.UI;

// Local decoration and a non-interactive world-space TV; no network components/cameras.
public sealed class ElectionRoomPresentation : MonoBehaviour
{
    public Text Title, Status, First, Second, Progress, Scoreboard, Cities;
    public Image ProgressFill;
    public Transform[] Handsets;
    public TextMesh[] PhoneLabels;
    private Vector3[] restPosition;
    private Quaternion[] restRotation;
    private float nextRefresh;
    public ElectionTelevisionState Displayed { get; private set; }
    private void Awake()
    {
        restPosition = new Vector3[Handsets.Length]; restRotation = new Quaternion[Handsets.Length];
        for (int i = 0; i < Handsets.Length; i++) { restPosition[i] = Handsets[i].position; restRotation[i] = Handsets[i].rotation; }
    }
    private static void Set(Text text, string value) { if (text.text != value) text.text = value; }
    public void Present(MatchController match)
    {
        for (int i = 0; i < Handsets.Length; i++)
        {
            var player = i == 0 ? match.PlayerOne : match.PlayerTwo;
            bool use = match.PhoneInUseFor(player);
            Handsets[i].position = Vector3.Lerp(Handsets[i].position,restPosition[i] + (use ? new Vector3(0, .55f, -.25f) : Vector3.zero),1-Mathf.Exp(-18*Time.deltaTime));
            Handsets[i].rotation = Quaternion.Slerp(Handsets[i].rotation,(use ? Quaternion.Euler(-35, 0, 0) : Quaternion.identity) * restRotation[i],1-Mathf.Exp(-18*Time.deltaTime));
            string text = match.DisplayLabelFor(player) + (use ? "\nTELEFON KULLANILIYOR" : match.PhoneWindowOpen ? "\nE · TELEFONU KULLAN" : "\nTELEFON BEKLİYOR");
            if (PhoneLabels[i].text != text) PhoneLabels[i].text = text;
        }
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + .1f;
        Displayed = ElectionTelevisionState.Read(match);
        if (Displayed == null) return;
        Set(Title, Displayed.Title); Set(Status, Displayed.Status); Set(First, Displayed.First); Set(Second, Displayed.Second);
        Set(Progress, Displayed.Progress); Set(Scoreboard, Displayed.Scoreboard); Set(Cities, Displayed.Cities);
        ProgressFill.rectTransform.anchorMax = new Vector2(Displayed.Fraction, 1);
    }
}
