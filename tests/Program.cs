using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using SlotFour;

string root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Path.GetRandomFileName())).FullName;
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
    using (var sha=SHA256.Create())
        Check(a.Profile==BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(root.ToUpperInvariant()))).Replace("-",""));
    Check(a.Digest=="BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD");
    Check(a.Key==a.Profile+"/SGTA50001/"+File.GetLastWriteTimeUtc(p).Ticks+"_"+a.Digest);
    var avatar=new Avatar();
    // Model a game directory where the old XML fits, but its GUID temp file fails.
    string game=Path.Combine(root,new string('g',Math.Max(1,79-root.Length)));
    var compact=new Profiles(game);
    string legacy=Path.Combine(game,a.Key+".xml");
    string oldTemp=legacy+"."+Guid.NewGuid().ToString("N")+".tmp";
    Check(legacy.Length<260 && oldTemp.Length>=260);
    Directory.CreateDirectory(Path.GetDirectoryName(legacy));
#if NET48
    try { using (File.Create(oldTemp)) {} throw new Exception("Legacy path limit not active"); }
    catch (PathTooLongException) { checks++; }
#endif
    Console.WriteLine($"Path lengths: old temp {oldTemp.Length}, new temp {compact.TempPath().Length}, XML {compact.Location(a).Length}");
    Check(compact.Location(a).Length+4<260 && compact.TempPath().Length<260);
    compact.Write(a,avatar,true);
    Check(compact.Read(a).Health==200);
    File.Move(compact.Location(a),legacy);
    Check(compact.Exists(a) && compact.Read(a).Health==200);
    Reject(()=>compact.Write(a,avatar,true));
    compact.Write(a,new Avatar { Health=149 },false);
    Check(compact.Read(a).Health==149 && File.Exists(legacy));
    compact.Write(a,new Avatar { Health=130 },false);
    Check(compact.Read(a).Health==130 && File.Exists(compact.Location(a)+".bak"));
    Check(Directory.GetFiles(game).Length==2);
    var deep=new Profiles(Path.Combine(game,new string('d',104)));
    deep.Write(a,avatar,true);
    deep.Write(a,avatar,false);
    Check(deep.Read(a).Health==200 && deep.Location(a).Length+4<260);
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
    string file=Path.Combine(root,"StorySaveStatus.xml");
    string session=LootingStatus.Session();
    var bridge=new LootingStatus(file,session,store);
    Check(bridge.Poll()==null);
    string Xml(string activation, string digest, string slot="SGTA50001") =>
        new System.Xml.Linq.XElement("StorySaveStatus",
            new System.Xml.Linq.XAttribute("version",1),
            new System.Xml.Linq.XAttribute("session",session),
            new System.Xml.Linq.XAttribute("updatedUtc","2025-01-01T00:00:00.0000000Z"),
            new System.Xml.Linq.XAttribute("state","Confirmed"),
            new System.Xml.Linq.XAttribute("slot",slot),
            new System.Xml.Linq.XAttribute("profile",a.Profile),
            new System.Xml.Linq.XAttribute("revision",digest),
            new System.Xml.Linq.XAttribute("savedUtc",new DateTime(a.Ticks,DateTimeKind.Utc).ToString("o")),
            new System.Xml.Linq.XAttribute("activation",activation)).ToString();
    var status=Xml("first",a.Digest);
    foreach(var bad in new[]{status.Replace(session,"1/5"),status.Replace("version=\"1\"","version=\"2\""),
        status.Replace("first",""),status.Replace(a.Profile,""),status.Replace("savedUtc","other"),
        status.Replace("StorySaveStatus","Other"),"<broken","<!DOCTYPE a><a/>"})
    {
        File.WriteAllText(file,bad);
        Check(bridge.Poll()==null);
    }
    File.WriteAllText(file,status);
    using(var shared=File.Open(file,FileMode.Open,FileAccess.ReadWrite,FileShare.ReadWrite|FileShare.Delete))
        Check(bridge.Poll().Key==a.Key);
    Revision first=bridge.Poll();
    // The local SGTA file was changed above. Auto mode never rescans it.
    Check(store.Read(first).Health==143);
    foreach(var state in new[]{"Pending","AwaitingConfirmation","Unassigned","Inactive","Unknown"})
    {
        File.WriteAllText(file,status.Replace("Confirmed",state));
        Check(bridge.Poll()==null);
        Reject(()=>store.Write(first,loaded,false));
        File.WriteAllText(file,status);
        Check(bridge.Poll().Key==first.Key);
    }
    File.WriteAllText(file,status.Replace("Confirmed","Pending"));
    Check(bridge.Poll()==null);
    File.WriteAllText(file,Xml("first","save-as","SGTA50009"));
    var copy=bridge.Poll();
    Check(store.Read(copy).Health==143 && store.ReadSnapshot(first).Health==143);
    var changed=store.Read(copy);
    changed.Health=120;
    store.Write(copy,changed,false);
    File.WriteAllText(file,Xml("first","new-save","SGTA50009"));
    Check(store.Read(bridge.Poll()).Health==120);
    File.WriteAllText(file,status);
    Check(store.Read(bridge.Poll()).Health==143);
    File.WriteAllText(file,Xml("second",a.Digest));
    Check(bridge.Poll().Key==first.Key);
    Reject(()=>store.Write(first,changed,false));
    File.WriteAllText(file,Xml("third","different"));
    Check(!File.Exists(store.Location(bridge.Poll())));
    File.WriteAllText(file,Xml("third","../../outside","../test"));
    Check(!bridge.Poll().Key.Contains(".."));
    File.WriteAllText(file,status);
    bridge.Poll();
    File.WriteAllText(file,Xml("first","profile-change").Replace(a.Profile,"other-profile"));
    Check(!File.Exists(store.Location(bridge.Poll())));
    File.WriteAllText(file,status);
    bridge.Poll();
    bridge.Reset();
    File.WriteAllText(file,Xml("first","after-reset"));
    Check(!File.Exists(store.Location(bridge.Poll())));
    var custom=new CustomWheel();
    Check(custom.Update(false,0,1)==Selection.None);
    Check(custom.Update(true,.1f,.9f)==Selection.None && custom.Choice==Selection.Return);
    custom.Update(true,0,0);
    Check(custom.Update(false,0,0)==Selection.Return && !custom.Held);
    Check(custom.Update(false,0,0)==Selection.None);
    custom.Update(true,0,-1);
    Check(custom.Update(false,0,0)==Selection.Edit);
    custom.Update(true,0,1);
    custom.Update(true,.95f,.7f);
    Check(custom.Update(false,0,0)==Selection.None);
    custom.Update(true,0,.2f);
    Check(custom.Update(false,0,0)==Selection.None);
    custom.Update(true,0,1);
    custom.Reset();
    Check(custom.Update(false,0,0)==Selection.None);

    var respawn=new Respawn();
    respawn.Begin();
    Check(respawn.Pending && !respawn.StorySettled(true,1000));
    Check(!respawn.StorySettled(true,2100));
    Check(!respawn.StorySettled(false,2200) && respawn.Pending);
    Check(respawn.CanReturn(234,123,true));
    Check(!respawn.CanReturn(123,123,true) && !respawn.CanReturn(234,123,false));
    Check(!respawn.CanReturn(0,123,true) && !respawn.CanReturn(234,0,true));
    Check(!respawn.StorySettled(true,5000) && respawn.StorySettled(true,20000));
    respawn.Reset();
    Check(!respawn.Pending);

    var logFile=Path.Combine(root,"logs","SlotFour.log");
    var trace=new SessionLog(logFile);
    trace.Write("START");
    trace.Change("phase","game");
    trace.Change("phase","game");
    trace.Change("phase","death");
    Check(File.ReadAllLines(logFile).Length==3);
    using (File.Open(logFile,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
    {
        trace.Write("during lock");
        Check(trace.Failed);
    }
    trace.Retry();
    Check(!trace.Failed && File.ReadAllText(logFile).Contains("during lock"));
    trace.Write("return");
    Check(!trace.Failed && File.ReadAllText(logFile).Contains("return"));
    new SessionLog(logFile).Write("START");
    Check(File.ReadAllLines(logFile).Length==6 && File.ReadAllText(logFile).Contains("phase death"));
    custom.Update(true,-1,.1f);
    Check(custom.Update(false,0,0)==Selection.Unmask);
    custom.Update(true,-1,0);
    custom.Update(true,1,0);
    Check(custom.Update(false,0,0)==Selection.None);

    var outfit=new Avatar();
    outfit.Clothes[2]=17; outfit.Clothes[3]=3;
    outfit.Clothes[4]=21; outfit.Clothes[22]=99; outfit.Props[0]=10;
    WorldRules.RemoveSavedMask(outfit);
    Check(outfit.Clothes[2]==0 && outfit.Clothes[3]==0);
    Check(outfit.Clothes[4]==21 && outfit.Clothes[22]==99 && outfit.Props[0]==10);

    var timer=new AidTimer();
    Check(!timer.Active && !timer.Due(50000));
    timer.Start(4000);
    Check(timer.Active && !timer.Due(23999) && timer.Due(24000));
    Check(!timer.Due(24001) && timer.Due(29000) && timer.Due(34000));
    Check(!timer.Due(70000) && timer.Exhausted);
    timer.Reset();
    Check(!timer.Exhausted && !timer.Active);
    timer.Start(int.MaxValue-3000);
    Check(timer.Due(unchecked(int.MaxValue+17000)));
    Check(WorldRules.SameVisit(first,first) && !WorldRules.SameVisit(first,null));
    Check(!WorldRules.SameVisit(first,new Revision(first.Profile,first.Slot,first.Digest,first.Ticks,"different",null)));
    Check(!WorldRules.SameVisit(first,copy));
    Check(WorldRules.Reuse(true,true,true,15) && WorldRules.Reuse(true,true,true,175));
    Check(!WorldRules.Reuse(true,true,true,176) && !WorldRules.Reuse(true,true,true,float.NaN));
    Check(!WorldRules.Reuse(false,true,true,5) && !WorldRules.Reuse(true,false,true,5) && !WorldRules.Reuse(true,true,false,5));
    int requests=0;
    var contact=new PhoneContact(typeof(iFruitAddon2.CustomiFruit).Assembly,()=>requests++);
    var handset=iFruitAddon2.CustomiFruit.Current;
    var entry=handset.Contacts.Single();
    Check(entry.Name=="SlotFour" && entry.Active);
    contact.Tick();
    Check(handset.Updates==1);
    entry.Dial();
    Check(requests==1 && handset.CloseAfter==750);
    contact.Dispose();
    entry.Dial();
    Check(requests==1 && handset.Contacts.Count==0);

    Check(Studio.CleanName("  José Müller  ")=="José Müller");
    Check(Studio.CleanName("~\r\n=")=="");
    Check(Studio.CleanName("12345678901234567")=="1234567890123456");
    Check(Studio.Morph.Take(5).SequenceEqual(new[]{0,11,13,17,19}));
    Check(Studio.Morph.OrderBy(n=>n).SequenceEqual(Enumerable.Range(0,20)));
    Check(Studio.Titles.Length==25 && Studio.Start.Last()==25);
    for(int page=0;page<3;page++)
    {
        int start=Studio.Start[page],end=Studio.Start[page+1]-1;
        Check(Studio.Page(start)==page && Studio.Page(end)==page);
        Check(Studio.Step(start,-1)==end && Studio.Step(end,1)==start);
    }
    var subject=new Avatar();
    for (int i=0;i<25;i++)
    {
        int initial=Studio.Value(subject,i);
        Studio.Change(subject,i,1,39);
        Check(Studio.Value(subject,i)==initial+1);
        Studio.Change(subject,i,-1,39);
    }
    Studio.Change(subject,4,-1,39);
    Check(subject.Face[4]==39);
    var testStore=new Profiles(Path.Combine(root,"Studio"));
    var saveId=new Revision(p);
    testStore.Write(saveId,subject,true);
    var older=System.Xml.Linq.XElement.Load(testStore.Location(saveId));
    older.Element("Extra").Remove();
    older.Save(testStore.Location(saveId));
    Check(testStore.Read(saveId).Extra.All(v=>v==0));
    subject.Extra[14]=-8;
    testStore.Write(saveId,subject,false);
    Check(testStore.Read(saveId).Extra[14]==-8 && testStore.Read(saveId).Face[4]==39);
    subject.Extra[0]=11;
    Reject(()=>testStore.Write(saveId,subject,false));
    subject.Extra=new int[2];
    Reject(()=>testStore.Write(saveId,subject,false));
    var hold=new HoldGate();
    foreach (int duration in new[]{96,118,757,999})
    {
        Check(!hold.Observe(true,10,1000));
        Check(!hold.Observe(true,10+duration,1000));
        Check(!hold.Observe(false,11+duration,1000) && !hold.Open && !hold.Pressed);
    }
    Check(!hold.Observe(true,2000,1000) && hold.Observe(true,3000,1000));
    hold.Reset();
    Check(!hold.Observe(true,3010,1500) && !hold.Observe(true,4509,1500));
    Check(hold.Observe(true,4510,1500));
    hold.Reset();
    Check(!hold.Observe(true,int.MaxValue-500,1000) && hold.Observe(true,int.MinValue+499,1000));
    Check(HoldGate.Clamp(-1)==250 && HoldGate.Clamp(5000)==2500);
    Check(Selector.Direction(-1,0,-1)==Selector.StorySector(0x0D7114C9));
    Check(Selector.Direction(0,-1,-1)==Selector.StorySector(unchecked((int)0x9B22DBAF)));
    Check(Selector.Direction(1,0,-1)==Selector.StorySector(unchecked((int)0x9B810FA2)));
    Check(Selector.Direction(0,1,-1)==2 && Selector.Direction(.1f,0,2)==2);
    Check(Selector.Action(2,Selector.StorySector(0))==Selection.None);
    foreach (int bound in new[]{0,1,3})
        for(int pos=-1;pos<=3;pos++)
            Check(Selector.Action(pos,bound)==((pos==bound || pos==2)?Selection.Return:Selection.None));

    var fade=new ArrestFade();
    Check(fade.Observe(0,200,true,true,true)==FadeAction.Wait);
    fade.Begin(100);
    Check(fade.Observe(0,100,true,true,false)==FadeAction.Wait);
    Check(fade.Observe(30000,100,true,true,true)==FadeAction.Wait);
    Check(fade.Observe(31000,200,true,true,false)==FadeAction.Wait);
    Check(fade.Observe(45999,200,true,true,true)==FadeAction.Wait);
    Check(fade.Observe(46000,200,true,true,false)==FadeAction.Automatic);
    Check(!fade.Armed && fade.Observe(70000,200,true,true,true)==FadeAction.Wait);
    fade.Begin(100);
    Check(fade.Observe(0,200,true,false,false)==FadeAction.Wait);
    Check(fade.Observe(16000,200,true,false,false)==FadeAction.Wait);
    Check(fade.Observe(17000,200,true,false,true)==FadeAction.Manual);
    fade.Begin(100);
    Check(fade.Observe(0,200,true,true,false)==FadeAction.Wait);
    Check(fade.Observe(15000,200,false,true,true)==FadeAction.Wait);
    Check(fade.Observe(16000,200,true,true,false)==FadeAction.Wait);
    Check(fade.Observe(31000,300,true,true,true)==FadeAction.Wait);
    fade.Reset();
    Check(fade.Observe(48000,300,true,true,true)==FadeAction.Wait);
    fade.Begin(100);
    Check(fade.Observe(int.MaxValue-5000,200,true,true,false)==FadeAction.Wait);
    Check(fade.Observe(int.MinValue+9999,200,true,true,false)==FadeAction.Automatic);

    Console.WriteLine(checks+" checks passed");
}
finally { Directory.Delete(root,true); }
