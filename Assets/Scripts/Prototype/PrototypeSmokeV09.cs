using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestGunPrototype
{
    public sealed partial class PrototypeSmoke
    {
        IEnumerator V09Checks()
        {
            var p=G.Player;var v=p.GetComponent<PrototypeCourierVisual>();var rig=v.Rig;
            Keys();Place(-5);StillEnemies();p.Equip(0);p.Magazines[0]=10;
            G.Follow.enabled=true;Camera.main.orthographicSize=2.3f;G.GetComponent<PrototypeUI>().enabled=false;
            Pointer(new Vector2(950,380));yield return new WaitForSeconds(.2f);
            Check(rig!=null&&rig.BodyFrameCount==18,"V09-IMPORT","All 18 delivered body sprites are loaded");
            if(rig==null)yield break;
            var frames=new HashSet<int>();float until=Time.time+.8f;bool stable=true;
            while(Time.time<until){yield return new WaitForEndOfFrame();frames.Add(rig.BodyFrameIndex);stable&=rig.Visible&&rig.RegistrationOrigin==new Vector2(288,539);}
            Check(frames.Count==4&&stable,"V09-IDLE","Armed idle plays all four frames with a common origin");yield return Capture("v09-idle");
            frames.Clear();Keys(Key.D,Key.LeftShift);until=Time.time+.85f;stable=true;
            while(Time.time<until){yield return new WaitForEndOfFrame();if(rig.PoseId=="run"){frames.Add(rig.BodyFrameIndex);stable&=rig.RegistrationOrigin==new Vector2(288,483)&&rig.MaxJointError<.001f;}}
            Check(frames.Count==8&&stable,"V09-RUN","Armed running plays all eight frames with attached rigid arms");yield return Capture("v09-run");Keys();Place(-5);yield return new WaitForSeconds(.2f);
            frames.Clear();Keys(Key.Space);until=Time.time+1.4f;bool released=false;
            while(Time.time<until)
            {
                yield return new WaitForEndOfFrame();
                if(rig.PoseId=="jump")
                {
                    bool first=frames.Add(rig.BodyFrameIndex);
                    if(rig.BodyFrameIndex>=1&&!released){Keys();released=true;}
                    if(first&&(rig.BodyFrameIndex==3||rig.BodyFrameIndex==5))yield return Capture("v09-jump-"+rig.BodyFrameIndex);
                }
            }
            Keys();Check(frames.Count==6,"V09-JUMP","Takeoff, rise, apex, fall and landing use all six frames; seen="+string.Join(",",frames));
            // Render every delivered frame with the actual game rig at a fixed world location.
            Place(-5);yield return new WaitForSeconds(.2f);G.Pause();v.enabled=false;G.Follow.enabled=false;G.Follow.SetPreviewPosition(new Vector3(-5,1.6f,-10));
            bool all=true;
            foreach(string action in new[]{"idle","run","jump"})
            {
                int count=action=="idle"?4:action=="run"?8:6;
                for(int i=0;i<count;i++)
                {
                    float elapsed=action=="jump"?(i==0?0:i==1?.05f:.15f):(i+.1f)/(action=="idle"?6:12);
                    float speed=action=="jump"?(i<=2?6:i==3?0:-6):0;
                    all&=rig.Show(action,3,new Vector2(.7071f,.7071f),true,elapsed,action=="jump"&&i==5,speed)&&rig.BodyFrameIndex==i&&rig.MaxJointError<.001f;
                    yield return Capture("v09-frame-"+action+"-"+(i+1));
                }
            }
            Check(all,"V09-FRAMES","All 18 game-rendered frames use their own shoulder coordinates");
            v.enabled=true;G.Resume();G.Follow.enabled=true;Camera.main.orthographicSize=PrototypeCameraFollow.GameplaySize;G.GetComponent<PrototypeUI>().enabled=true;
            yield return new WaitForSeconds(.2f);yield return Capture("v09-game-scale");
            yield return V09WeaponChecks();
            yield return V09ScaleChecks();
        }
        IEnumerator V09ScaleChecks()
        {
            var p=G.Player;Keys();Place(-5);p.Equip(1);p.Magazines[1]=6;yield return new WaitForSeconds(.3f);
            var camera=Camera.main;camera.orthographicSize=PrototypeCameraFollow.GameplaySize;G.Follow.enabled=true;Pointer(new Vector2(900,420));
            yield return new WaitForSeconds(.4f);
            float unitPixels=(camera.WorldToScreenPoint(p.transform.position+Vector3.up)-camera.WorldToScreenPoint(p.transform.position)).y;
            Check(Mathf.Abs(unitPixels-camera.pixelHeight/6f)<.1f,"V09-SCALE-2X","World sprites, held guns and pickups project at twice the previous pixel size");
            Check(!G.Follow.Visible(camera.transform.position+Vector3.right*6),"V09-CAMERA-VISIBLE","Enemy visibility uses the enlarged view's actual horizontal bounds");
            yield return Capture("v09-scale-standing");
            Keys(Key.D,Key.LeftShift);yield return new WaitForSeconds(.18f);yield return Capture("v09-scale-running");Keys();Place(-5);yield return new WaitForSeconds(.2f);
            // Same location, same camera and same gun: compare idle with the first run frame.
            G.GetComponent<PrototypeUI>().enabled=false;G.Pause();var v=p.GetComponent<PrototypeCourierVisual>();v.enabled=false;G.Follow.enabled=false;G.Follow.SetPreviewPosition(new Vector3(-5,1.5f,-10));
            v.Rig.Show("idle",1,Vector2.right,true,0,true,0);yield return Capture("v09-scale-idle-compare");
            v.Rig.Show("run",1,Vector2.right,true,0,true,0);yield return Capture("v09-scale-run-compare");
            v.enabled=true;G.Resume();G.Follow.enabled=true;G.GetComponent<PrototypeUI>().enabled=true;
        }
        IEnumerator V09WeaponChecks()
        {
            var p=G.Player;var visual=p.GetComponent<PrototypeCourierVisual>();var rig=visual.Rig;
            G.Follow.enabled=false;Camera.main.orthographicSize=2.3f;G.GetComponent<PrototypeUI>().enabled=false;
            for(int slot=0;slot<4;slot++)for(int side=0;side<2;side++)
            {
                Keys();Place(-5);p.Equip(slot);p.Magazines[slot]=10;p.Ammunition[slot]=40;yield return new WaitForSeconds(1.3f);
                Vector2 center=Camera.main.WorldToScreenPoint(p.transform.position+new Vector3(0,.18f,0));
                Pointer(center+new Vector2(side==0?230:-230,70));yield return new WaitForSeconds(.05f);
                if(side==1){Keys(Key.Space);yield return new WaitForSeconds(.13f);Keys();}
                foreach(var tracer in FindObjectsByType<PrototypeTracer>(FindObjectsSortMode.None))Destroy(tracer.gameObject);
                yield return null;
                int before=p.Magazines[slot];p.TryShoot();Vector2 expected=rig.Muzzle;
                var tracers=FindObjectsByType<PrototypeTracer>(FindObjectsSortMode.None);bool starts=tracers.Length>0;
                foreach(var tracer in tracers)
                {Vector2 start=tracer.transform.position-tracer.transform.right*tracer.transform.localScale.x*.5f;starts&=Vector2.Distance(start,expected)<.002f;}
                Check(before-p.Magazines[slot]==1&&starts&&rig.Visible,"V09-MUZZLE-"+slot+"-"+side,"Actual shots start at transformed barrel tip while standing/jumping and facing right/left");
                yield return Capture("v09-shot-"+slot+"-"+side);
                bool follows=true;int alive=0;
                foreach(var tracer in tracers)if(tracer!=null)
                {alive++;Vector2 start=tracer.transform.position-tracer.transform.right*tracer.transform.localScale.x*.5f;follows&=Vector2.Distance(start,rig.Muzzle)<.002f;}
                Check(alive>0&&follows,"V09-TRAIL-"+slot+"-"+side,"Visible tracer stays attached after the character moves");
            }
            Keys();Place(-5);yield return new WaitForSeconds(.2f);
            var wall=PrototypeArt.Block("Muzzle guard wall",null,new Vector2(-4.6f,1),new Vector2(.1f,2),Color.gray,0,true);
            var behind=PrototypeEnemy.Create(EnemyKind.BrambleRunner,new Vector2(-3,.7f));behind.enabled=false;Physics2D.SyncTransforms();
            PrototypeCombat.Hitscan(new Vector2(-5,.5f),new Vector2(-4.3f,.5f),Vector2.right,10,10,0,Color.white);
            Check(behind.HealthNormalized==1,"V09-MUZZLE-WALL","A wall between character and enlarged gun muzzle still blocks damage");
            Destroy(wall);Destroy(behind.gameObject);G.Follow.enabled=true;Camera.main.orthographicSize=PrototypeCameraFollow.GameplaySize;G.GetComponent<PrototypeUI>().enabled=true;
        }
    }
}
