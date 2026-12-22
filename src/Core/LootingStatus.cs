using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace SlotFour
{
    // Consumer of StorySaveStatus v1. The producer owns all save detection.
    internal sealed class LootingStatus
    {
        readonly string file, session;
        readonly Profiles store;
        Revision last;
        public string State { get; private set; } = "Pending";

        public static string Session()
        {
            using (var p=Process.GetCurrentProcess())
                return p.Id.ToString(CultureInfo.InvariantCulture)+"/"+
                    p.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture);
        }

        public LootingStatus(string path,string process,Profiles profiles)
        {
            file=path; session=process; store=profiles;
        }

        public Revision Read()
        {
            State="Unavailable";
            try
            {
                XElement x;
                using (var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                using (var reader=XmlReader.Create(stream,new XmlReaderSettings {
                    DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null, MaxCharactersInDocument=32768 }))
                    x=XElement.Load(reader);
                if (x.Name!="StorySaveStatus" || (string)x.Attribute("version")!="1" ||
                    (string)x.Attribute("session")!=session || x.HasElements) return null;
                string state=(string)x.Attribute("state");
                if (state!="Confirmed")
                {
                    if (state=="Pending" || state=="Inactive" || state=="Unassigned" ||
                        state=="AwaitingConfirmation") State=state;
                    return null;
                }
                string activation=(string)x.Attribute("activation");
                if (string.IsNullOrWhiteSpace(activation) ||
                    !Utc((string)x.Attribute("updatedUtc"),out _) ||
                    !Utc((string)x.Attribute("savedUtc"),out DateTime saved)) return null;
                var r=new Revision((string)x.Attribute("profile"),(string)x.Attribute("slot"),
                    (string)x.Attribute("revision"),saved.Ticks,activation,Read);
                State="Confirmed";
                return r;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                e is XmlException || e is InvalidDataException || e is ArgumentException) { return null; }
        }

        static bool Utc(string text,out DateTime time) =>
            DateTime.TryParse(text,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out time)
            && time.Kind==DateTimeKind.Utc && time.Ticks>0;

        public void Reset() { last=null; }

        public Revision Poll()
        {
            Revision next=Read();
            if (next==null)
            {
                if (State=="Inactive" || State=="Unassigned") Reset();
                return null;
            }
            // Same activation means a save, including Save As. Never copy a
            // live, unsaved editor buffer or overwrite an existing destination.
            if (last!=null && last.Profile==next.Profile && last.Activation==next.Activation &&
                last.Key!=next.Key && !File.Exists(store.Location(next)) && File.Exists(store.Location(last)))
                store.Write(next,store.ReadSnapshot(last),true);
            last=next;
            return next;
        }
    }
}
