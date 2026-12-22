using Game = GTA.Game;
using System;
using GTA.Native;
using static GTA.Native.Function;
using static GTA.Native.Hash;

namespace SlotFour
{
    public sealed partial class SlotFourScript
    {
        int selfPhoto=-1, storyPhoto=-1, photoAt, storyPhotoAt;
        string displayName;
        bool pauseCard;

        static void ReleasePhoto(ref int photo)
        {
            if (photo>=0) Call(UNREGISTER_PEDHEADSHOT,photo);
            photo=-1;
        }

        void RefreshPortrait()
        {
            ReleasePhoto(ref selfPhoto);
            photoAt=Game.GameTime+450;
        }

        void ReleasePhotos()
        {
            ReleasePhoto(ref selfPhoto);
            ReleasePhoto(ref storyPhoto);
        }

        void UpdatePhotos(int p)
        {
            if (storyPhoto<0 && Alive(original,originalModel) && unchecked(Game.GameTime-storyPhotoAt)>=0)
            {
                storyPhoto=Call<int>(REGISTER_PEDHEADSHOT,original);
                storyPhotoAt=Game.GameTime+3000;
                log.Write("portrait story="+storyPhoto);
            }
            if (selfPhoto<0 && !pendingFace && unchecked(Game.GameTime-photoAt)>=0)
            {
                selfPhoto=Call<int>(REGISTER_PEDHEADSHOT,p);
                log.Write("portrait self="+selfPhoto);
                photoAt=Game.GameTime+3000;
            }
        }

        static void TextAt(float x,float y,string value,float scale,int font=0)
        {
            Call(SET_TEXT_FONT,font);
            Call(SET_TEXT_CENTRE,true);
            Call(SET_TEXT_SCALE,0f,scale);
            Call(SET_TEXT_COLOUR,250,250,250,255);
            Call(SET_TEXT_OUTLINE);
            Call(BEGIN_TEXT_COMMAND_DISPLAY_TEXT,"STRING");
            Call(ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME,value);
            Call(END_TEXT_COMMAND_DISPLAY_TEXT,x,y,0);
        }

        static void Portrait(int photo,float x,float y,float size,float aspect,string fallback)
        {
            if (photo>=0 && Call<bool>(IS_PEDHEADSHOT_VALID,photo) && Call<bool>(IS_PEDHEADSHOT_READY,photo))
            {
                var txd=Call<string>(GET_PEDHEADSHOT_TXD_STRING,photo);
                if (!string.IsNullOrEmpty(txd))
                {
                    Call(DRAW_SPRITE,txd,txd,x,y,size/aspect,size,0f,255,255,255,255,false,0);
                    return;
                }
            }
            TextAt(x,y-.018f,fallback,.38f,4);
        }

        string StoryName()=>originalModel==0x0D7114C9?"Michael":
            originalModel==unchecked((int)0x9B22DBAF)?"Franklin":"Trevor";

        // Equal-height scanlines give the radial menu a circular outline at any aspect ratio.
        void DrawRadial()
        {
            float aspect=Math.Max(1f,Call<float>(GET_ASPECT_RATIO,false));
            const float cx=.804f,cy=.703f,r=.182f;
            const int rows=76;
            float h=r*2/rows;
            for (int i=0;i<rows;i++)
            {
                float dy=(i+.5f)*h-r;
                float span=(float)Math.Sqrt(r*r-dy*dy);
                float mid=Math.Min(span,Math.Abs(dy));
                Slice(cx,cy+dy,mid*2/aspect,h,dy<0?Selection.Edit:Selection.Return);
                if (span>mid)
                {
                    float offset=(span+mid)/2/aspect;
                    Slice(cx-offset,cy+dy,(span-mid)/aspect,h,Selection.Unmask);
                    Slice(cx+offset,cy+dy,(span-mid)/aspect,h,Selection.None);
                }
            }
            Portrait(selfPhoto,cx,cy-.106f,.082f,aspect,"IV");
            Portrait(storyPhoto,cx,cy+.103f,.082f,aspect,StoryName().Substring(0,1));
            TextAt(cx,cy-.064f,recovery.Pending?"Respawn":"Gesicht",.29f,4);
            TextAt(cx,cy+.138f,StoryName(),.31f,4);
            TextAt(cx-.112f/aspect,cy-.016f,"Maske ab",.28f,4);
            TextAt(cx+.112f/aspect,cy-.016f,"Abbruch",.28f,4);
            TextAt(cx,cy-.023f,"IV",.45f,4);
            TextAt(cx,cy+r+.009f,displayName,.39f,4);
            if (!recovery.Pending) TextAt(cx,cy+r+.052f,"Y / Strg+O   Einstellungen",.26f);
        }

        void Slice(float x,float y,float w,float h,Selection part)
        {
            bool active=custom.Choice==part && part!=Selection.None;
            bool side=part==Selection.None || part==Selection.Unmask;
            Call(DRAW_RECT,x,y,w,h+.00035f,active?12:side?15:32,active?151:side?22:43,active?132:side?30:55,active?245:226,false);
        }

        // Presentation only. Never write the campaign index or the protagonist's stats.
        void DrawPauseCard()
        {
            float aspect=Math.Max(1f,Call<float>(GET_ASPECT_RATIO,false));
            float right=.5f+.709f/aspect;
            Call(SET_SCRIPT_GFX_DRAW_BEHIND_PAUSEMENU,false);
            Call(SET_SCRIPT_GFX_DRAW_ORDER,8);
            try
            {
                Call(DRAW_RECT,right-.153f/aspect,.099f,.306f/aspect,.078f,15,23,31,255,false);
                Call(DRAW_RECT,right-.303f/aspect,.099f,.006f/aspect,.078f,24,190,157,255,false);
                Portrait(selfPhoto,right-.039f/aspect,.099f,.075f,aspect,"IV");
                TextAt(right-.19f/aspect,.065f,displayName,.39f,4);
                TextAt(right-.19f/aspect,.103f,"SLOT IV",.26f);
            }
            finally { Call(SET_SCRIPT_GFX_DRAW_ORDER,1); }
        }
    }
}
