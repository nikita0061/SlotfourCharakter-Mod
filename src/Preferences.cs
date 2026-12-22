using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using GTA;
using static GTA.Native.Function;
using static GTA.Native.Hash;

namespace SlotFour
{
    public sealed partial class SlotFourScript
    {
        PhoneContact phone;
        bool phoneChecked, options, autoUnmask;
        int? callDue;
        int caller, option, preferredZoom, phoneHash;
        static readonly string[] OptionLabels={"Anzeigename","Pausenanzeige","Charakterrad","Maske nach Respawn ab","Kamera beim Öffnen","Haltezeit","Radansicht","Gesicht bearbeiten"};
        static readonly string[] ZoomNames={"Porträt","Nah","Schultern"};
        static readonly float[] ZoomValues={32f,23f,45f};

        void StopPhone()
        {
            callDue=null;
            try { phone?.Dispose(); }
            catch (Exception ex) { log.Write("phone detach "+ex.GetType().Name); }
            phone=null;
        }

        void UpdatePhone(int p)
        {
            try
            {
                if (!phoneChecked)
                {
                    phoneChecked=true;
                    string path=Path.Combine(BaseDirectory,"iFruitAddon2.dll");
                    var library=AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a=>
                        string.Equals(a.GetName().Name,"iFruitAddon2",StringComparison.OrdinalIgnoreCase));
                    if (library==null && File.Exists(path)) library=Assembly.LoadFrom(path);
                    if (library==null) { log.Write("phone optional API absent, Ctrl+O available"); return; }
                    phoneHash=Call<int>(GET_HASH_KEY,"cellphone_flashhand");
                    phone=new PhoneContact(library,()=> {
                        caller=PlayerPed();
                        callDue=unchecked(Game.GameTime+1050);
                        log.Write("phone contact answered");
                    });
                    log.Write("phone SlotFour registered");
                }
                if (phone!=null && Call<int>(GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH,phoneHash)>0)
                    phone.Tick();
            }
            catch (Exception ex)
            {
                log.Write("optional phone disabled "+ex);
                StopPhone();
            }
            if (callDue.HasValue && unchecked(Game.GameTime-callDue.Value)>=0)
            {
                callDue=null;
                if (p==caller && !options && !edit && choices==null) ToggleOptions(p);
            }
        }

        void ToggleOptions(int p)
        {
            if (options) { options=false; return; }
            if (!Ready(p) || recovery.Pending || edit || choices!=null)
            {
                Tell("Einstellungen im freien Spiel zu Fuss öffnen");
                return;
            }
            StopInput();
            options=true;
            option=0;
            log.Write("settings open");
        }

        void ApplyOption(int dir)
        {
            if (option==OptionLabels.Length-1)
            {
                if (fourth==0) { Tell("Zuerst zu SlotFour wechseln"); return; }
                options=false;
                OpenEditor();
                return;
            }
            string name=displayName;
            bool card=pauseCard, wheelOn=useWheel, unmask=autoUnmask;
            int zoom=preferredZoom, delay=delayMs;
            bool gameWheel=preferGameWheel;
            switch(option)
            {
                case 0:
                    name=Studio.CleanName(Game.GetUserInput(displayName));
                    input=Keys.None;
                    if (name.Length==0 || name==displayName) return;
                    break;
                case 1: card=!card; break;
                case 2: wheelOn=!wheelOn; break;
                case 3: unmask=!unmask; break;
                case 4: zoom=Studio.Wrap(zoom+dir,0,2); break;
                case 5: delay=250*Studio.Wrap(delay/250+dir,1,10); break;
                case 6: gameWheel=!gameWheel; break;
            }
            var ini=ScriptSettings.Load(Path.Combine(BaseDirectory,"SlotFour.ini"));
            ini.SetValue("Display","Name",name);
            ini.SetValue("Display","PauseCard",card);
            ini.SetValue("Display","Zoom",zoom);
            ini.SetValue("Input","Wheel",wheelOn);
            ini.SetValue("Input","WheelHoldMs",delay);
            ini.SetValue("Input","GameWheel",gameWheel);
            ini.SetValue("Gameplay","AutoUnmask",unmask);
            if (!ini.Save()) { Tell("SlotFour.ini konnte nicht gespeichert werden"); return; }
            displayName=name; pauseCard=card; useWheel=wheelOn;
            autoUnmask=unmask; preferredZoom=zoom;
            delayMs=delay; preferGameWheel=gameWheel;
            if (option==0) Tell("Anzeigename gespeichert: "+name);
            log.Write("settings saved "+OptionLabels[option]);
        }

        void SettingsMenu(Keys key)
        {
            key=PanelInput(key);
            if (key==Keys.Back) { options=false; return; }
            option=Studio.Wrap(option+(key==Keys.Up?-1:key==Keys.Down?1:0),0,OptionLabels.Length-1);
            if (key==Keys.Enter || (option>0 && option<OptionLabels.Length-1 && (key==Keys.Left || key==Keys.Right)))
                ApplyOption(key==Keys.Left?-1:1);
            if (!options) return;
            string[] values={displayName,pauseCard?"An":"Aus",useWheel?"An":"Aus",autoUnmask?"An":"Aus",
                ZoomNames[preferredZoom],delayMs+" ms",preferGameWheel?"GTA":"Klassisch",fourth==0?"Inaktiv":"Öffnen"};
            Header("Einstellungen","SLOT FOUR","MOD");
            for (int i=0;i<values.Length;i++)
                PanelRow(i,OptionLabels[i],values[i],i==option,-1);
            Footer(values.Length,"A / Enter   Ändern     B / Zurück   Ende","Änderungen gelten für alle Spielstände.");
        }
    }
}
