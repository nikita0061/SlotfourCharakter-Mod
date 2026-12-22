using System;
using GTA;
using GTA.Native;
using static GTA.Native.Function;
using static GTA.Native.Hash;

namespace SlotFour
{
    public sealed partial class SlotFourScript
    {
        readonly HoldGate hold=new HoldGate();
        int delayMs, sector=-1;
        bool preferGameWheel, nativeOpen, waitForRelease;
        Scaleform switchMovie;
        static readonly int[] artwork={2,1,3,0};

        void ResetWheel(bool suppress=false)
        {
            if (nativeOpen && switchMovie!=null && switchMovie.IsLoaded)
            {
                try
                {
                    MovieInt("SET_PLAYER_SELECTED",-1);
                    MovieInt("SET_SWITCH_VISIBLE",0);
                    // PLAYER_SWITCH is shared. Restore the game's cached slot configuration.
                    for (int i=0;i<4;i++)
                        ConfigureSlot(i,GlobalVariable.Get(24430+20+i).Read<int>(),
                            GlobalVariable.Get(24430+25+i).Read<int>(),
                            GlobalVariable.Get(24430+30+i).Read<int>()==1);
                }
                catch (Exception ex) { log.Write("wheel close "+ex.Message); }
            }
            nativeOpen=false;
            if (switchMovie!=null && switchMovie.IsLoaded)
            {
                switchMovie.Dispose();
                switchMovie=null;
            }
            sector=-1; custom.Reset(); hold.Reset();
            waitForRelease=suppress;
        }

        bool MovieInt(string method,int value)
        {
            if (!Call<bool>(BEGIN_SCALEFORM_MOVIE_METHOD,switchMovie.Handle,method)) return false;
            Call(SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT,value);
            Call(END_SCALEFORM_MOVIE_METHOD);
            return true;
        }

        bool ConfigureSlot(int index,int state,int art,bool current)
        {
            if (!Call<bool>(BEGIN_SCALEFORM_MOVIE_METHOD,switchMovie.Handle,"SET_SWITCH_SLOT")) return false;
            Call(SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT,index);
            Call(SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT,state);
            Call(SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT,art);
            Call(SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL,current);
            Call(END_SCALEFORM_MOVIE_METHOD);
            return true;
        }

        bool StartGameWheel()
        {
            if (!preferGameWheel || switchMovie==null || !switchMovie.IsLoaded) return false;
            // Do not take over a visible Rockstar selector or change the campaign roster.
            if (GlobalVariable.Get(24430+104).Read<int>()!=0) return false;
            int anchor=Selector.StorySector(originalModel);
            if (anchor<0) return false;
            for (int i=0;i<4;i++)
                if (!ConfigureSlot(i,i==anchor || i==2 ? 1:2,artwork[i],i==2)) return false;
            if (Call<bool>(BEGIN_SCALEFORM_MOVIE_METHOD,switchMovie.Handle,"SET_MP_LABEL"))
            {
                Call(SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING,displayName);
                Call(END_SCALEFORM_MOVIE_METHOD);
            }
            if (selfPhoto>=0 && Call<bool>(IS_PEDHEADSHOT_READY,selfPhoto) && Call<bool>(IS_PEDHEADSHOT_VALID,selfPhoto))
            {
                string texture=Call<string>(GET_PEDHEADSHOT_TXD_STRING,selfPhoto);
                if (!string.IsNullOrEmpty(texture) && Call<bool>(BEGIN_SCALEFORM_MOVIE_METHOD,switchMovie.Handle,"SET_MULTIPLAYER_HEAD"))
                {
                    Call(SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING,texture);
                    Call(END_SCALEFORM_MOVIE_METHOD);
                }
            }
            return MovieInt("SET_PLAYER_SELECTED",-1) && MovieInt("SET_SWITCH_VISIBLE",1);
        }

