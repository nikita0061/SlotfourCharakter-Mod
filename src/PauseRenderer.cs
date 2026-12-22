using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using GTA;
using static GTA.Native.Function;
using static GTA.Native.Hash;

namespace SlotFour
{
    // ScriptHookV texture calls must run on the native thread. Keep waits,
    // keyboard input and model streaming in the regular SlotFour script.
    [ScriptAttributes(NoScriptThread=true)]
    public sealed class PauseRenderer : Script
    {
        internal static string NameToShow;
        internal static SessionLog Log;
        internal static bool Visible;
        int texture=-1, started;
        string loaded;
        bool failed, sawMenu;
        float aspect, right;

        [DllImport("ScriptHookV.dll",ExactSpelling=true,EntryPoint="?createTexture@@YAHPEBD@Z")]
        static extern int CreateTexture([MarshalAs(UnmanagedType.LPStr)] string filename);
        [DllImport("ScriptHookV.dll",ExactSpelling=true,EntryPoint="?drawTexture@@YAXHHHHMMMMMMMMMMMM@Z")]
        static extern void DrawTexture(int id,int instance,int level,int time,float width,float height,
            float cx,float cy,float x,float y,float rotation,float scale,float r,float g,float b,float a);

        public PauseRenderer()
        {
            Tick+=(s,e)=>UpdateLabel();
            Aborted+=(s,e)=>{ NameToShow=null; UpdateLabel(); };
        }

        void Prepare(string label)
        {
            string path=Path.Combine(BaseDirectory,"SlotFour","PauseName.png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var bitmap=new Bitmap(440,60))
            using (var g=Graphics.FromImage(bitmap))
            using (var font=new Font("Arial",41f,FontStyle.Bold,GraphicsUnit.Pixel))
            using (var format=new StringFormat { Alignment=StringAlignment.Far,LineAlignment=StringAlignment.Center })
            {
                g.Clear(Color.FromArgb(20,23,26));
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                float width=Math.Max(420,g.MeasureString(label,font).Width);
                g.ScaleTransform(420/width,1);
                g.DrawString(label,font,Brushes.White,new RectangleF(10,0,width,60),format);
                bitmap.Save(path,ImageFormat.Png);
            }
            texture=CreateTexture(path);
            if (texture<0) throw new InvalidOperationException("createTexture failed");
            loaded=label;
            Log?.Write("pause label ready id="+texture);
        }

        void Show(bool on)
        {
            // Reuse the same instance so the first gameplay frame cancels the timed draw.
            DrawTexture(texture,0,100,on?120000:1,.223f/aspect,.031f/aspect,
                1,0,right,.061f,0,aspect,1,1,1,on?1:0);
            Visible=on;
            Log?.Write(on?"pause label draw aspect="+aspect:"pause label clear");
        }

        void UpdateLabel()
        {
            if (failed) return;
            try
            {
                string label=NameToShow;
                if (Visible && label!=loaded) Show(false);
                if (label==null) return;
                if (label!=loaded) Prepare(label);
                bool menu=Call<bool>(IS_PAUSE_MENU_ACTIVE);
                int now=Environment.TickCount;
                if (Visible)
                {
                    if (menu) sawMenu=true;
                    else if (sawMenu || unchecked(now-started)>300) Show(false);
                    return;
                }
                if (!menu && !Call<bool>(IS_DISABLED_CONTROL_JUST_PRESSED,0,199)
                    && !Call<bool>(IS_DISABLED_CONTROL_JUST_PRESSED,0,200)) return;
                aspect=Math.Max(1f,Call<float>(GET_ASPECT_RATIO,false));
                right=.5f+.623f/aspect;
                started=now;
                sawMenu=menu;
                Show(true);
            }
            catch (Exception ex)
            {
                failed=true;
                Visible=false;
                Log?.Write("pause label disabled "+ex);
            }
        }
    }
}
