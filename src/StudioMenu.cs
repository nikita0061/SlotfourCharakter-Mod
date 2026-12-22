using System;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using static GTA.Native.Function;
using static GTA.Native.Hash;

namespace SlotFour
{
    public sealed partial class SlotFourScript
    {
        float panelWidth, panelX, yaw, fov;
        const float Top=.114f, First=.222f, Height=.046f;
        int hairMax;
        static readonly int[] PanelControls={19,21,22,23,24,25,27,30,31,37,44,45,75,140,141,142,172,173,174,175,176,177,201,202,205,206};

        static Keys PanelInput(Keys key)
        {
            foreach(int action in PanelControls) Call(DISABLE_CONTROL_ACTION,0,action,true);
            if (Tap(177) || Tap(202)) return Keys.Back;
            if (Tap(176) || Tap(201)) return Keys.Enter;
            if (Tap(172)) return Keys.Up;
            if (Tap(173)) return Keys.Down;
            if (Tap(174)) return Keys.Left;
            if (Tap(175)) return Keys.Right;
            if (Tap(205)) return Keys.PageUp;
            if (Tap(206)) return Keys.PageDown;
            return key;
        }

        static void Box(float x,float y,float width,float height,int r,int g,int b,int opacity=245)
        {
            if (width>0) Call(DRAW_RECT,x+width/2,y+height/2,width,height,r,g,b,opacity,false);
        }

        void Caption(float x,float y,string value,float scale,bool right=false,int font=0,bool accent=false)
        {
            float at=panelX+x*panelWidth;
            Call(SET_TEXT_FONT,font);
            Call(SET_TEXT_SCALE,0f,scale);
            Call(SET_TEXT_COLOUR,accent?115:245,accent?233:247,accent?210:249,255);
            Call(SET_TEXT_CENTRE,false);
            Call(SET_TEXT_RIGHT_JUSTIFY,right);
            Call(SET_TEXT_WRAP,right?panelX:at,right?at:panelX+panelWidth);
            Call(BEGIN_TEXT_COMMAND_DISPLAY_TEXT,"STRING");
            Call(ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME,value);
            Call(END_TEXT_COMMAND_DISPLAY_TEXT,at,y,0);
            Call(SET_TEXT_RIGHT_JUSTIFY,false);
            Call(SET_TEXT_WRAP,0f,1f);
        }

        void Header(string title,string category,string position)
        {
            float aspect=Math.Max(1f,Call<float>(GET_ASPECT_RATIO,false));
            panelWidth=Math.Min(.415f,.586f/aspect);
            panelX=Math.Max(.034f,.5f-.82f/aspect);
            Box(panelX,Top,panelWidth,First-Top,10,24,32);
            Box(panelX,Top,panelWidth,.004f,36,202,166);
            Caption(.045f,Top+.012f,category,.29f,false,0,true);
            Caption(.955f,Top+.012f,position,.29f,true);
            Caption(.04f,Top+.039f,title,.57f,false,4);
        }

        void PanelRow(int i,string title,string value,bool selected,float ratio)
        {
            float y=First+i*Height;
            Box(panelX,y,panelWidth,Height,selected?12:15,selected?114:26,selected?101:36,selected?255:234);
            if (selected) Box(panelX,y,.003f,Height,97,245,206);
            Caption(.045f,y+.005f,title,.332f);
            Caption(.956f,y+.005f,selected && ratio>=0?"<  "+value+"  >":value,.332f,true);
            if (ratio<0) return;
            float w=panelWidth*.223f, x=panelX+panelWidth*.535f;
            Box(x,y+.021f,w,.004f,65,84,93);
            Box(x,y+.021f,w*Math.Max(0,Math.Min(1,ratio)),.004f,112,239,210);
        }

        void Footer(int count,string first,string second)
        {
            float y=First+count*Height;
            Box(panelX,y,panelWidth,.085f,8,17,24);
            Caption(.04f,y+.009f,first,.274f);
            Caption(.04f,y+.044f,second,.263f,false,0,true);
        }

