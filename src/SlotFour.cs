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
    public sealed partial class SlotFourScript : Script
    {
        const int Freemode = 0x705E61F2;
        readonly string[] labels = {"Vater","Mutter","Gesichtsmix","Hauttonmix","Frisur","Nasenbreite","Augen","Kiefer","Kinn","Hals"};
        readonly int[] morph = {0,11,13,17,19};
        readonly Profiles store;
        readonly string directory;
        readonly SessionLog log;
        readonly Respawn recovery=new Respawn();
        readonly CustomWheel custom=new CustomWheel();
        readonly bool useWheel, compatible;
        Wheel wheel = new Wheel();
        readonly LootingStatus looting;
        int nextPoll, nextHeartbeat, blendStarted;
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
            log=new SessionLog(Path.Combine(root,"SlotFour.log"));
            store=new Profiles(Path.Combine(root,"Progress"),log);
            log.Write("START SlotFour "+GetType().Assembly.GetName().Version);
            if (!string.Equals(Settings.GetValue("Save","Provider","Looting"),"Manual",StringComparison.OrdinalIgnoreCase))
                looting=new LootingStatus(Path.Combine(BaseDirectory,"GTA5Looting.StoryClothingTest.Assets",
                    "StorySaveStatus.xml"),LootingStatus.Session(),store);
            directory=Settings.GetValue("Save","Directory","");
            useWheel=Settings.GetValue("Input","Wheel",true);
            displayName=Settings.GetValue("Display","Name","Slot Four").Replace("~","").Trim();
            if (displayName.Length==0) displayName="Slot Four";
            if (displayName.Length>16) displayName=displayName.Substring(0,16);
            pauseCard=Settings.GetValue("Display","PauseCard",true);
            var v=System.Diagnostics.FileVersionInfo.GetVersionInfo(Application.ExecutablePath);
            compatible=v.FileMajorPart==1 && v.FileMinorPart==0 && v.FileBuildPart==3889 && v.FilePrivatePart==0;
            log.Write($"game={v.FileVersion} supported={compatible} provider={(looting==null?"manual":"looting")} wheel={useWheel}");
            KeyDown+=(s,k)=> {
                bool hotkey=k.Control && (k.KeyCode==Keys.J || k.KeyCode==Keys.K || k.KeyCode==Keys.L || k.KeyCode==Keys.M);
                bool navigation=(edit || choices!=null) && (k.KeyCode==Keys.Enter || k.KeyCode==Keys.Back ||
                    k.KeyCode==Keys.Up || k.KeyCode==Keys.Down || k.KeyCode==Keys.Left || k.KeyCode==Keys.Right);
                if (hotkey || navigation) { input=k.KeyCode; shift=k.Shift; }
            };
            Tick+=Frame;
            Aborted+=(s,e)=> {
                log.Write("script abort");
                DropParked(true); ReleasePhotos(); EndAid();
                CloseEditor();
                if (fourth!=0 && Ready(fourth) && Alive(original,originalModel))
                    Return(false);
            };
        }

        static int PlayerPed()=>Call<int>(PLAYER_PED_ID);
        static bool Alive(int p,int m)=>p!=0 && Call<bool>(DOES_ENTITY_EXIST,p)
            && Call<int>(GET_ENTITY_MODEL,p)==m && !Call<bool>(IS_ENTITY_DEAD,p,false);
        static bool Story(int model)=>model==0x0D7114C9 || model==unchecked((int)0x9B22DBAF) || model==unchecked((int)0x9B810FA2);
        void Tell(string s,int ms=3200)
        {
            if (ms>200) log.Write("message "+s);
            GTA.UI.Screen.ShowSubtitle("SlotFour  |  "+s,ms);
        }
        void Error(Exception ex)
        {
            log.Write("ERROR "+ex);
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
            bool exists=store.Exists(r);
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
            log.Change("native wheel","mode="+mode+" sector="+sector);
            if (mode==4 && sector==2)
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
            if (fourth==0)
            {
                if (parked!=0 && live!=null && !WorldRules.SameVisit(parkedRevision,live)) DropParked(true);
                current=live;
            }
            // Keep the live ped tied to its original activation, even across a
            // reload of the exact same save. Return must always remain possible.
            blocked=live==null || current==null || current.Activation!=live.Activation || current.Key!=live.Key;
            log.Change("binding",looting.State+" blocked="+blocked+" "+(live==null?"":live.Slot+" rev="+live.Digest.Substring(0,8)+" ticks="+live.Ticks+" activation="+live.Activation.Substring(0,Math.Min(8,live.Activation.Length))));
            // The editor can preview changes while the save provider is paused.
            // Writes still require an exact live match.
        }

        string Status()
        {
            if (looting.State=="Unavailable") return "Status fehlt oder ungueltig. GTA5Looting RC57 pruefen";
            if (looting.State=="AwaitingConfirmation") return "Spielstand in GTA5Looting bestaetigen";
            if (looting.State!="Confirmed") return "GTA5Looting: "+looting.State;
            if (blocked) return "Zuordnung gewechselt. Zur Story-Figur zurueckkehren";
            return current.Slot+" / "+current.Digest.Substring(0,8)+" automatisch gebunden";
        }

        static void Label(float x,float y,string text,bool selected)
        {
            Call(DRAW_RECT,x,y,.164f,.046f,selected?20:14,selected?144:24,selected?126:33,225,false);
            Call(SET_TEXT_CENTRE,true);
            Call(SET_TEXT_SCALE,0f,.35f);
            Call(SET_TEXT_COLOUR,255,255,255,255);
            Call(BEGIN_TEXT_COMMAND_DISPLAY_TEXT,"STRING");
            Call(ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME,text);
            Call(END_TEXT_COMMAND_DISPLAY_TEXT,x,y-.016f,0);
        }

        Selection FallbackWheel()
        {
            Call(DISABLE_CONTROL_ACTION,0,19,true);
            bool held=Call<bool>(IS_DISABLED_CONTROL_PRESSED,0,19);
            if (!held && !custom.Held) return Selection.None;
            // Keep the native lower slot neutral if the game selector also appears.
            if (GlobalVariable.Get(24430+104).Read<int>()==4)
                GlobalVariable.Get(24430+69).Write(-1);
            foreach (int action in new[]{1,2,12,13}) Call(DISABLE_CONTROL_ACTION,0,action,true);
            float x=Call<float>(GET_DISABLED_CONTROL_NORMAL,0,13);
            float y=Call<float>(GET_DISABLED_CONTROL_NORMAL,0,12);
            if (Math.Max(Math.Abs(x),Math.Abs(y))<.1f)
            {
                x=Call<float>(GET_DISABLED_CONTROL_NORMAL,0,1);
                y=Call<float>(GET_DISABLED_CONTROL_NORMAL,0,2);
            }
            var result=custom.Update(held,x,y);
            log.Change("custom wheel",held?"held "+custom.Choice:"release "+result);
            if (held) DrawRadial();
            return result;
        }

        int camera;
        void OpenEditor()
        {
            custom.Reset(); edit=true;
            log.Write("editor open");
            if (!Call<bool>(IS_GAMEPLAY_CAM_RENDERING)) return;
            Vector3 head=Call<Vector3>(GET_WORLD_POSITION_OF_ENTITY_BONE,fourth,Call<int>(GET_PED_BONE_INDEX,fourth,31086));
            Vector3 front=Call<Vector3>(GET_ENTITY_FORWARD_VECTOR,fourth);
            var pos=head+front*.95f;
            camera=Call<int>(CREATE_CAM_WITH_PARAMS,"DEFAULT_SCRIPTED_CAMERA",pos.X,pos.Y,head.Z+.03f,0f,0f,0f,32f,true,2);
            if (!Call<bool>(DOES_CAM_EXIST,camera)) { camera=0; return; }
            Call(POINT_CAM_AT_COORD,camera,head.X,head.Y,head.Z);
            Call(RENDER_SCRIPT_CAMS,true,false,0,true,false,0);
            log.Write("editor camera="+camera);
        }

        void CloseEditor()
        {
            if (!edit && camera==0) return;
            log.Write("editor close");
            edit=false;
            int id=camera; camera=0;
            if (id!=0 && Call<bool>(DOES_CAM_EXIST,id))
            {
                if (Call<int>(GET_RENDERING_CAM)==id) Call(RENDER_SCRIPT_CAMS,false,false,0,true,false,0);
                Call(DESTROY_CAM,id,false);
            }
        }

        static bool Tap(int action)=>Call<bool>(IS_DISABLED_CONTROL_JUST_PRESSED,0,action);
        void StopInput()
        {
            if (custom.Held || pendingSwitch || wheel.Selected) log.Write("wheel interrupted");
            choices=null; pendingSwitch=false; wheel=new Wheel(); custom.Reset();
            CloseEditor();
        }

        void Forget(string reason)
        {
            log.Write("detach "+reason+" story="+original+" fourth="+fourth);
            StopInput(); recovery.Reset(); pendingFace=false;
            EndAid(); ReleasePhotos(); lastMask=-1; maskCheckPed=0;
            fourth=original=0; avatar=null;
        }

        void Recover(string reason)
        {
            if (!recovery.Pending)
                log.Write("recovery start "+reason+" story="+original+" fourth="+fourth);
            recovery.Begin(); pendingFace=false;
            maskCheckPed=0; RefreshPortrait();
            StopInput();
        }

        void Frame(object sender,EventArgs args)
        {
            Keys key=input; input=Keys.None;
            try
            {
                if (key==Keys.J || key==Keys.K || key==Keys.L || key==Keys.M)
                    log.Write("input Ctrl+"+key);
                if (!compatible) { if (key==Keys.J) Tell("Nur Legacy 1.0.3889.0"); return; }
                if (unchecked(Game.GameTime-nextHeartbeat)>=0)
                {
                    nextHeartbeat=unchecked(Game.GameTime+15000);
                    log.Write($"heartbeat t={Game.GameTime} fourth={fourth} story={original} recovery={recovery.Pending} editor={edit} blend={pendingFace}");
                    if (log.Failed) GTA.UI.Screen.ShowSubtitle("SlotFour.log nicht beschreibbar",2500);
                }
                bool menu=Call<bool>(IS_PAUSE_MENU_ACTIVE);
                bool network=Call<bool>(NETWORK_IS_SESSION_ACTIVE);
                bool loading=Call<bool>(GET_IS_LOADING_SCREEN_ACTIVE);
                if (network || (paused && Call<bool>(IS_SCREEN_FADED_OUT)) || (loading && fourth==0))
                {
                    log.Change("phase",network?"network":"save load");
                    DropParked(!network);
                    if (fourth!=0) Forget("load boundary");
                    looting?.Reset(); nextPoll=Game.GameTime;
                    current=null; avatar=null; StopInput(); return;
                }
                int p=PlayerPed();
                bool exists=p!=0 && Call<bool>(DOES_ENTITY_EXIST,p);
                int model=exists ? Call<int>(GET_ENTITY_MODEL,p) : 0;
                bool busted=fourth!=0 && exists && Call<bool>(IS_PLAYER_BEING_ARRESTED,Game.Player.Handle,false);
                log.Change("arrest",busted?"busted":"clear");
                bool dead=exists && Call<bool>(IS_ENTITY_DEAD,p,false);
                log.Change("player",$"handle={p} model={model:X8} alive={exists && !dead} story={original} fourth={fourth}");
                if (fourth!=0 && (!exists || dead || busted || p!=fourth || model!=Freemode || loading))
                {
                    if (!recovery.Pending) Recover(dead?"death":busted?"arrest":loading?"loading":"actor changed");
                    if (!exists || dead || loading || !Story(model)) recovery.StorySettled(false,0);
                }
                if (fourth!=0 && (Tap(199) || Tap(200))) log.Write("pause input");
                if (menu)
                {
                    if (!paused) log.Write($"pause open card={pauseCard} player={p} fourth={fourth}");
                    paused=true;
                    if (pauseCard && p==fourth && model==Freemode && !dead && !loading)
                    {
                        try { DrawPauseCard(); }
                        catch (Exception ex) { pauseCard=false; log.Write("pause card disabled "+ex); }
                    }
                }
                if (useWheel && !menu && !loading && !edit)
                    log.Change("input wheel",Call<bool>(IS_DISABLED_CONTROL_PRESSED,0,19) || Call<bool>(IS_CONTROL_PRESSED,0,19)?"pressed":"released");
                string gate=menu?"pause":loading?"loading":!exists?"no player":dead?"dead":busted?"arrest":
                    !Call<bool>(IS_SCREEN_FADED_IN)?"fade":Call<bool>(IS_PLAYER_SWITCH_IN_PROGRESS)?"native switch":
                    Call<bool>(GET_MISSION_FLAG)?"mission":Call<bool>(IS_CUTSCENE_ACTIVE)?"cutscene":null;
                log.Change("phase",gate??"gameplay");
                if (gate!=null)
                {
                    if (key==Keys.K || key==Keys.L || key==Keys.J) log.Write("rejected "+gate);
                    StopInput(); return;
                }
                paused=false;
                if (recovery.Pending)
                {
                    if (Story(model))
                    {
                        if (recovery.StorySettled(true,Game.GameTime) || key==Keys.K)
                        {
                            Forget("story restored");
                            Tell("Story-Figur aktiv. Strg+K fuer SlotFour.");
                        }
                        return;
                    }
                    if (model!=Freemode)
                    {
                        log.Change("recovery","foreign actor, no takeover");
                        return;
                    }
                    fourth=p;
                    log.Change("recovery","freemode restored "+p+" return only");
                }
                if (fourth==0 && !Story(model))
                {
                    if (key==Keys.K) { log.Write("rejected unknown actor"); Tell("Keine gespeicherte Story-Figur. Teststand laden."); }
                    return;
                }

                if (parked!=0 && (!Alive(parked,Freemode) || parked==p || (Position(p)-Position(parked)).Length()>175f))
                    DropParked(true);
                bool change=false;
                if (fourth!=0)
                {
                    UpdateAid();
                    TrackMask(p);
                    if (useWheel || pauseCard) UpdatePhotos(p);
                    bool anchor=Alive(original,originalModel);
                    log.Change("anchor","handle="+original+" alive="+anchor);
                    if (!anchor && aid.Active && !aid.Exhausted) Tell("Rettung der Story-Figur laeuft",150);
                    else if (!anchor) Tell("Story-Figur fehlt. Ohne Speichern Teststand laden.",150);
                    for(int i=166;i<=169;i++) Call(DISABLE_CONTROL_ACTION,0,i,true);
                    if (useWheel && !edit)
                    {
                        var selection=FallbackWheel();
                        if (selection==Selection.Return) change=true;
                        if (selection==Selection.Edit) key=Keys.L;
                        if (selection==Selection.Unmask) key=Keys.M;
                    }
                    if (key==Keys.M) { RemoveMask(p,true); return; }
                    if (pendingFace && Call<bool>(HAS_PED_HEAD_BLEND_FINISHED,p)) Details();
                    else if (pendingFace && unchecked(Game.GameTime-blendStarted)>5000)
                        log.Change("blend","waiting more than 5 seconds");
                    if (recovery.Pending && !custom.Held && anchor)
                        Tell("Nach Respawn: Rad unten oder Strg+K zur Story-Figur",150);
                }
                else if (useWheel)
                {
                    ObserveWheel();
                    change=pendingSwitch && unchecked(Game.GameTime-waitUntil)>=0;
                    if (change) pendingSwitch=false;
                }

                bool request=key==Keys.K || change;
                if (request) log.Write("switch requested via "+(key==Keys.K?"keyboard":"wheel")+" player="+p);
                if (fourth!=0 && request)
                {
                    custom.Reset(); CloseEditor();
                    if (!Ready(p)) { RejectSwitch(p); return; }
                    Return(!recovery.Pending);
                    return;
                }
                if (recovery.Pending)
                {
                    if (key==Keys.L || key==Keys.J) Tell("Nach Respawn zuerst zur Story-Figur zurueck.");
                    return;
                }
                if (looting!=null)
                {
                    Sync(key==Keys.J || request || key==Keys.L || key==Keys.Enter);
                    if (key==Keys.J) { Tell(Status()); return; }
                    if (blocked && fourth==0)
                    {
                        if (request || key==Keys.L || key==Keys.Enter) Tell(Status());
                        return;
                    }
                }
                if (choices!=null) { if (!Ready(p)) choices=null; else Menu(key); return; }
                if (key==Keys.J && fourth==0 && Ready(p) && !wheel.Selected)
                {
                    var list=Revision.List(directory);
                    log.Write("manual list count="+list.Length);
                    if (list.Length==0) { Tell("Keine SGTA5-Datei gefunden"); return; }
                    index=0; choices=list; return;
                }
                if (request)
                {
                    if (wheel.Selected) { log.Write("rejected wheel still open"); return; }
                    pendingSwitch=false;
                    if (!Ready(p)) { RejectSwitch(p); return; }
                    if (current==null) Tell("Zuerst Strg+J und geladenen Spielstand bestaetigen");
                    else Enter(p);
                    return;
                }
                if (fourth!=0)
                {
                    if (key==Keys.L)
                    {
                        if (edit) CloseEditor();
                        else if (Ready(p)) OpenEditor();
                        else RejectSwitch(p);
                    }
                    if (edit && !Ready(p)) CloseEditor();
                    if (edit) Editor(key);
                }
                else if (key==Keys.L) Tell("Editor erst in SlotFour verfuegbar.");
            }
            catch (Exception ex) { Error(ex); StopInput(); }
        }

        void RejectSwitch(int p)
        {
            log.Write($"rejected ready=false player={p} onFoot={Call<bool>(IS_PED_ON_FOOT,p)} control={Call<bool>(IS_PLAYER_CONTROL_ON,Game.Player.Handle)} wanted={Call<int>(GET_PLAYER_WANTED_LEVEL,Game.Player.Handle)}");
            Tell("Nur im freien Spiel zu Fuss ohne Fahndung");
        }
        void Enter(int p)
        {
            if (looting!=null && !store.Exists(current))
                store.Write(current,new Avatar(),true);
            avatar=store.Read(current);
            WorldRules.RemoveSavedMask(avatar);
            log.Write("profile read "+current.Slot+" face="+string.Join(",",avatar.Face)+" health="+avatar.Health+" armor="+avatar.Armor);
            log.Write("model request freemode");
            var model=new Model(Freemode);
            if (!model.Request(3000)) { Tell("Modell konnte nicht laden"); return; }
            try
            {
                if (!Ready(p)) { RejectSwitch(p); return; }
                current.Verify();
                int m=Call<int>(GET_ENTITY_MODEL,p);
                if (!Story(m)) { log.Write("entry cancelled, model changed"); return; }
                Vector3 pos=Call<Vector3>(GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS,p,1.4f,0f,0f);
                int created=Rejoin(p);
                bool resumed=created!=0;
                if (!resumed) created=Call<int>(CREATE_PED,4,Freemode,pos.X,pos.Y,pos.Z,Call<float>(GET_ENTITY_HEADING,p),false,true);
                log.Write($"create story={p} model={m:X8} created={created}");
                if (!Alive(created,Freemode)) { Tell("Erstellung fehlgeschlagen"); return; }
                original=p; originalModel=m; fourth=created;
                try
                {
                    Call(SET_PED_DEFAULT_COMPONENT_VARIATION,created);
                    Call(SET_PED_COMPONENT_VARIATION,created,1,0,0,0);
                    Blend();
                    Call(CHANGE_PLAYER_PED,Game.Player.Handle,created,true,false);
                    log.Write("CHANGE_PLAYER_PED enter result="+PlayerPed());
                    if (PlayerPed()!=created) { Tell("Wechsel abgelehnt"); return; }
                    if (!resumed)
                    {
                        Call(SET_ENTITY_HEALTH,created,Math.Min(avatar.Health,Call<int>(GET_ENTITY_MAX_HEALTH,created)),0,0);
                        Call(SET_PED_ARMOUR,created,Math.Min(100,avatar.Armor));
                    }
                    if (Alive(original,originalModel)) Wander(original);
                    Tell("Strg+L: Gesicht   Strg+K: zurueck");
                }
                finally { if (PlayerPed()!=created) Cleanup(); }
            }
            finally { model.MarkAsNoLongerNeeded(); }
        }

        void Cleanup()
        {
            try
            {
                if (!recovery.Pending && fourth!=0 && PlayerPed()!=fourth && Alive(fourth,Freemode))
                {
                    log.Write("cleanup owned ped="+fourth);
                    Entity.FromHandle(fourth)?.Delete();
                }
            }
            finally { Forget("cleanup"); }
        }

        void Return(bool save)
        {
            log.Write($"return start save={save} recovery={recovery.Pending} target={original} from={PlayerPed()}");
            if (aid.Active && !aid.Exhausted && !Alive(original,originalModel)) { Tell("Rettung laeuft. Bitte erneut versuchen."); return; }
            if (!recovery.CanReturn(PlayerPed(),original,Alive(original,originalModel))) { Tell("Story-Figur fehlt. Testspielstand neu laden."); return; }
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
            if (Call<bool>(IS_PED_ON_FOOT,original)) Call(CLEAR_PED_TASKS,original);
            Call(CHANGE_PLAYER_PED,Game.Player.Handle,original,true,false);
            log.Write("CHANGE_PLAYER_PED return result="+PlayerPed());
            if (PlayerPed()==original)
            {
                if (save && !blocked && !recovery.Pending && Alive(fourth,Freemode))
                {
                    parked=fourth; parkedRevision=current;
                    Forget("park custom actor");
                    Wander(parked);
                }
                else Cleanup();
                Tell("Story-Figur aktiv.");
            }
            else Tell("Rueckkehr fehlgeschlagen. Testspielstand laden.");
        }

        void Save()
        {
            if (recovery.Pending || blocked || !Alive(fourth,Freemode) || fourth!=PlayerPed() || pendingFace)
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
            WorldRules.RemoveSavedMask(avatar);
            log.Write($"XML save slot={current.Slot} health={avatar.Health} armor={avatar.Armor} face="+string.Join(",",avatar.Face)+" clothes="+string.Join(",",avatar.Clothes)+" props="+string.Join(",",avatar.Props));
            store.Write(current,avatar,false);
            Tell("XML gespeichert: "+current.Slot);
        }

        void Blend()
        {
            int[] f=avatar.Face;
            Call(SET_PED_HEAD_BLEND_DATA,fourth,f[0],f[1],0,f[0],f[1],0,f[2]*.1f,f[3]*.1f,0f,false);
            log.Write("head blend requested");
            blendStarted=Game.GameTime; pendingFace=true;
        }

        void Details()
        {
            log.Write("apply details hair="+avatar.Face[4]);
            pendingFace=false;
            for (int i=0;i<5;i++) Call(SET_PED_MICRO_MORPH,fourth,morph[i],avatar.Face[5+i]*.1f);
            RefreshPortrait();
            for (int i=2;i<12;i++)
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
            foreach (int action in new[]{19,21,22,23,24,25,27,30,31,37,44,45,75,140,141,142,172,173,174,175,176,177,201,202})
                Call(DISABLE_CONTROL_ACTION,0,action,true);
            if (Tap(177) || Tap(202) || key==Keys.Back) { CloseEditor(); return; }
            if (Tap(172)) key=Keys.Up;
            if (Tap(173)) key=Keys.Down;
            if (Tap(174)) key=Keys.Left;
            if (Tap(175)) key=Keys.Right;
            if (Tap(176) || Tap(201)) key=Keys.Enter;
            if (pendingFace) { Tell("Gesicht wird geladen",100); return; }
            if (key==Keys.Enter)
            {
                Sync(true);
                if (blocked) { Tell("Vorschau, kein Speichern: "+Status()); return; }
                Save(); CloseEditor(); return;
            }
            row=(row+(key==Keys.Down?1:key==Keys.Up?-1:0)+10)%10;
            int delta=key==Keys.Left?-1:key==Keys.Right?1:0;
            if (delta!=0)
            {
                int max=row==4?Math.Max(0,Call<int>(GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS,fourth,2)-1):Avatar.Max[row];
                int v=avatar.Face[row]+delta;
                avatar.Face[row]=v<Avatar.Min[row]?max:v>max?Avatar.Min[row]:v;
                if (row<4) Blend(); else Details();
            }
            if (key!=Keys.None) log.Write("editor "+key+" "+labels[row]+"="+avatar.Face[row]);
            Label(.2f,.37f,"Gesicht   "+(row+1)+" / 10",false);
            Label(.2f,.425f,labels[row]+"   < "+avatar.Face[row]+" >",true);
            Label(.2f,.48f,blocked?"Nur Vorschau":"A / Enter: Speichern",false);
            Label(.2f,.535f,"B / Zurueck: Ende",false);
        }
    }
}
