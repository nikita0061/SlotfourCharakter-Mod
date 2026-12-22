using System;
using System.IO;
using System.Windows.Forms;
using GTA;
using GTA.Native;
using GTA.Math;
using static GTA.Native.Function;
using static GTA.Native.Hash;

namespace SlotFour
{
    public sealed class SlotFourScript : Script
    {
        const int Freemode = 0x705E61F2;
        readonly string[] labels = {"Vater","Mutter","Gesichtsmix","Hauttonmix","Frisur","Nasenbreite","Augen","Kiefer","Kinn","Hals"};
        readonly int[] morph = {0,11,13,17,19};
        readonly Profiles store;
        readonly string directory, log;
        readonly bool useWheel, compatible;
        Wheel wheel = new Wheel();
        readonly LootingStatus looting;
        int nextPoll;
        bool blocked;
        Revision current;
        Revision[] choices;
        Avatar avatar;
        int original, originalModel, fourth, row, index, waitUntil;
        bool edit, pendingFace, paused, pendingSwitch;
        Keys input;
        bool shift;

        public SlotFourScript()
        {
            string root=Path.Combine(BaseDirectory,"SlotFour");
            store=new Profiles(Path.Combine(root,"Progress"));
            log=Path.Combine(root,"SlotFour.log");
            if (!string.Equals(Settings.GetValue("Save","Provider","Looting"),"Manual",StringComparison.OrdinalIgnoreCase))
                looting=new LootingStatus(Path.Combine(BaseDirectory,"GTA5Looting.StoryClothingTest.Assets",
                    "StorySaveStatus.xml"),LootingStatus.Session(),store);
            directory=Settings.GetValue("Save","Directory","");
            useWheel=Settings.GetValue("Input","Wheel",true);
            var v=System.Diagnostics.FileVersionInfo.GetVersionInfo(Application.ExecutablePath);
            compatible=v.FileMajorPart==1 && v.FileMinorPart==0 && v.FileBuildPart==3889 && v.FilePrivatePart==0;
            KeyDown+=(s,k)=> {
                if (k.Control || ((edit || choices!=null) && k.KeyCode!=Keys.J && k.KeyCode!=Keys.K && k.KeyCode!=Keys.L)) { input=k.KeyCode; shift=k.Shift; }
            };
            Tick+=Frame;
            Aborted+=(s,e)=> {
                if (fourth!=0 && Ready(fourth) && Alive(original,originalModel))
                    Return(false);
            };
        }

