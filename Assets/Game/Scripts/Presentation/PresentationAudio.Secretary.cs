using UnityEngine;

public sealed partial class PresentationAudio
{
    AudioSource secretaryRing;
    public bool SecretaryRinging => secretaryRing!=null&&secretaryRing.isPlaying;
    public void SetSecretaryRingtone(bool active)
    {
        if(!active){if(secretaryRing!=null)secretaryRing.Stop();return;}
        if(secretaryRing==null)
        {
            secretaryRing=Source("Private Secretary ringtone",Bus.UI);
            secretaryRing.clip=Resources.Load<AudioClip>("Secretary/ringtone");
            secretaryRing.loop=true;strengths[secretaryRing]=.55f;
        }
        secretaryRing.volume=.55f*Gain(Bus.UI);
        if(!secretaryRing.isPlaying&&secretaryRing.clip!=null)secretaryRing.Play();
    }
}
