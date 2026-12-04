using System;
using System.Collections.Generic;

// Local-only consent gate, shared by STT and both voice readers. Coordinates are
// hardware sample frames: masking never compresses time or changes segment IDs.
public sealed class MicrophoneRoutingGate
{
    struct Range { public int Start, End; public Range(int a,int b){Start=a;End=b;} }
    readonly List<Range> blocked = new List<Range>();
    int mutedFrom;
    public bool Muted { get; private set; }
    public void BeginWindow() { blocked.Clear(); mutedFrom=0; }
    public bool SetMuted(bool value,int position)
    {
        if(value==Muted)return false;
        position=Math.Max(0,position);
        if(value)mutedFrom=position;
        else if(position>mutedFrom)blocked.Add(new Range(mutedFrom,position));
        Muted=value;return true;
    }
    public void ResetSession(){Muted=false;BeginWindow();}
    // Returns the number of permitted sample frames. A wholly muted segment
    // becomes an empty ledger part without HTTP/STT or an invented score.
    public int Mask(float[] data,int channels,int from,int to)
    {
        if(data==null||channels<1||from<0||to<from||to>data.Length/channels)throw new ArgumentOutOfRangeException();
        int permitted=to-from;
        foreach(var r in blocked)permitted-=Clear(data,channels,from,to,r.Start,r.End);
        if(Muted)permitted-=Clear(data,channels,from,to,mutedFrom,to);
        return permitted;
    }
    static int Clear(float[] data,int channels,int from,int to,int start,int end)
    {
        int a=Math.Max(from,start),b=Math.Min(to,end);if(b<=a)return 0;
        Array.Clear(data,a*channels,(b-a)*channels);return b-a;
    }
}
