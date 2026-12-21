using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using SlotFour;

string root=Directory.CreateTempSubdirectory().FullName;
int checks=0;
void Check(bool ok) { if(!ok) throw new Exception("Test failed "+checks); checks++; }
void Reject(Action act) { try {act();} catch(Exception) { checks++; return; } throw new Exception("Expected rejection "+checks); }
try
{
    var store=new Profiles(Path.Combine(root,"Progress"));
    string p=Path.Combine(root,"SGTA50001");
    File.WriteAllText(p,"abc");
    File.WriteAllText(p+".bak","xyz");
    File.WriteAllText(p+"2","xyz");
    File.WriteAllText(Path.Combine(root,"SGTA50002"),"abc");
    var list=Revision.List(root);
    Check(list.Length==2);
    var a=list[0]; var b=list[1];
    Check(a.Profile==Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(root.ToUpperInvariant()))));
    Check(a.Digest=="BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD");
    Check(a.Key==a.Profile+"/SGTA50001/"+File.GetLastWriteTimeUtc(p).Ticks+"_"+a.Digest);
    var avatar=new Avatar();
    store.Write(a,avatar,true);
    Reject(()=>store.Write(a,avatar,true));
    avatar.Health=143; avatar.Armor=32; avatar.Face[6]=-5; avatar.Clothes[3]=3; avatar.Props[1]=0;
    store.Write(a,avatar,false);
    var loaded=store.Read(a);
    Check(loaded.Face.SequenceEqual(avatar.Face) && loaded.Health==143 && loaded.Armor==32 &&
        loaded.Clothes.SequenceEqual(avatar.Clothes) && loaded.Props.SequenceEqual(avatar.Props));
    Check(File.Exists(store.Location(a)+".bak"));
    Check(File.ReadAllText(p)=="abc" && a.Ticks==File.GetLastWriteTimeUtc(p).Ticks);
    avatar.Face[0]=-1;
    Reject(()=>store.Write(a,avatar,false));
    Reject(()=>store.Read(b));
    store.Write(b,loaded,true);
    File.Copy(store.Location(a),store.Location(b),true);
    Reject(()=>store.Read(b));
    File.WriteAllText(store.Location(b),"<!DOCTYPE x [<!ENTITY z 'abc'>]><x>&z;</x>");
    Reject(()=>store.Read(b));
    Reject(()=>store.Write(b,loaded,false));
    File.WriteAllText(p,"def");
    File.SetLastWriteTimeUtc(p,new DateTime(a.Ticks,DateTimeKind.Utc));
    var later=new Revision(p);
    Check(later.Key!=a.Key && later.Ticks==a.Ticks);
    Reject(()=>store.Write(a,loaded,false));
    Reject(()=>store.Read(a));
    store.Write(later,loaded,true);
    Check(store.Read(later).Health==143 && File.Exists(store.Location(a)));
    File.SetLastWriteTimeUtc(p,DateTime.UtcNow.AddMinutes(-2));
    Reject(()=>later.Verify());
    var w=new Wheel();
    Check(!w.Observe(4,2) && !w.Observe(4,-1) && w.Observe(0,-1) && !w.Observe(0,2));
    foreach(int sector in new[]{0,1,3})
        Check(!w.Observe(4,2) && !w.Observe(4,sector) && !w.Observe(0,sector));
    Check(!w.Observe(1,2) && !w.Observe(0,2));
    Console.WriteLine(checks+" checks passed");
}
finally { Directory.Delete(root,true); }