        void AdjustCamera()
        {
            if (camera==0 || !Call<bool>(DOES_CAM_EXIST,camera)) return;
            Call(DISABLE_CONTROL_ACTION,0,1,true);
            Call(DISABLE_CONTROL_ACTION,0,2,true);
            float dt=Math.Min(.05f,Game.LastFrameTime);
            float dx=Call<float>(GET_DISABLED_CONTROL_NORMAL,0,1);
            float dy=Call<float>(GET_DISABLED_CONTROL_NORMAL,0,2);
            if (Game.IsKeyPressed(Keys.Q)) dx=-1;
            if (Game.IsKeyPressed(Keys.E)) dx=1;
            if (Game.IsKeyPressed(Keys.R)) dy=-1;
            if (Game.IsKeyPressed(Keys.F)) dy=1;
            if (Math.Abs(dx)>.12f) yaw=Math.Max(-1.35f,Math.Min(1.35f,yaw+dx*dt*1.6f));
            if (Math.Abs(dy)>.12f) fov=Math.Max(21f,Math.Min(48f,fov+dy*dt*28f));
            Vector3 head=Call<Vector3>(GET_WORLD_POSITION_OF_ENTITY_BONE,fourth,Call<int>(GET_PED_BONE_INDEX,fourth,31086));
            Vector3 front=Call<Vector3>(GET_ENTITY_FORWARD_VECTOR,fourth);
            Vector3 side=new Vector3(front.Y,-front.X,0f);
            float cos=(float)Math.Cos(yaw), sin=(float)Math.Sin(yaw);
            Vector3 eye=head+(front*cos+side*sin)*.95f;
            Vector3 target=head+(side*cos-front*sin)*(.0038f*fov);
            Call(SET_CAM_COORD,camera,eye.X,eye.Y,head.Z+.035f);
            Call(POINT_CAM_AT_COORD,camera,target.X,target.Y,head.Z+.012f);
            Call(SET_CAM_FOV,camera,fov);
        }

        void Editor(Keys key)
        {
            key=PanelInput(key);
            if (key==Keys.Back) { CloseEditor(); return; }
            AdjustCamera();
            int page=Studio.Page(row);
            if (key==Keys.PageUp || key==Keys.PageDown)
                row=Studio.Start[Studio.Wrap(page+(key==Keys.PageUp?-1:1),0,2)];
            if (key==Keys.Up || key==Keys.Down) row=Studio.Step(row,key==Keys.Up?-1:1);
            if (!pendingFace && key==Keys.Enter)
            {
                Sync(true);
                if (blocked) Tell("Vorschau, kein Speichern: "+Status());
                else { Save(); CloseEditor(); return; }
            }
            if (!pendingFace && (key==Keys.Left || key==Keys.Right))
            {
                Studio.Change(avatar,row,key==Keys.Left?-1:1,hairMax);
                if (row<4) Blend(); else Details();
                log.Write("editor "+Studio.Titles[row]+"="+Studio.Value(avatar,row));
            }
            page=Studio.Page(row);
            int start=Studio.Start[page],end=Studio.Start[page+1];
            Header(Studio.Pages[page],"GESICHT   /   "+displayName,(page+1)+" / 3");
            for (int i=start;i<end;i++)
            {
                int v=Studio.Value(avatar,i),min=Studio.Minimum(i),max=Studio.Maximum(i,hairMax);
                string value=i==2 || i==3 ? v*10+" %" : v.ToString();
                PanelRow(i-start,Studio.Titles[i],value,i==row,(v-min)/(float)Math.Max(1,max-min));
            }
            Footer(end-start,"LB / RB   Seite     Rechter Stick   Kamera",
                pendingFace?"Gesicht wird geladen":blocked?"Nur Vorschau   /   B zum Schließen":"A   Speichern     B   Schließen");
        }
    }
}
