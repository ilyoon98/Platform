using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestGunPrototype
{
    public sealed partial class PrototypeSmoke
    {
        // Secondary motion is presentation only: it must react to real input and never move gameplay origins.
        IEnumerator MotionChecks()
        {
            var p=G.Player;var v=p.GetComponent<PrototypeCourierVisual>();var collider=p.GetComponent<CapsuleCollider2D>();
            Keys();StillEnemies();Place(-5);p.Equip(0);p.Magazines[0]=10;Pointer(new Vector2(950,390));yield return new WaitForSeconds(.3f);
            Keys(Key.Space);yield return new WaitForSeconds(.1f);Keys();
            float stretch=0,squash=0,until=Time.time+1.4f;bool captured=false;
            while(Time.time<until)
            {
                yield return null;stretch=Mathf.Max(stretch,v.Motion.stretch.y);squash=Mathf.Min(squash,v.Motion.stretch.y);
                if(!captured&&v.Motion.stretch.y< -.05f){captured=true;yield return Capture("motion-01-land");}
            }
            Check(stretch>.05f&&squash< -.04f&&Mathf.Abs(v.Motion.stretch.y)<.01f&&collider.size==new Vector2(.65f,1.45f),"MOTION-01","Jump stretches, landing squashes and the pose settles; capsule unchanged (stretch="+stretch.ToString("F3")+", squash="+squash.ToString("F3")+")");
            Keys(Key.D);yield return new WaitForSeconds(.3f);float walkStride=v.Stride;Keys(Key.D,Key.LeftShift);yield return null;yield return null;
            bool kept=v.Stride>=walkStride&&walkStride>.1f;yield return new WaitForSeconds(.35f);
            Check(kept&&v.ActionId=="run"&&v.Motion.lean< -2,"MOTION-02","Running leans forward and walk-to-run keeps the stride phase (lean="+v.Motion.lean.ToString("F2")+")");yield return Capture("motion-02-run-lean");
            Keys();yield return new WaitForSeconds(.7f);Check(Mathf.Abs(v.Motion.lean)<.5f,"MOTION-03","Lean settles after stopping");
            Place(-5);yield return new WaitForSeconds(.3f);
            p.TryShoot();var neutral=v.Motion;yield return null;var kicked=v.Motion;yield return Capture("motion-03-recoil");
            Check(neutral.recoil==0&&neutral.lean==0&&neutral.stretch==Vector2.zero&&kicked.recoil>.02f&&kicked.raise>3,"MOTION-04","Shot origin resolves from the neutral pose; recoil starts on the next drawn frame");
            yield return new WaitForSeconds(.7f);Check(Mathf.Abs(v.Motion.recoil)<.004f&&Mathf.Abs(v.Motion.raise)<.5f,"MOTION-05","Recoil returns to rest");
            float before=p.Health;p.ApplyDamage(5,Vector2.right,null);yield return null;
            Check(p.Health<before&&v.Motion.lean< -3,"MOTION-06","Damage flinches the courier toward the knockback (lean="+v.Motion.lean.ToString("F2")+")");yield return Capture("motion-04-hurt");
            p.DebugSetHealth(100);Place(-5);yield return new WaitForSeconds(.3f);
            var e=PrototypeEnemy.Create(EnemyKind.BrambleRunner,new Vector2(-1.5f,.9f));Physics2D.SyncTransforms();yield return new WaitForSeconds(.3f);
            var body=e.transform.Find("Visual/Body");e.TakeHit(1,Vector2.right,e.transform.position,false);yield return null;
            Check(body!=null&&body.parent.localScale.y<.93f&&e.GetComponent<CapsuleCollider2D>().offset==Vector2.zero,"MOTION-07","Enemy hit squashes the child visual while the collider stays on the root");yield return Capture("motion-05-enemy-hit");
            Destroy(e.gameObject);yield return null;
        }
    }
}
