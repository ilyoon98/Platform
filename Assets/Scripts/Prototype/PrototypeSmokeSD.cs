using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestGunPrototype
{
    public sealed partial class PrototypeSmoke
    {
        IEnumerator CaptureSD(string name)=>CaptureSpore(name,"SD-RENDER");
        IEnumerator SDChecks()
        {
            yield return null;PrototypeSave.Data=new ProgressData();PrototypeSave.Settings=new PrototypeSettings();G.StartGame(true);
            yield return new WaitForSeconds(.6f);StillEnemies();Place(-5);
            var p=G.Player;var v=p.GetComponent<PrototypeCourierVisual>();var rig=v.Rig;
            Check(rig!=null&&rig.IsSD&&rig.BodyFrameCount==48,"SD-LOAD","All 48 SD movement/combat body frames load");if(rig==null)yield break;
            Pointer(new Vector2(950,390));yield return new WaitForSeconds(.2f);
            Check(p.Melee&&rig.Visible&&!v.WeaponVisible,"SD-UNARMED","Fresh-stage unarmed courier uses SD body and separate hands");yield return CaptureSD("sd-unarmed");
            for(int i=0;i<4;i++){p.UnlockWeapon(i,1);p.Magazines[i]=10;p.Ammunition[i]=30;}p.Equip(0);
            G.Follow.enabled=false;G.Follow.SetPreviewPosition(new Vector3(-5,1.45f,-10));Camera.main.orthographicSize=2;G.GetComponent<PrototypeUI>().enabled=false;
            var frames=new HashSet<int>();float until=Time.time+.85f;bool stable=true;
            while(Time.time<until){yield return new WaitForEndOfFrame();frames.Add(rig.BodyFrameIndex);stable&=rig.Visible&&rig.RegistrationOrigin==new Vector2(288,530);}
            Check(frames.Count==4&&stable,"SD-IDLE","Four idle frames, common fixed canvas origin");yield return CaptureSD("sd-idle");
            frames.Clear();Keys(Key.D,Key.LeftShift);until=Time.time+.9f;
            while(Time.time<until){yield return new WaitForEndOfFrame();if(rig.PoseId=="run")frames.Add(rig.BodyFrameIndex);}
            Check(frames.Count==8&&rig.MaxJointError<.001f,"SD-RUN","Eight running frames with fixed-length arms");Keys();Place(-5);yield return new WaitForSeconds(.3f);
            frames.Clear();Keys(Key.Space);until=Time.time+1.5f;
            while(Time.time<until){yield return new WaitForEndOfFrame();if(rig.PoseId=="jump")frames.Add(rig.BodyFrameIndex);if(!p.Grounded)Keys();}
            Check(frames.Count==6,"SD-JUMP","Six takeoff/rise/apex/fall/land frames; seen="+string.Join(",",frames));
            Place(-5);yield return new WaitForSeconds(.2f);Keys(Key.S);yield return new WaitForSeconds(.2f);
            Check(v.ActionId=="crouch"&&rig.Visible&&rig.IsSD,"SD-CROUCH","Crouch remains SD");yield return CaptureSD("sd-crouch");Keys();yield return new WaitForSeconds(.2f);
            p.Magazines[0]=5;p.StartReload();yield return new WaitForSeconds(.15f);Check(p.Reloading&&rig.Visible,"SD-RELOAD","Reload keeps SD visual and gameplay timer");yield return CaptureSD("sd-reload");yield return new WaitForSeconds(1.4f);
            p.Equip(4);p.TryShoot();yield return new WaitForSeconds(.08f);Check(rig.Visible&&!v.WeaponVisible,"SD-MELEE","Melee punch keeps SD appearance");yield return CaptureSD("sd-melee");
            p.Equip(0);yield return new WaitForSeconds(.3f);G.Pause();v.enabled=false;
            bool all=true;
            foreach(string action in new[]{"idle","run","jump"})
            {
                int count=action=="idle"?4:action=="run"?8:6;
                for(int i=0;i<count;i++)
                {
                    float elapsed=action=="jump"?(i==0?0:i==1?.05f:.15f):(i+.1f)/(action=="idle"?6:12),speed=action=="jump"?(i<=2?6:i==3?0:-6):0;
                    all&=rig.Show(action,0,Vector2.right,true,elapsed,action=="jump"&&i==5,speed)&&rig.BodyFrameIndex==i&&rig.MaxJointError<.001f;
                    yield return CaptureSD("sd-frame-"+action+"-"+(i+1));
                }
            }
            Check(all,"SD-FRAMES","All 18 body frames assembled in actual runtime");
            for(int slot=0;slot<4;slot++)
            {
                bool good=true;for(int deg=-180;deg<=180;deg+=10){float a=deg*Mathf.Deg2Rad;good&=rig.Show("idle",slot,new Vector2(Mathf.Cos(a),Mathf.Sin(a)),true)&&rig.MaxJointError<.001f;}
                Check(good,"SD-AIM-"+slot,"All aim quadrants and mirroring preserve arm lengths");rig.Show("idle",slot,Vector2.right,true);yield return CaptureSD("sd-weapon-"+slot);
                rig.Show("idle",slot,new Vector2(-.7f,.7f),true);yield return CaptureSD("sd-left-up-"+slot);
            }
            v.enabled=true;G.Resume();p.Equip(0);G.Follow.enabled=true;G.GetComponent<PrototypeUI>().enabled=true;Camera.main.orthographicSize=PrototypeCameraFollow.GameplaySize;
            yield return new WaitForSeconds(.3f);Vector2 muzzle;Check(v.TryGetShotMuzzle(out muzzle)&&Vector2.Distance(muzzle,rig.Muzzle)<.001f,"SD-MUZZLE","Gameplay shot origin matches rig muzzle");yield return CaptureSD("sd-game-scale");
            G.RestartStage();yield return new WaitForSeconds(.5f);StillEnemies();Check(G.Player.GetComponent<PrototypeCourierVisual>().Rig.Visible&&(Camera.main.cullingMask&(1<<30))==0,"SD-RESTART","Restart retains SD rendering without duplicate parts");
            yield return SDCombatChecks();
            yield return SDPolishChecks();
        }
        IEnumerator SDPolishChecks()
        {
            var p=G.Player;var v=p.GetComponent<PrototypeCourierVisual>();var rig=v.Rig;
            StillEnemies();Keys();Place(-5);p.UnlockWeapon(0,1);p.Equip(0);p.Magazines[0]=6;p.Ammunition[0]=40;
            yield return new WaitForSeconds(.3f);p.StartReload();yield return new WaitForSeconds(.45f);
            Check(v.ActionId=="idle"&&rig.PoseId=="idle"&&Mathf.Abs(v.Motion.raise)<.1f&&rig.MagazineVisible,"SD-POLISH-RELOAD","SD idle continues through reload with a single rig-owned lowering arc");
            Keys(Key.D);yield return new WaitForSeconds(.25f);float phase=v.Stride;Keys(Key.D,Key.LeftShift);yield return null;yield return null;
            Check(v.Stride>=phase&&rig.Visible,"SD-POLISH-STRIDE","Walking to running preserves stride while reloading");
            Keys();Place(-5);yield return new WaitForSeconds(.8f);
            G.Pause();v.enabled=false;bool attached=true;
            foreach(string pose in new[]{"idle","walk","crouch-walk","slide"})for(int slot=0;slot<4;slot++)
                for(int degrees=-180;degrees<=180;degrees+=15)for(int step=0;step<=4;step++)
                {
                    float radians=degrees*Mathf.Deg2Rad;rig.SetCombat(99,-1,true,step/4f);
                    attached&=rig.Show(pose,slot,new Vector2(Mathf.Cos(radians),Mathf.Sin(radians)),true,.15f,true)&&rig.HoldsWeapon&&rig.MaxJointError<.001f;
                }
            Check(attached,"SD-POLISH-RELOAD-AIM","2000 reload/pose/aim combinations retain exact hand attachment and fixed arm lengths");
            rig.SetCombat(99,-1,false,0);v.enabled=true;G.Resume();
            float[] lengths=new float[4];bool clean=true;
            for(int slot=0;slot<4;slot++)
            {
                var clip=PrototypeAudio.Gunshot(slot);lengths[slot]=clip.length;var samples=new float[clip.samples];clip.GetData(samples,0);float energy=0;
                foreach(float sample in samples){clean&=!float.IsNaN(sample)&&Mathf.Abs(sample)<1;energy+=sample*sample;}
                clean&=energy>1&&Mathf.Abs(samples[0])<.001f&&Mathf.Abs(samples[samples.Length-1])<.001f;Destroy(clip);
            }
            Check(clean&&lengths[2]<p.Definitions[2].shotInterval&&lengths[2]<lengths[0]&&lengths[0]<lengths[1]&&lengths[1]<lengths[3],"SD-POLISH-AUDIO","Four distinct finite, unclipped gun reports; SMG tail ends before its next shot");
        }
        IEnumerator SDCombatChecks()
        {
            var p=G.Player;var v=p.GetComponent<PrototypeCourierVisual>();var rig=v.Rig;
            Keys();Place(-5);StillEnemies();G.GetComponent<PrototypeUI>().enabled=false;
            G.Follow.enabled=false;G.Follow.SetPreviewPosition(new Vector3(-5,1.45f,-10));Camera.main.orthographicSize=2;
            for(int slot=0;slot<4;slot++)
            {
                p.UnlockWeapon(slot,1);p.Magazines[slot]=p.Definitions[slot].magazineSize;p.Ammunition[slot]=40;p.Equip(slot);
                Vector2 origin=Camera.main.WorldToScreenPoint(p.transform.position+new Vector3(0,.18f));Pointer(origin+Vector2.right*300);yield return new WaitForSeconds(.2f);
                int mag=p.ActiveAmmo;p.TryShoot();yield return null;
                Check(p.ActiveAmmo==mag-1&&rig.FlashVisible&&rig.HoldsWeapon,"SD-FIRE-"+slot,"New weapon fires one round with attached muzzle flash");yield return CaptureSD("sd-fire-"+slot);
                yield return new WaitForSeconds(.14f);
                if(slot==1||slot==3){Check(rig.SupportShift.sqrMagnitude>1,"SD-CYCLE-"+slot,"Pump/bolt operating hand moves after firing");yield return CaptureSD("sd-cycle-"+slot);}
                yield return new WaitForSeconds(.55f);Check(!rig.FlashVisible,"SD-FLASH-END-"+slot,"Flash clears after shot");
                p.Magazines[slot]=p.Definitions[slot].magazineSize-2;int reserve=p.ActiveReserve;p.StartReload();yield return new WaitForSeconds(p.Definitions[slot].reloadTime*.45f);
                Check(p.Reloading&&rig.MagazineVisible&&rig.Visible,"SD-RELOAD-"+slot,"Magazine/shell and support hand animate for this weapon");yield return CaptureSD("sd-reload-family-"+slot);
                yield return new WaitForSeconds(p.Definitions[slot].reloadTime*2.1f+.15f);
                Check(!p.Reloading&&p.ActiveAmmo==p.Definitions[slot].magazineSize&&p.ActiveReserve==reserve-2&&!rig.MagazineVisible,"SD-RELOAD-END-"+slot,"Reload transfers exactly two rounds and clears accessory");
                Check(PrototypeTheme.WeaponIcon(slot)==PrototypeCourierRigArt.SD.Find(PrototypeCourierRigArt.WeaponId(slot)).sprite.texture,"SD-ICON-"+slot,"HUD/wheel use the newly generated gun artwork");
            }
            p.Equip(0);p.Magazines[0]=2;p.StartReload();yield return new WaitForSeconds(.2f);p.Equip(4);yield return null;
            Check(!p.Reloading&&!rig.MagazineVisible,"SD-RELOAD-CANCEL","Weapon switch cancels reload visual and gameplay together");
            p.DebugSetHealth(100);p.ApplyDamage(5,Vector2.left,null);yield return null;yield return null;
            Check(rig.PoseId=="hit"&&rig.Visible,"SD-HIT","Nonlethal damage plays dedicated hit frames");yield return CaptureSD("sd-hit");yield return new WaitForSeconds(.6f);
            Check(rig.PoseId!="hit"&&p.Health==95,"SD-HIT-RECOVER","Hit returns to locomotion without changing damage");
            Place(-5);yield return new WaitForSeconds(.3f);G.Pause();v.enabled=false;rig.SetCombat(99,-1,false,0);
            foreach(string action in new[]{"walk","crouch-walk","slide","hit","melee","death"})
            {
                var clip=PrototypeCourierRigArt.SD.FindClip(action);bool good=true;
                for(int i=0;i<clip.frames.Length;i++)
                {
                    good&=rig.Show(action,action=="death"||action=="melee"?4:0,Vector2.right,true,(i+.1f)/clip.fps,true)&&rig.BodyFrameIndex==i;
                    if(action=="death"||action=="melee")good&=!rig.HoldsWeapon;
                    yield return CaptureSD("sd-combat-"+action+"-"+(i+1));
                }
                Check(good,"SD-CLIP-"+action,"All dedicated frames render and reach their intended index");
            }
            v.enabled=true;G.Resume();p.DebugSetHealth(1);p.ApplyDamage(5,Vector2.left,null,"gallery.trap.mist");yield return new WaitForSecondsRealtime(.15f);
            Check(G.Mode==GameMode.Defeat&&rig.PoseId=="death","SD-DEATH-START","Lethal trap damage enters defeat and death animation");yield return CaptureSD("sd-death-start");
            yield return new WaitForSecondsRealtime(.9f);Check(rig.BodyFrameIndex==5&&!rig.HoldsWeapon&&G.GetComponent<PrototypeSequenceArt>().Representative,"SD-DEATH-HOLD","Death reaches and holds last frame; defeat/gallery use SD artwork");yield return CaptureSD("sd-death-final");
            G.RestartStage();yield return new WaitForSeconds(.5f);StillEnemies();
            Check(G.Player.GetComponent<PrototypeCourierVisual>().Rig.PoseId!="death"&&G.Player.Health>0,"SD-DEATH-RESTART","Restart clears death state and restores living courier");
            G.Follow.enabled=true;G.GetComponent<PrototypeUI>().enabled=true;Camera.main.orthographicSize=PrototypeCameraFollow.GameplaySize;
        }
    }
}
