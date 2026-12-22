using System;
using System.IO;
using System.Collections.Generic;

namespace SlotFour
{
    internal sealed class SessionLog
    {
        readonly string file;
        readonly Dictionary<string,string> previous = new Dictionary<string,string>();
        readonly string session = Guid.NewGuid().ToString("N").Substring(0,8);
        readonly Queue<string> backlog=new Queue<string>();
        int sequence, dropped;
        public void Retry() { if (Failed) Flush(); }
        public bool Failed { get; private set; }

        public SessionLog(string path) { file=path; }

        public void Change(string category,string value)
        {
            if (previous.TryGetValue(category,out string last) && last==value) return;
            previous[category]=value;
            Write(category+" "+value);
        }

        public void Write(string text)
        {
            if (backlog.Count>=128) { backlog.Dequeue(); dropped++; }
            backlog.Enqueue(DateTime.UtcNow.ToString("o")+" "+session+" #"+(++sequence)+" "+text+Environment.NewLine);
            Flush();
        }

        void Flush()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                string note=dropped==0?"":"SlotFour: dropped "+dropped+" events while log unavailable"+Environment.NewLine;
                File.AppendAllText(file,note+string.Concat(backlog));
                backlog.Clear();
                dropped=0;
                Failed=false;
            }
            catch (Exception) { Failed=true; } // A locked log must never interrupt a switch.
        }
    }

    internal enum Selection { None, Return, Edit, Unmask, Settings }

    // Independent of the native story selector, which may be absent on a custom ped.
    internal sealed class CustomWheel
    {
        public Selection Choice { get; private set; }
        public bool Held { get; private set; }
        public Selection Update(bool down,float x,float y)
        {
            if (!down)
            {
                Selection result=Held ? Choice : Selection.None;
                Reset();
                return result;
            }
            Held=true;
            if (Math.Max(Math.Abs(x),Math.Abs(y))>=0.45f)
                Choice=Math.Abs(x)>=Math.Abs(y) ? (x<0 ? Selection.Unmask : Selection.None) :
                    y>0 ? Selection.Return : Selection.Edit;
            return Selection.None;
        }
        public void Reset() { Held=false; Choice=Selection.None; }
    }

    // Preserve the story anchor through death, screen fades and transient
    // story models. A revived actor is never considered a mod-owned entity.
    internal sealed class Respawn
    {
        public bool Pending { get; private set; }
        int? storySince;
        public void Begin() { Pending=true; storySince=null; }
        public void Reset() { Pending=false; storySince=null; }
        public bool StorySettled(bool stable,int now)
        {
            if (!Pending || !stable) { storySince=null; return false; }
            if (!storySince.HasValue) storySince=now;
            return unchecked(now-storySince.Value)>=15000;
        }
        public bool CanReturn(int live,int anchor,bool anchorAlive)
            => live!=0 && anchor!=0 && live!=anchor && anchorAlive;
    }
}
