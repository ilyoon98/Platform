using System.Collections;
using UnityEngine;

namespace ForestGunPrototype
{
    public sealed partial class PrototypeSmoke
    {
        PrototypeSporeProjectileVisual SporeImpact()
        {
            foreach(var v in FindObjectsByType<PrototypeSporeProjectileVisual>(FindObjectsSortMode.None))if(v.IsImpact)return v;
            return null;
        }
        IEnumerator SporeProjectileChecks()
        {
            G.RestartStage();yield return new WaitForSeconds(.3f);StillEnemies();
            foreach(var e in FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None))Destroy(e.gameObject);
            Place(-8);G.Player.enabled=false;G.Player.DebugSetHealth(100);G.Follow.enabled=false;G.Follow.SetPreviewPosition(new Vector3(-3,1.4f,-10));
            var owner=PrototypeEnemy.Create(EnemyKind.SporeShooter,new Vector2(-4,.65f));owner.enabled=false;owner.GetComponent<Rigidbody2D>().simulated=false;
            var wall=PrototypeArt.Block("Spore impact test wall",null,new Vector2(0,2),new Vector2(.2f,1),Color.gray,1,true);
            Physics2D.SyncTransforms();
            var shot=PrototypeProjectile.Create(new Vector2(-1,2),Vector2.right,2,1,false,Color.white,0,owner,6);
            var visual=shot.GetComponent<PrototypeSporeProjectileVisual>();
            Check(visual!=null&&!visual.IsImpact&&!shot.GetComponent<SpriteRenderer>().enabled,"SPORE-FX-FLIGHT","Mushroom projectile uses animated flight art without the old sprite");
            yield return new WaitForSeconds(.12f);
            Check(visual!=null&&visual.FrameIndex>0,"SPORE-FX-LOOP","Flight advances through its frames");yield return CaptureSpore("spore-projectile");
            int frame=visual.FrameIndex;Vector3 position=shot.transform.position;
            G.Pause();yield return new WaitForSecondsRealtime(.18f);
            Check(shot.transform.position==position&&visual.FrameIndex==frame,"SPORE-FX-PAUSE","Pause freezes flight movement and animation together");G.Resume();
            float deadline=Time.time+1;while(shot!=null&&Time.time<deadline)yield return null;
            var impact=SporeImpact();Check(shot==null&&impact!=null,"SPORE-FX-WALL","Solid wall collision replaces the projectile with a spore impact");
            if(impact!=null)
            {
                yield return CaptureSpore("spore-impact");frame=impact.FrameIndex;G.Pause();yield return new WaitForSecondsRealtime(.18f);
                Check(impact!=null&&impact.FrameIndex==frame,"SPORE-FX-IMPACT-PAUSE","Pause freezes the one-shot impact");G.Resume();
                yield return new WaitForSeconds(.35f);Check(impact==null,"SPORE-FX-CLEANUP","Impact disappears after its 310ms one-shot");
            }
            Destroy(wall);yield return new WaitForSeconds(.5f);G.Player.DebugSetHealth(100);
            shot=PrototypeProjectile.Create((Vector2)G.Player.transform.position+Vector2.right,Vector2.left,6,1,false,Color.white,0,owner,4);
            yield return new WaitForSeconds(.18f);
            Check(shot==null&&G.Player.Health==99&&SporeImpact()!=null,"SPORE-FX-PLAYER","Player contact keeps damage and plays the separate impact");
            yield return new WaitForSeconds(.35f);
            shot=PrototypeProjectile.Create(new Vector2(4,3),Vector2.right,10,1,false,Color.white,0,owner,.05f);
            yield return new WaitForSeconds(.05f);
            Check(shot==null&&SporeImpact()==null,"SPORE-FX-RANGE","Range expiry removes flight without a false impact");
            shot=PrototypeProjectile.Create(new Vector2(4,3),Vector2.right,1,1,false,Color.white,0,owner,10);owner.TakeDamage(1000,Vector2.left);yield return null;
            Check(shot==null&&SporeImpact()==null,"SPORE-FX-OWNER","Owner death cancels flight without impact or lingering art");
            var ordinary=PrototypeProjectile.Create(new Vector2(4,3),Vector2.right,1,1,true,Color.white);
            Check(ordinary.GetComponent<PrototypeSporeProjectileVisual>()==null,"SPORE-FX-OTHER","Player bullets retain their original visuals");Destroy(ordinary.gameObject);
            PrototypeSporeProjectileVisual.Impact(new Vector2(0,2));G.RestartStage();yield return null;
            Check(SporeImpact()==null,"SPORE-FX-RESTART","Stage restart removes detached impact visuals");
            StillEnemies();foreach(var e in FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None))Destroy(e.gameObject);
            G.Player.enabled=false;G.Follow.enabled=false;
        }
    }
}
