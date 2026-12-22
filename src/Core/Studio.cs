using System;
using System.Linq;

namespace SlotFour
{
    internal static class Studio
    {
        public static readonly string[] Pages={"Profil","Nase & Brauen","Konturen"};
        public static readonly int[] Start={0,10,17,25};
        public static readonly string[] Titles={
            "Vater","Mutter","Gesichtsform","Hautton","Frisur","Nasenbreite","Augenöffnung","Kieferbreite","Kinnbreite","Halsbreite",
            "Nasenspitze","Nasenlänge","Nasenrücken","Spitzenwinkel","Nasenwinkel","Brauenhöhe","Brauentiefe",
            "Wangenhöhe","Wangentiefe","Wangenbreite","Lippenfülle","Kieferform","Kinnhöhe","Kinnlänge","Kinngrübchen"
        };
        // Retain original XML ordering for the first five facial morphs.
        public static readonly int[] Morph={0,11,13,17,19,1,2,3,4,5,6,7,8,9,10,12,14,15,16,18};
        public static int Page(int i)=>i<10?0:i<17?1:2;
        public static int Wrap(int v,int min,int max)=>v<min?max:v>max?min:v;
        public static int Step(int row,int direction)
        {
            int page=Page(row);
            return Wrap(row+direction,Start[page],Start[page+1]-1);
        }
        public static int Value(Avatar a,int i)=>i<10?a.Face[i]:a.Extra[i-10];
        public static int Minimum(int i)=>i<10?Avatar.Min[i]:-10;
        public static int Maximum(int i,int hair)=>i==4?Math.Min(Avatar.Max[4],Math.Max(0,hair)):i<10?Avatar.Max[i]:10;
        public static void Change(Avatar a,int i,int step,int hair)
        {
            int value=Wrap(Value(a,i)+step,Minimum(i),Maximum(i,hair));
            if (i<10) a.Face[i]=value; else a.Extra[i-10]=value;
        }
        public static string CleanName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            return new string(raw.Where(c=>char.IsLetterOrDigit(c) || " ._'-".Contains(c)).ToArray())
                .Trim().SubstringSafe(16).TrimEnd();
        }
        static string SubstringSafe(this string text,int max)=>text.Length>max?text.Substring(0,max):text;
    }
}