        void DrawGameWheel(float x,float y)
        {
            int chosen=Selector.Direction(x,y,sector);
            if (chosen!=sector)
            {
                MovieInt("SET_PLAYER_SELECTED",chosen);
                sector=chosen;
                log.Write("game wheel sector="+chosen);
            }
            float aspect=Math.Max(1f,Call<float>(GET_ASPECT_RATIO,false));
            float edge=(1f-Call<float>(GET_SAFE_ZONE_SIZE))*.5f+.012f;
            float cx=1f-edge-.11f/aspect,cy=1f-edge-.11f;
            Call(DRAW_SCALEFORM_MOVIE,switchMovie.Handle,cx,cy,.22f/aspect,.22f,255,255,255,255,0);
            string action=sector<0?displayName:
                Selector.Action(sector,Selector.StorySector(originalModel))==Selection.Return?
                    "Zurück zu "+StoryName():"Gesperrt";
            TextAt(cx,cy-.166f,action,.36f,4);
            TextAt(cx,cy-.213f,recovery.Pending?"X  Maske ab":"A  Gesicht   X  Maske   Y  Optionen",.27f,4);
        }

        Selection SlotWheel()
        {
            Call(DISABLE_CONTROL_ACTION,0,19,true);
            bool held=Call<bool>(IS_DISABLED_CONTROL_PRESSED,0,19);
            if (waitForRelease)
            {
                if (!held) waitForRelease=false;
                return Selection.None;
            }
            if (!held && !hold.Pressed)
            {
                if (switchMovie!=null && switchMovie.IsLoaded) ResetWheel();
                return Selection.None;
            }
            if (GlobalVariable.Get(24430+104).Read<int>()==4)
                GlobalVariable.Get(24430+69).Write(-1);
            int now=Environment.TickCount;
            if (!held)
            {
                var result=!hold.Open ? Selection.None : nativeOpen ?
                    Selector.Action(sector,Selector.StorySector(originalModel)) : custom.Update(false,0,0);
                log.Write($"wheel release ms={hold.Elapsed(now)} visible={hold.Open} action={result}");
                ResetWheel();
                return result;
            }

            bool wasOpen=hold.Open;
            if (!hold.Observe(true,now,delayMs))
            {
                // Short presses leave camera, movement and face buttons alone.
                if (preferGameWheel && switchMovie==null && hold.Elapsed(now)>=Math.Min(300,delayMs/2))
                    switchMovie=Scaleform.RequestMovie("PLAYER_SWITCH");
                return Selection.None;
            }
            if (!wasOpen)
            {
                nativeOpen=StartGameWheel();
                log.Write($"wheel open ms={hold.Elapsed(now)} mode={(nativeOpen?"game":"fallback")}");
            }
            foreach (int action in new[]{1,2,12,13,21,22,23}) Call(DISABLE_CONTROL_ACTION,0,action,true);
            float x=Call<float>(GET_DISABLED_CONTROL_NORMAL,0,13);
            float y=Call<float>(GET_DISABLED_CONTROL_NORMAL,0,12);
            if (Math.Max(Math.Abs(x),Math.Abs(y))<.1f)
            {
                x=Call<float>(GET_DISABLED_CONTROL_NORMAL,0,1);
                y=Call<float>(GET_DISABLED_CONTROL_NORMAL,0,2);
            }
            var button=Tap(22)?Selection.Unmask:recovery.Pending?Selection.None:
                Tap(23)?Selection.Settings:Tap(21)?Selection.Edit:Selection.None;
            if (button!=Selection.None)
            {
                log.Write("wheel button="+button);
                ResetWheel(true);
                return button;
            }
            if (nativeOpen && switchMovie.IsLoaded) DrawGameWheel(x,y);
            else
            {
                nativeOpen=false;
                custom.Update(true,x,y);
                log.Change("fallback wheel","held "+custom.Choice);
                DrawRadial();
            }
            return Selection.None;
        }
    }
}
