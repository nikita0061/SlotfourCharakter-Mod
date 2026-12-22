namespace SlotFour
{
    internal sealed class AidTimer
    {
        int? started;
        int attempts;
        public bool Exhausted => attempts>=3;
        public bool Active => started.HasValue;
        public void Start(int now) { started=now; attempts=0; }
        public void Reset() { started=null; attempts=0; }
        public bool Due(int now)
        {
            if (!Active || attempts>=3 || unchecked(now-started.Value)<20000+attempts*5000) return false;
            attempts++;
            return true;
        }
    }

    internal static class WorldRules
    {
        public static bool SameVisit(Revision first,Revision second) =>
            first!=null && second!=null && first.Key==second.Key && first.Activation==second.Activation;

        public static bool Reuse(bool sameVisit,bool alive,bool onFoot,float distance)
            => sameVisit && alive && onFoot && distance>=0 && distance<=175f;

        public static void RemoveSavedMask(Avatar a)
        {
            // Freemode component 1 is temporary equipment, never the base outfit.
            a.Clothes[2]=0;
            a.Clothes[3]=0;
        }
    }
}
