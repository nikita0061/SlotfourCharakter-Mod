namespace SlotFour
{
    internal enum FadeAction { Wait, Automatic, Manual }

    // One arrest, one replacement actor and at most one fade request.
    internal sealed class ArrestFade
    {
        int arrested, candidate;
        int? stableSince;
        public bool Armed => arrested!=0;
        public void Begin(int actor)
        {
            arrested=actor;
            candidate=0;
            stableSince=null;
        }
        public void Reset()=>Begin(0);

        public FadeAction Observe(int now,int actor,bool ready,bool control,bool manual)
        {
            if (!Armed) return FadeAction.Wait;
            if (!ready || actor==0 || actor==arrested || actor!=candidate)
            {
                stableSince=null;
                candidate=actor;
            }
            if (!ready || actor==0 || actor==arrested) return FadeAction.Wait;
            if (!stableSince.HasValue) stableSince=now;
            if (unchecked(now-stableSince.Value)<15000 || (!control && !manual))
                return FadeAction.Wait;
            Reset();
            return control ? FadeAction.Automatic : FadeAction.Manual;
        }
    }
}
