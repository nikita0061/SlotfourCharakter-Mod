using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SlotFour
{
    internal sealed class Revision
    {
        public readonly string FilePath, Profile, Slot, Digest;
        public readonly long Ticks;
        public string Key => Profile + "/" + Slot + "/" + Ticks.ToString(CultureInfo.InvariantCulture) + "_" + Digest;

        static string Hash(Stream input)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "");
        }

        public readonly string Activation;
        readonly Func<Revision> check;

        // Preserve the original XML location for legacy keys. Other provider IDs
        // remain opaque and never become raw filesystem path components.
        static string Segment(string id, string pattern)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new InvalidDataException("Leere Kennung");
            if (Regex.IsMatch(id,pattern)) return id;
            using (var bytes = new MemoryStream(Encoding.UTF8.GetBytes(id))) return "id-"+Hash(bytes);
        }

        public Revision(string profile, string slot, string revision, long ticks, string activation, Func<Revision> verify)
        {
            Profile=Segment(profile,@"\A[A-F0-9]{64}\z");
            Slot=Segment(slot,@"\ASGTA5[0-9]{4}\z");
            Digest=Segment(revision,@"\A[A-F0-9]{64}\z");
            Ticks=ticks;
            Activation=activation;
            check=verify;
        }

        public Revision(string path)
        {
            var f = new FileInfo(path);
            Slot = f.Name;
            FilePath = f.FullName;
            if (!Regex.IsMatch(Slot, @"\ASGTA5[0-9]{4}\z") || !f.Exists ||
                f.Length < 1 || f.Length > 16777216) throw new InvalidDataException("SGTA5 ungueltig");
            using (var name = new MemoryStream(Encoding.UTF8.GetBytes(f.DirectoryName.TrimEnd('/','\\').ToUpperInvariant())))
                Profile = Hash(name);
            Ticks = f.LastWriteTimeUtc.Ticks;
            long length = f.Length;
            using (var file = File.OpenRead(FilePath))
            {
                Digest = Hash(file);
                f.Refresh();
                if (f.Length != length || f.LastWriteTimeUtc.Ticks != Ticks)
                    throw new IOException("Speicherung aktiv");
            }
        }

        public void Verify()
        {
            var live=check==null ? new Revision(FilePath) : check();
            if (live==null || live.Activation!=Activation || live.Key!=Key) throw new IOException("Revision geaendert");
        }

        public static Revision[] List(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "Rockstar Games", "GTA V", "Profiles");
                var dirs = Directory.GetDirectories(root)
                    .Where(p => Regex.IsMatch(Path.GetFileName(p), @"\A[0-9a-fA-F]{8}\z")).ToArray();
                if (dirs.Length != 1) throw new IOException("Profilordner in INI angeben");
                directory = dirs[0];
            }
            return Directory.GetFiles(Environment.ExpandEnvironmentVariables(directory))
                .Where(p => Regex.IsMatch(Path.GetFileName(p), @"\ASGTA5[0-9]{4}\z"))
                .OrderBy(p => p).Select(p => new Revision(p)).ToArray();
        }
    }

    internal sealed class Avatar
    {
        public int[] Face = {0,21,5,5,0,0,0,0,0,0};
        public static readonly int[] Min = {0,21,0,0,0,-10,-10,-10,-10,-10};
        public static readonly int[] Max = {20,41,10,10,1023,10,10,10,10,10};
        public int[] Extra = new int[15];
        public int Health = 200, Armor;
        public int[] Clothes = Enumerable.Repeat(-1,24).ToArray();
        public int[] Props = Enumerable.Repeat(-1,16).ToArray();

        public void Check()
        {
            if (Face.Length != 10 || Face.Where((v,i)=>v<Min[i] || v>Max[i]).Any() ||
                Extra.Length!=15 || Extra.Any(v=>v < -10 || v>10) ||
                Health < 1 || Health > 10000 || Armor < 0 || Armor > 1000 ||
                Clothes.Length != 24 || Props.Length != 16 ||
                Clothes.Concat(Props).Any(v => v < -1 || v > 65535))
                throw new InvalidDataException("Profilwerte ungueltig");
        }
    }

    internal sealed class Profiles
    {
        readonly string root;
        readonly SessionLog trace;
        public Profiles(string directory, SessionLog log=null) { root = directory; trace=log; }
        // The game hosts .NET Framework with legacy Windows path limits.
        // Keep 128 bits for the filename and verify the full key inside the XML.
        public string Location(Revision r)
        {
            using (var sha=SHA256.Create())
            {
                var hash=sha.ComputeHash(Encoding.UTF8.GetBytes(r.Key));
                return Path.Combine(root,BitConverter.ToString(hash,0,16).Replace("-","")+".xml");
            }
        }

        string Existing(Revision r)
        {
            string path=Location(r);
            if (File.Exists(path)) return path;
            string legacy=Path.Combine(root,r.Key+".xml");
            return File.Exists(legacy) ? legacy : null;
        }

        public bool Exists(Revision r) => Existing(r)!=null;
        internal string TempPath() => Path.Combine(root,Path.GetRandomFileName());

        static int[] Numbers(XElement xml,string name) =>
            xml.Element(name).Value.Split(',').Select(s=>int.Parse(s,CultureInfo.InvariantCulture)).ToArray();

        public Avatar Read(Revision r)
        {
            r.Verify();
            return ReadSnapshot(r);
        }

        // A confirmed new save may already have replaced the old SGTA5 file.
        public Avatar ReadSnapshot(Revision r)
        {
            trace?.Write("XML read "+Path.GetFileName(Location(r)));
            var options = new XmlReaderSettings { DtdProcessing=DtdProcessing.Prohibit,
                XmlResolver=null, MaxCharactersInDocument=32768 };
            XElement xml;
            using (var file = File.OpenRead(Existing(r) ?? Location(r)))
            using (var reader = XmlReader.Create(file,options)) xml = XElement.Load(reader);
            if (xml.Name!="SlotFour" || (string)xml.Attribute("schema")!="1" ||
                (string)xml.Attribute("revision")!=r.Key) throw new InvalidDataException("Falsches Profil");
            var a = new Avatar { Face=Numbers(xml,"Face"), Health=(int)xml.Element("Health"),
                Armor=(int)xml.Element("Armor"), Clothes=Numbers(xml,"Clothes"), Props=Numbers(xml,"Props") };
            if (xml.Element("Extra")!=null) a.Extra=Numbers(xml,"Extra");
            a.Check();
            return a;
        }

        public void Write(Revision r, Avatar a, bool create)
        {
            a.Check();
            var xml = new XElement("SlotFour",new XAttribute("schema",1),new XAttribute("revision",r.Key),
                new XElement("Face",string.Join(",",a.Face)),new XElement("Extra",string.Join(",",a.Extra)),
                new XElement("Health",a.Health),
                new XElement("Armor",a.Armor),new XElement("Clothes",string.Join(",",a.Clothes)),
                new XElement("Props",string.Join(",",a.Props)));
            string path=Location(r);
            trace?.Write("XML begin "+(create?"create ":"update ")+Path.GetFileName(path));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (create && Exists(r)) throw new IOException("Profil existiert bereits");
            string temp=TempPath();
            bool owned=false;
            try
            {
                using (var stream = new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    owned=true;
                    xml.Save(stream);
                    stream.Flush(true);
                }
                r.Verify();
                if (create) File.Move(temp,path);
                else
                {
                    Read(r); // Never silently repair a corrupt or misbound document.
                    r.Verify();
                    // On the first update the legacy XML itself remains the backup.
                    if (File.Exists(path)) File.Replace(temp,path,path+".bak");
                    else File.Move(temp,path);
                }
                trace?.Write("XML committed "+Path.GetFileName(path));
            }
            finally { if (owned && File.Exists(temp)) File.Delete(temp); }
        }
    }

    internal sealed class Wheel
    {
        public bool Selected {get; private set;}
        public bool Observe(int mode,int sector)
        {
            if (mode == 4)
            {
                if (sector != -1) Selected = sector == 2;
                return false;
            }
            bool fire=Selected;
            Selected=false;
            return fire;
        }
    }
}
