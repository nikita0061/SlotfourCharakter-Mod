using System;
using GTA;
using GTA.Math;
using GTA.Native;
using static GTA.Native.Function;
using static GTA.Native.Hash;

namespace SlotFour
{
    public sealed partial class SlotFourScript
    {
        int parked, incident=-1, maskCheckPed, maskCheckAt, lastMask=-1;
        Revision parkedRevision;
        readonly AidTimer aid=new AidTimer();

        static bool Matches(int id,int model)=>id!=0 && Call<bool>(DOES_ENTITY_EXIST,id)
            && Call<int>(GET_ENTITY_MODEL,id)==model;

        static Vector3 Position(int id)=>Call<Vector3>(GET_ENTITY_COORDS,id,false);

        void Wander(int id)
        {
            if (id==PlayerPed() || !Call<bool>(IS_PED_ON_FOOT,id)) return;
            Vector3 at=Position(id);
            Call(TASK_WANDER_IN_AREA,id,at.X,at.Y,at.Z,45f,3f,4f);
            log.Write("wander actor="+id);
        }

        void DropParked(bool release)
        {
            int id=parked;
            parked=0; parkedRevision=null;
            if (id==0) return;
            log.Write("end idle actor="+id+" release="+release);
            if (release && id!=PlayerPed() && Matches(id,Freemode))
                Entity.FromHandle(id)?.MarkAsNoLongerNeeded();
        }

        int Rejoin(int player)
        {
            if (parked==0) return 0;
            int id=parked;
            bool available=id!=player && Alive(id,Freemode);
            bool reuse=WorldRules.Reuse(WorldRules.SameVisit(parkedRevision,current),available,
                available && Call<bool>(IS_PED_ON_FOOT,id),available?(Position(id)-Position(player)).Length():-1f);
            DropParked(!reuse);
            if (!reuse) return 0;
            Call(CLEAR_PED_TASKS,id);
            log.Write("resume actor="+id);
            return id;
        }

        void EndAid()
        {
            aid.Reset();
            int id=incident; incident=-1;
            if (id>=0) Call(DELETE_INCIDENT,id);
        }

        void UpdateAid()
        {
            if (original==PlayerPed() || !Story(originalModel) || !Matches(original,originalModel))
            {
                if (aid.Active) EndAid();
                return;
            }
            if (!Call<bool>(IS_ENTITY_DEAD,original,false))
            {
                if (aid.Active)
                {
                    EndAid();
                    log.Write("story actor alive after emergency");
                    Wander(original);
                }
                return;
            }
            if (!aid.Active)
            {
                aid.Start(Game.GameTime);
                using (var result=new OutputArgument())
                {
                    if (Call<bool>(CREATE_INCIDENT_WITH_ENTITY,5,original,2,3f,result,0,0))
                        incident=result.GetResult<int>();
                }
                log.Write("ambulance requested target="+original+" incident="+incident);
                Tell("Story-Figur verletzt. Rettung laeuft.");
                return;
            }
            if (!aid.Due(Game.GameTime)) return;
            // Keep the original entity. Never warp a player or manufacture a story clone.
            Vector3 at=Position(original);
            using (var safe=new OutputArgument())
            {
                if (!Call<bool>(GET_SAFE_COORD_FOR_PED,at.X,at.Y,at.Z,true,safe,16))
                {
                    log.Write("aid deferred: no safe ground");
                    return;
                }
                Vector3 dest=safe.GetResult<Vector3>();
                if (!((dest-at).Length()<45f)) { log.Write("aid deferred: ground too far"); return; }
                Call(RESURRECT_PED,original);
                Call(SET_ENTITY_COORDS_NO_OFFSET,original,dest.X,dest.Y,dest.Z,false,false,true);
                Call(SET_ENTITY_HEALTH,original,Call<int>(GET_ENTITY_MAX_HEALTH,original),0,0);
                Call(CLEAR_PED_TASKS_IMMEDIATELY,original);
                log.Write("on-site aid result="+Alive(original,originalModel));
            }
        }

        void RemoveMask(int p,bool manual)
        {
            if (p!=PlayerPed() || p!=fourth || !Alive(p,Freemode)) return;
            int before=Call<int>(GET_PED_DRAWABLE_VARIATION,p,1);
            if (before!=0 && Call<bool>(IS_PED_COMPONENT_VARIATION_VALID,p,1,0,0))
                Call(SET_PED_COMPONENT_VARIATION,p,1,0,0,0);
            int after=Call<int>(GET_PED_DRAWABLE_VARIATION,p,1);
            log.Write($"mask clear manual={manual} from={before} to={after}");
            if (manual) Tell(after==0?"Maske abgelegt":"Maske konnte nicht entfernt werden");
            RefreshPortrait();
        }

        void TrackMask(int p)
        {
            int drawable=Call<int>(GET_PED_DRAWABLE_VARIATION,p,1);
            int color=Call<int>(GET_PED_TEXTURE_VARIATION,p,1);
            if (drawable!=lastMask)
            {
                lastMask=drawable;
                RefreshPortrait();
            }
            log.Change("mask",$"actor={p} drawable={drawable} texture={color}");
            if (!recovery.Pending || !autoUnmask) return;
            if (maskCheckPed!=p)
            {
                maskCheckPed=p;
                maskCheckAt=Game.GameTime+1000;
            }
            if (maskCheckAt!=0 && unchecked(Game.GameTime-maskCheckAt)>=0)
            {
                maskCheckAt=0;
                if (drawable!=0) RemoveMask(p,false);
            }
        }
    }
}
