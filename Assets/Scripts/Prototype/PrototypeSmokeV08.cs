using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestGunPrototype
{
    public sealed partial class PrototypeSmoke
    {
        IEnumerator V08Checks()
        {
            var p=G.Player;var v=p.GetComponent<PrototypeCourierVisual>();var rig=v.Rig;
            Check(rig!=null,"V08-01","Pilot resource and separate part renderer load");if(rig==null)yield break;
            Keys();Place(-5);G.Follow.enabled=false;Camera.main.orthographicSize=2.3f;G.Follow.SetPreviewPosition(new Vector3(-5,1.6f,-10));G.GetComponent<PrototypeUI>().enabled=false;
            yield return new WaitForSeconds(.6f);
            for(int slot=0;slot<4;slot++)
            {
                p.Equip(slot);bool good=true;
                for(int deg=-90;deg<=270;deg+=5)
                {
                    Vector2 origin=Camera.main.WorldToScreenPoint(p.transform.position+new Vector3(0,.18f,0));float a=deg*Mathf.Deg2Rad;
                    Pointer(origin+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*220);yield return null;yield return new WaitForEndOfFrame();
                    good&=rig.Visible&&rig.MaxJointError<.001f;
                }
                Check(good,"V08-AIM-"+slot,"Full aim circle retains both arm lengths and renders all quadrants");
                Vector2 center=Camera.main.WorldToScreenPoint(p.transform.position+new Vector3(0,.18f,0));Pointer(center+new Vector2(220,0));yield return new WaitForSeconds(.1f);yield return Capture("v08-"+slot+"-idle");
                Pointer(center+new Vector2(-150,150));yield return new WaitForSeconds(.1f);yield return Capture("v08-"+slot+"-left-up");
            }
            p.Equip(0);Pointer(new Vector2(950,380));Keys(Key.D,Key.LeftShift);yield return new WaitForSeconds(.18f);
            Check(rig.Visible&&rig.PoseId=="run","V08-RUN","Running uses the armless full-body pilot pose");yield return Capture("v08-run");Keys();Place(-5);yield return new WaitForSeconds(.2f);
            Keys(Key.Space);yield return new WaitForSeconds(.14f);Keys();Check(rig.Visible&&rig.PoseId=="jump","V08-JUMP","Airborne aiming uses jump shoulders and separate arms");yield return Capture("v08-jump");
            yield return new WaitForSeconds(.8f);Place(-5);Keys(Key.S);yield return new WaitForSeconds(.2f);
            Check(!rig.Visible&&v.ActionId=="crouch","V08-FALLBACK","Unsupported crouch preserves V06 animation");Keys();yield return new WaitForSeconds(.2f);
            p.Equip(4);yield return new WaitForSeconds(.1f);Check(!rig.Visible,"V08-MELEE","Melee restores V06 full-body art");
            G.GetComponent<PrototypeUI>().enabled=true;G.Follow.enabled=true;Camera.main.orthographicSize=PrototypeCameraFollow.GameplaySize;p.Equip(0);yield return new WaitForSeconds(.2f);yield return Capture("v08-game-scale");
            G.RestartStage();yield return new WaitForSeconds(.4f);StillEnemies();G.Player.UnlockWeapon(0,1);G.Player.Equip(0);yield return new WaitForSeconds(.2f);
            Check((Camera.main.cullingMask&(1<<30))==0&&G.Player.GetComponent<PrototypeCourierVisual>().Rig.Visible,"V08-RESTART","Restart retains composite-only rendering without duplicate parts");
        }
    }
}
