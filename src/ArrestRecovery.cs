using GTA;
using static GTA.Native.Function;
using static GTA.Native.Hash;

namespace SlotFour
{
    public sealed partial class SlotFourScript
    {
        readonly ArrestFade arrestFade=new ArrestFade();

        void CheckArrestFade(string gate,int player,int model,bool manual)
        {
            if (!arrestFade.Armed) return;
            if (gate==null || gate=="loading" || gate=="dead" || gate=="pause" ||
                (player!=0 && model!=Freemode))
            {
                log.Write("arrest fade end phase="+(gate??"gameplay")+" player="+player);
                arrestFade.Reset();
                return;
            }
            if (gate!="fade")
            {
                arrestFade.Observe(Game.GameTime,player,false,false,false);
                return;
            }

            bool black=Call<bool>(IS_SCREEN_FADED_OUT) && !Call<bool>(IS_SCREEN_FADING_IN)
                && !Call<bool>(IS_SCREEN_FADING_OUT);
            bool busy=Call<bool>(GET_MISSION_FLAG) || Call<bool>(IS_CUTSCENE_ACTIVE)
                || Call<bool>(IS_PLAYER_SWITCH_IN_PROGRESS) || Call<bool>(IS_NEW_LOAD_SCENE_ACTIVE);
            bool collision=Call<bool>(HAS_COLLISION_LOADED_AROUND_ENTITY,player);
            bool control=Call<bool>(IS_PLAYER_CONTROL_ON,Game.Player.Handle);
            int wanted=Call<int>(GET_PLAYER_WANTED_LEVEL,Game.Player.Handle);
            bool ready=black && !busy && collision && wanted==0 && model==Freemode
                && Call<bool>(IS_PED_ON_FOOT,player) && !Call<bool>(IS_PED_BEING_ARRESTED,player);
            log.Change("arrest fade",$"player={player} old={fourth} black={black} busy={busy} collision={collision} control={control} wanted={wanted} ready={ready}");
            var action=arrestFade.Observe(Game.GameTime,player,ready,control,manual);
            if (action==FadeAction.Wait) return;
            // Do not change ped, control, wanted level or save data behind a black screen.
            log.Write("arrest fade request="+action+" player="+player);
            Call(DO_SCREEN_FADE_IN,750);
        }
    }
}