        static int PlayerPed()=>Call<int>(PLAYER_PED_ID);
        static bool Alive(int p,int m)=>p!=0 && Call<bool>(DOES_ENTITY_EXIST,p)
            && Call<int>(GET_ENTITY_MODEL,p)==m && !Call<bool>(IS_ENTITY_DEAD,p,false);
        static bool Story(int model)=>model==0x0D7114C9 || model==unchecked((int)0x9B22DBAF) || model==unchecked((int)0x9B810FA2);
        static void Tell(string s,int ms=3200)=>GTA.UI.Screen.ShowSubtitle("SlotFour  |  "+s,ms);
        void Error(Exception ex)
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(log)); File.AppendAllText(log,DateTime.UtcNow.ToString("o")+" "+ex+Environment.NewLine); }
            catch (Exception) { }
            Tell("Fehler: "+ex.GetType().Name+"  |  SlotFour.log pruefen");
        }

        static bool Ready(int p)=>p!=0 && p==PlayerPed() && !Call<bool>(IS_ENTITY_DEAD,p,false)
            && !Call<bool>(GET_MISSION_FLAG) && !Call<bool>(IS_CUTSCENE_ACTIVE)
            && !Call<bool>(IS_PLAYER_SWITCH_IN_PROGRESS) && Call<bool>(IS_PLAYER_CONTROL_ON,Game.Player.Handle)
            && Call<int>(GET_PLAYER_WANTED_LEVEL,Game.Player.Handle)==0 && Call<bool>(IS_PED_ON_FOOT,p)
            && !Call<bool>(NETWORK_IS_SESSION_ACTIVE) && !Call<bool>(IS_PAUSE_MENU_ACTIVE)
            && !Call<bool>(GET_IS_LOADING_SCREEN_ACTIVE) && !Call<bool>(IS_SCREEN_FADED_OUT);

        void Menu(Keys key)
        {
            index=(index+choices.Length+(key==Keys.Left?-1:key==Keys.Right?1:0))%choices.Length;
            Revision r=choices[index];
            bool exists=File.Exists(store.Location(r));
            if (key==Keys.Back) { choices=null; Tell("Abgebrochen"); return; }
            if (key!=Keys.Enter)
            {
                Tell(r.Slot+"  "+new DateTime(r.Ticks,DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yy HH:mm:ss")
                    +"  "+r.Digest.Substring(0,8)+"~n~< >  Enter: "+(exists?"laden":"neu")
                    +(!exists && avatar!=null?"   Shift+Enter: Profil kopieren":"")+"   Backspace: Ende",100);
                return;
            }
            choices=null;
            Avatar next;
            if (exists) next=store.Read(r);
            else
            {
                next=shift && avatar!=null ? avatar : new Avatar();
                store.Write(r,next,true);
            }
            avatar=next; current=r;
            Tell("Gebunden an "+r.Slot+" / "+r.Digest.Substring(0,8));
        }

        void ObserveWheel()
        {
            // Legacy 3889 selector. Neutralize bottom selection before release.
            int mode=GlobalVariable.Get(24430+104).Read<int>();
            var selected=GlobalVariable.Get(24430+69);
            int sector=selected.Read<int>();
            if (mode==4 && (sector==2 || (fourth!=0 && sector>=0 && sector<=3)))
                selected.Write(-1);
            if (wheel.Observe(mode,sector)) { pendingSwitch=true; waitUntil=Game.GameTime+350; }
            if (wheel.Selected) Tell(fourth==0?"Unten: eigener Charakter":"Unten: zurueck",100);
        }

        void Sync(bool force)
        {
            if (looting==null || (!force && unchecked(Game.GameTime-nextPoll)<0)) return;
            nextPoll=unchecked(Game.GameTime+500);
            blocked=true;
            var live=looting.Poll();
            if (fourth==0) current=live;
            // Keep the live ped tied to its original activation, even across a
            // reload of the exact same save. Return must always remain possible.
            blocked=live==null || current==null || current.Activation!=live.Activation || current.Key!=live.Key;
            if (blocked) edit=false;
        }

        string Status()
        {
            if (looting.State=="Unavailable") return "Status fehlt oder ungueltig. GTA5Looting RC57 pruefen";
            if (looting.State=="AwaitingConfirmation") return "Spielstand in GTA5Looting bestaetigen";
            if (looting.State!="Confirmed") return "GTA5Looting: "+looting.State;
            if (blocked) return "Zuordnung gewechselt. Zur Story-Figur zurueckkehren";
            return current.Slot+" / "+current.Digest.Substring(0,8)+" automatisch gebunden";
        }

        void Frame(object sender,EventArgs args)
        {
            Keys key=input; input=Keys.None;
            try
            {
                if (!compatible) { if (key==Keys.J) Tell("Nur Legacy 1.0.3889.0"); return; }
                bool menu=Call<bool>(IS_PAUSE_MENU_ACTIVE);
                if (Call<bool>(NETWORK_IS_SESSION_ACTIVE) || Call<bool>(GET_IS_LOADING_SCREEN_ACTIVE)
                    || (paused && Call<bool>(IS_SCREEN_FADED_OUT)))
                {
                    looting?.Reset(); nextPoll=Game.GameTime;
                    current=null; avatar=null; choices=null; edit=pendingSwitch=pendingFace=false;
                    wheel=new Wheel(); fourth=original=0; return;
                }
                if (menu) { paused=true; choices=null; pendingSwitch=false; wheel=new Wheel(); return; }
                if (!Call<bool>(IS_SCREEN_FADED_IN)) return;
                paused=false;
                int p=PlayerPed();
                if (p==0 || !Call<bool>(DOES_ENTITY_EXIST,p)) return;
                if (Call<bool>(IS_PLAYER_SWITCH_IN_PROGRESS) || Call<bool>(GET_MISSION_FLAG) || Call<bool>(IS_CUTSCENE_ACTIVE))
                {
                    choices=null; pendingSwitch=false; wheel=new Wheel(); edit=false; return;
                }
                if (fourth!=0 && (p!=fourth || !Alive(p,Freemode)))
                {
                    fourth=original=0; edit=pendingSwitch=pendingFace=false; current=null; avatar=null;
                    Tell("Externer Wechsel oder Tod. Profil erneut binden."); return;
                }
                if (fourth==0 && !Story(Call<int>(GET_ENTITY_MODEL,p))) return;
                if (useWheel) ObserveWheel();
                if (fourth!=0)
                {
                    for(int i=166;i<=169;i++) Call(DISABLE_CONTROL_ACTION,0,i,true);
                    if (pendingFace && Call<bool>(HAS_PED_HEAD_BLEND_FINISHED,p)) Details();
                    if (!Alive(original,originalModel)) Tell("Story-Figur fehlt. Testspielstand neu laden.",150);
                }
                bool change=pendingSwitch && unchecked(Game.GameTime-waitUntil)>=0;
                if (change) pendingSwitch=false;
                if (looting!=null)
                {
                    bool returning=fourth!=0 && (key==Keys.K || change);
                    // Returning must not depend on a working provider or disk.
                    if (!returning) Sync(key==Keys.J || key==Keys.K || change || key==Keys.L || key==Keys.Enter);
                    if (key==Keys.J) { Tell(Status()); return; }
                    if (blocked && !returning)
                    {
                        if (change || key==Keys.K || key==Keys.L || key==Keys.Enter) Tell(Status());
                        return;
                    }
                }
                if (choices!=null) { if (!Ready(p)) choices=null; else Menu(key); return; }
                if (key==Keys.J && fourth==0 && Ready(p) && !wheel.Selected)
                {
                    var list=Revision.List(directory);
                    if (list.Length==0) { Tell("Keine SGTA5-Datei gefunden"); return; }
                    index=0; choices=list; return;
                }
                if ((key==Keys.K || change) && !wheel.Selected)
                {
                    if (!Ready(p)) { Tell("Nur im freien Spiel zu Fuss"); return; }
                    if (fourth!=0) Return(true);
                    else if (current==null) Tell("Zuerst Strg+J und geladenen Spielstand bestaetigen");
                    else Enter(p);
                    return;
                }
                if (fourth!=0)
                {
                    if (key==Keys.L) edit=!edit;
                    if (edit) Editor(key);
                }
            }
            catch (Exception ex) { choices=null; edit=pendingSwitch=false; Error(ex); }
        }
        void Enter(int p)
        {
            if (looting!=null && !File.Exists(store.Location(current)))
                store.Write(current,new Avatar(),true);
            avatar=store.Read(current);
            var model=new Model(Freemode);
            if (!model.Request(3000)) { Tell("Modell konnte nicht laden"); return; }
            try
            {
                if (!Ready(p)) return;
                current.Verify();
                int m=Call<int>(GET_ENTITY_MODEL,p);
                if (!Story(m)) return;
                Vector3 pos=Call<Vector3>(GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS,p,1.4f,0f,0f);
                int created=Call<int>(CREATE_PED,4,Freemode,pos.X,pos.Y,pos.Z,Call<float>(GET_ENTITY_HEADING,p),false,true);
                if (!Alive(created,Freemode)) { Tell("Erstellung fehlgeschlagen"); return; }
                original=p; originalModel=m; fourth=created;
                try
                {
                    Call(SET_PED_DEFAULT_COMPONENT_VARIATION,created);
                    Blend();
                    Call(CHANGE_PLAYER_PED,Game.Player.Handle,created,true,false);
                    if (PlayerPed()!=created) { Tell("Wechsel abgelehnt"); return; }
                    Call(SET_ENTITY_HEALTH,created,Math.Min(avatar.Health,Call<int>(GET_ENTITY_MAX_HEALTH,created)),0,0);
                    Call(SET_PED_ARMOUR,created,Math.Min(100,avatar.Armor));
                    Tell("Strg+L: Gesicht   Strg+K: zurueck");
                }
                finally { if (PlayerPed()!=created) Cleanup(); }
            }
            finally { model.MarkAsNoLongerNeeded(); }
        }

        void Cleanup()
        {
            if (fourth!=0 && PlayerPed()!=fourth && Alive(fourth,Freemode)) Entity.FromHandle(fourth)?.Delete();
            fourth=original=0; edit=pendingFace=false;
        }

        void Return(bool save)
        {
            if (!Alive(original,originalModel)) { Tell("Story-Figur fehlt. Testspielstand neu laden."); return; }
            if (save && pendingFace) Tell("Gesicht nicht fertig. Ohne Speichern zurueck.");
            if (save && !pendingFace)
            {
                try
                {
                    Sync(true);
                    if (blocked) Tell("Ohne Speichern zurueck: "+Status());
                    else Save();
                }
                catch (Exception ex) { Error(ex); } // A disk error must not trap the player.
            }
            Call(CHANGE_PLAYER_PED,Game.Player.Handle,original,true,false);
            if (PlayerPed()==original) Cleanup();
            else Tell("Rueckkehr fehlgeschlagen. Testspielstand laden.");
        }

        void Save()
        {
            if (!Alive(fourth,Freemode) || fourth!=PlayerPed() || pendingFace)
                throw new InvalidOperationException("Figur noch nicht bereit");
            current.Verify();
            avatar.Health=Call<int>(GET_ENTITY_HEALTH,fourth);
            avatar.Armor=Call<int>(GET_PED_ARMOUR,fourth);
            for (int i=0;i<12;i++)
            {
                avatar.Clothes[i*2]=Call<int>(GET_PED_DRAWABLE_VARIATION,fourth,i);
                avatar.Clothes[i*2+1]=Call<int>(GET_PED_TEXTURE_VARIATION,fourth,i);
            }
            for (int i=0;i<8;i++)
            {
                avatar.Props[i*2]=Call<int>(GET_PED_PROP_INDEX,fourth,i,0);
                avatar.Props[i*2+1]=avatar.Props[i*2]<0?-1:Call<int>(GET_PED_PROP_TEXTURE_INDEX,fourth,i);
            }
            store.Write(current,avatar,false);
            Tell("XML gespeichert: "+current.Slot);
        }

        void Blend()
        {
            int[] f=avatar.Face;
            Call(SET_PED_HEAD_BLEND_DATA,fourth,f[0],f[1],0,f[0],f[1],0,f[2]*.1f,f[3]*.1f,0f,false);
            pendingFace=true;
        }

        void Details()
        {
            pendingFace=false;
            for (int i=0;i<5;i++) Call(SET_PED_MICRO_MORPH,fourth,morph[i],avatar.Face[5+i]*.1f);
            for (int i=1;i<12;i++)
            {
                int d=i==2?avatar.Face[4]:avatar.Clothes[i*2], t=i==2?0:avatar.Clothes[i*2+1];
                if (d>=0 && t>=0 && Call<bool>(IS_PED_COMPONENT_VARIATION_VALID,fourth,i,d,t))
                    Call(SET_PED_COMPONENT_VARIATION,fourth,i,d,t,0);
            }
            for (int i=0;i<8;i++)
            {
                int d=avatar.Props[i*2],t=avatar.Props[i*2+1];
                if (d<0) Call(CLEAR_PED_PROP,fourth,i,0);
                else if (t>=0 && d<Call<int>(GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS,fourth,i)
                    && t<Call<int>(GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS,fourth,i,d))
                    Call(SET_PED_PROP_INDEX,fourth,i,d,t,true,0);
            }
        }

        void Editor(Keys key)
        {
            for(int i=172;i<=176;i++) Call(DISABLE_CONTROL_ACTION,0,i,true);
            if (pendingFace) { Tell("Gesicht wird geladen",100); return; }
            if (key==Keys.Enter) { Save(); edit=false; return; }
            row=(row+(key==Keys.Down?1:key==Keys.Up?-1:0)+10)%10;
            int delta=key==Keys.Left?-1:key==Keys.Right?1:0;
            if (delta!=0)
            {
                int max=row==4?Math.Max(0,Call<int>(GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS,fourth,2)-1):Avatar.Max[row];
                int v=avatar.Face[row]+delta;
                avatar.Face[row]=v<Avatar.Min[row]?max:v>max?Avatar.Min[row]:v;
                if (row<4) Blend(); else Details();
            }
            Tell(labels[row]+"  < "+avatar.Face[row]+" >   Pfeile: Auswahl/Wert    Enter: speichern",100);
        }
    }
}
