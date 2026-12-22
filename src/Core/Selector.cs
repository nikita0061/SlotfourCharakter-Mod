using System;

namespace SlotFour
{
    internal sealed class HoldGate
    {
        int? started;
        public bool Open { get; private set; }
        public bool Pressed => started.HasValue;
        public int Elapsed(int now)=>started.HasValue?unchecked(now-started.Value):0;
        public static int Clamp(int value)=>Math.Max(250,Math.Min(2500,value));
        public bool Observe(bool held,int now,int delay)
        {
            if (!held) { Reset(); return false; }
            if (!started.HasValue) started=now;
            return Open=Elapsed(now)>=Clamp(delay);
        }
        public void Reset() { started=null; Open=false; }
    }

    internal static class Selector
    {
        // Legacy selector order is clockwise from 12 o'clock.
        public static int StorySector(int model)
        {
            if (model==0x0D7114C9) return 3;
            if (model==unchecked((int)0x9B22DBAF)) return 0;
            if (model==unchecked((int)0x9B810FA2)) return 1;
            return -1;
        }
        public static int Direction(float x,float y,int previous)
        {
            if (Math.Max(Math.Abs(x),Math.Abs(y))<.45f) return previous;
            if (Math.Abs(x)>=Math.Abs(y)) return x<0?3:1;
            return y<0?0:2;
        }
        public static Selection Action(int sector,int anchor) =>
            anchor>=0 && (sector==2 || sector==anchor) ? Selection.Return : Selection.None;
    }
}
