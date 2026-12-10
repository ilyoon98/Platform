using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ForestGunPrototype
{
    public sealed partial class PrototypeSmoke
    {
        IEnumerator CaptureSpore(string name,string checkId="SPORE-RENDER")
        {
            yield return new WaitForEndOfFrame();
            // Hidden Windows players can have an unpresented (black) swap chain. Render the
            // actual game cameras explicitly; this also captures the courier's offscreen rig.
            foreach(var camera in Camera.allCameras)
                if(camera.enabled&&camera.targetTexture!=null)
                    RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=camera.targetTexture});
            var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;var picture=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                RenderPipeline.SubmitRenderRequest(Camera.main,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});
                RenderTexture.active=rt;picture.ReadPixels(new Rect(0,0,1280,720),0,0);picture.Apply();
                File.WriteAllBytes(Path.Combine(Output,"stage00-"+name+".png"),picture.EncodeToPNG());
                int lit=0;foreach(var pixel in picture.GetPixels32())if(pixel.r>20||pixel.g>20||pixel.b>20)lit++;
                Check(lit>10000,checkId,name+" produces a nonempty game-camera image");
            }
            finally {RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);Destroy(picture);}
        }
        IEnumerator SporeChecks()
        {
            PrototypeSave.StorageDirectory=Path.Combine(Output,"Save");PrototypeSave.Data=new ProgressData();PrototypeSave.Settings=new PrototypeSettings();
            G.StartGame(true);yield return new WaitForSeconds(.3f);StillEnemies();
            foreach(var existing in FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None))Destroy(existing.gameObject);
            var p=G.Player;Place(-8);p.enabled=false;G.Follow.enabled=false;G.Follow.SetPreviewPosition(new Vector3(-3,1.4f,-10));
            var e=PrototypeEnemy.Create(EnemyKind.SporeShooter,new Vector2(1,.65f));e.Activated=true;
            yield return new WaitForSeconds(.25f);
            var v=e.GetComponentInChildren<PrototypeSporeVisual>();
            Check(v!=null,"SPORE-01","SporeShooter automatically uses the mushroom art");
            if(v==null)yield break;
            var approved=PrototypeSporeArt.Current;
            Check(approved.Find("walk").frames.Length==6&&approved.Find("attack").frames.Length==7,
                "SPORE-V03-CLIPS","Approved six-frame walk and seven-frame attack are loaded");
            Check(approved.Find("jump").frames.Length==4&&approved.Find("hit").frames.Length==6&&approved.Find("death").frames.Length==8,
                "SPORE-V03-REACTIONS","Matching V03 jump, hit and death clips are loaded");
            var collider=e.GetComponent<CapsuleCollider2D>();var rb=e.GetComponent<Rigidbody2D>();
            Check(collider.size==new Vector2(.95f,1.2f)&&collider.offset==Vector2.zero,"SPORE-02","Existing enemy hitbox is preserved");
            Check(v.ActionId=="walk"&&v.Facing==-1,"SPORE-03","Actual approach movement selects walk and faces the player");
            yield return CaptureSpore("spore-walk");
            Place(e.transform.position.x-3);yield return new WaitForSeconds(.12f);
            float idleDeadline=Time.time+3;
            while(v.ActionId!="idle"&&Time.time<idleDeadline)yield return null;
            Check(v.ActionId=="idle","SPORE-04","Stopping in firing range selects idle");yield return CaptureSpore("spore-idle");
            bool charge=false,released=false;float deadline=Time.time+3;
            while(Time.time<deadline)
            {
                if(v.ActionId=="attack"&&v.FrameIndex<3)charge=true;
                if(v.ActionId=="attack"&&v.FrameIndex==3)
                {
                    released=FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None).Length>0;
                    yield return CaptureSpore("spore-attack");break;
                }
                yield return null;
            }
            Check(charge&&released,"SPORE-05","Attack preparation leads to a separate projectile at release frame");
            bool neutralRecovery=false;float recoveryEnd=Time.time+.35f;
            while(Time.time<recoveryEnd)
            {
                if(v.ActionId=="attack"&&v.FrameIndex==6)neutralRecovery=true;
                yield return null;
            }
            Check(neutralRecovery&&!e.RecoveringAttack,"SPORE-V03-RECOVERY","Attack reaches its final neutral frame and completes existing recovery timing");
            Place(e.transform.position.x+3);yield return new WaitForSeconds(.08f);
            Check(v.Facing==1&&v.Muzzle.x>e.transform.position.x,"SPORE-06","Facing right mirrors art and muzzle together");
            string action=v.ActionId;int frame=v.FrameIndex;G.Pause();yield return new WaitForSecondsRealtime(.25f);
            Check(v.ActionId==action&&v.FrameIndex==frame,"SPORE-07","Pause freezes animation");G.Resume();
            e.TakeHit(1,Vector2.left,e.transform.position,false);yield return null;yield return null;
            Check(v.ActionId=="hit"&&e.IsAlive,"SPORE-08","Nonlethal damage plays hit without changing combat state");yield return CaptureSpore("spore-hit");
            yield return new WaitForSeconds(.1f);
            Check(v.ActionId=="hit"&&v.FrameIndex>=1&&v.FrameIndex<=3&&approved.Find("hit").frames[v.FrameIndex].bounds.min.y>0,
                "SPORE-HIT-HOP","Hit reaction visibly lifts above the fixed ground anchor");yield return CaptureSpore("spore-hit-hop");
            yield return new WaitForSeconds(PrototypeSporeVisual.HitDuration);
            rb.position+=Vector2.up*.5f;rb.linearVelocity=Vector2.up*3;Physics2D.SyncTransforms();yield return new WaitForSeconds(.08f);
            Check(v.ActionId=="jump","SPORE-09","Airborne physics selects jump art");yield return CaptureSpore("spore-jump");
            yield return new WaitForSeconds(.65f);
            int kills=G.Kills;e.TakeDamage(1000,Vector2.left);yield return null;
            Check(e!=null&&!e.IsAlive&&!collider.enabled&&!rb.simulated&&v.ActionId=="death","SPORE-10","Lethal hit disables combat immediately but keeps death presentation");
            e.TakeDamage(1000,Vector2.left);Check(G.Kills==kills+1,"SPORE-11","Repeated lethal damage does not duplicate kill rewards");
            yield return new WaitForSeconds(.45f);yield return CaptureSpore("spore-death");
            yield return new WaitForSeconds(.2f);
            Check(v.FrameIndex==7&&approved.Find("death").FrameAt(2,false)==7,"SPORE-V03-DEATH-HOLD","Death settles on the final cap pose without looping");
            G.Pause();yield return new WaitForSecondsRealtime(.25f);
            Check(e!=null&&v.FrameIndex==7,"SPORE-V03-DEATH-PAUSE","Pause holds the final death pose without removing the enemy");G.Resume();
            yield return CaptureSpore("spore-death-final");
            yield return new WaitForSeconds(.4f);Check(e==null,"SPORE-12","Enemy is removed after death animation");
            var other=PrototypeEnemy.Create(EnemyKind.BrambleRunner,new Vector2(0,.7f));
            Check(other.GetComponentInChildren<PrototypeSporeVisual>()==null,"SPORE-13","Other enemy types keep their original appearance");Destroy(other.gameObject);
            yield return SporeProjectileChecks();
            yield return MistChecks();
            yield return SporeRulesChecks();
            if(PrototypeCourierRigVisual.SDRequested)yield return SporeCaptureChecks();
        }
        IEnumerator SporeCaptureChecks()
        {
            G.RestartStage();yield return new WaitForSeconds(.3f);StillEnemies();
            foreach(var old in FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None))Destroy(old.gameObject);
            Place(-4);Keys();G.Follow.enabled=false;G.Follow.SetPreviewPosition(new Vector3(-2,1.4f,-10));Camera.main.orthographicSize=2.5f;
            var p=G.Player;var owner=PrototypeEnemy.Create(EnemyKind.SporeShooter,new Vector2(.5f,.65f));owner.enabled=false;
            yield return new WaitForSeconds(.2f);p.DebugSetHealth(1);Vector3 start=owner.transform.position;p.ApplyDamage(5,Vector2.left,owner);
            yield return new WaitForSecondsRealtime(.25f);var sequence=G.GetComponent<PrototypeSequenceArt>();
            Check(G.Mode==GameMode.Struggle&&G.Gauge.Value==50&&sequence.SporeCaptureActive,"SPORE-CAPTURE-START","Lethal mushroom damage starts the live field gauge and dedicated spore capture");
            Check(owner.transform.position.x<start.x-.3f,"SPORE-CAPTURE-APPROACH","Only the captor approaches during the frozen-world struggle");
            G.Pause();Vector3 paused=owner.transform.position;float gaugeClock=G.Gauge.TickElapsed;yield return new WaitForSecondsRealtime(.25f);
            Check(owner.transform.position==paused&&Mathf.Abs(G.Gauge.TickElapsed-gaugeClock)<.001f,"SPORE-CAPTURE-PAUSE","Pause freezes approach and preserves the partial gauge tick");G.Resume();
            yield return new WaitForSecondsRealtime(.35f);yield return CaptureSpore("capture-approach");
            for(int i=0;i<10&&G.Mode==GameMode.Struggle;i++){Keys(UnityEngine.InputSystem.Key.Space);yield return null;Keys();yield return null;}
            yield return null;Check(G.Mode==GameMode.Playing&&p.Health==5&&!sequence.SporeCaptureActive,"SPORE-CAPTURE-ESCAPE","Real struggle-key presses escape at five health and remove the capture cloud");
            p.ApplyDamage(5,Vector2.left,owner);Check(p.Health==5,"SPORE-CAPTURE-IMMUNITY","Escape retains ordinary damage immunity");
            Place(-4);owner.transform.position=new Vector2(.5f,.65f);owner.GetComponent<Rigidbody2D>().position=owner.transform.position;
            var wall=PrototypeArt.Block("Capture wall test",null,new Vector2(-1.5f,1),new Vector2(.3f,2),Color.gray,1,true);Physics2D.SyncTransforms();
            yield return new WaitForSeconds(.1f);p.DebugSetHealth(1);p.ApplyDamage(5,Vector2.left,owner);yield return new WaitForSecondsRealtime(.8f);
            Check(G.Mode==GameMode.Struggle&&sequence.SporeCaptureActive&&owner.transform.position.x>-.9f,"SPORE-CAPTURE-BLOCKED","A wall stops physical approach while ranged capture remains playable");
            G.Gauge.Advance(10);yield return null;yield return null;
            Check(G.Mode==GameMode.Defeat&&sequence.SporeFinishActive&&!sequence.SporeCaptureActive&&G.DefeatPage==-1,"SPORE-CAPTURE-FAIL","Gauge failure enters the mushroom-specific finish and clears field capture");
            yield return new WaitForSecondsRealtime(2);yield return new WaitForEndOfFrame();
            var picture=sequence.CaptureSporeComposition();File.WriteAllBytes(Path.Combine(Output,"stage00-spore-finish.png"),picture.EncodeToPNG());Destroy(picture);
            Check(G.Mode==GameMode.Defeat&&G.DefeatPage==-1,"SPORE-CAPTURE-HOLD","Finish keeps looping until the player advances it");
            Check(sequence.SporeDefeatIllustration!=null,"SPORE-DEFEAT-ART","Final overgrowth illustration is bundled as a runtime resource");
            G.AdvanceDefeat();Check(G.DefeatPage==0,"SPORE-CAPTURE-PAGE1","First advance opens the first composition");G.AdvanceDefeat();Check(G.DefeatPage==1,"SPORE-CAPTURE-PAGE2","Second advance opens the close composition");
            Check(sequence.ShowsSporeDefeatIllustration,"SPORE-DEFEAT-PAGE","Mushroom illustration pages display the final overgrowth artwork");
            var finalPicture=sequence.CaptureSporeComposition();File.WriteAllBytes(Path.Combine(Output,"stage00-spore-overgrowth.png"),finalPicture.EncodeToPNG());Destroy(finalPicture);
            yield return CaptureSpore("defeat-overgrowth-ui");
            G.AdvanceDefeat();yield return new WaitForSeconds(.3f);Check(G.Mode==GameMode.Playing&&!sequence.SporeCaptureActive,"SPORE-CAPTURE-RESTART","Last advance restores gameplay with no lingering capture");
            Destroy(wall);G.ReplayGallery("gallery.enemy.SporeShooter");yield return null;
            Check(G.ReplaySection==0&&sequence.SporeFinishActive,"SPORE-CAPTURE-GALLERY","Gallery selects mushroom struggle composition independently of a live captor");
            Check(!sequence.ShowsSporeDefeatIllustration,"SPORE-DEFEAT-GALLERY-STRUGGLE","Gallery capture preview never substitutes the defeat illustration");
            G.SelectReplay(1);G.FinishDefeat();Check(G.Mode==GameMode.Gallery,"SPORE-CAPTURE-GALLERY-EXIT","Gallery exit returns to the gallery rather than restarting the stage");
            G.RestartStage();yield return new WaitForSeconds(.3f);G.Follow.enabled=true;Camera.main.orthographicSize=PrototypeCameraFollow.GameplaySize;
        }
        IEnumerator SporeRulesChecks()
        {
            foreach(var enemy in FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None))Destroy(enemy.gameObject);
            foreach(var projectile in FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None))Destroy(projectile.gameObject);
            yield return null;Place(-4);G.Player.DebugSetHealth(100);G.Follow.SetPreviewPosition(new Vector3(-3,1.4f,-10));
            var e=PrototypeEnemy.Create(EnemyKind.SporeShooter,new Vector2(-1,.65f));var v=e.GetComponentInChildren<PrototypeSporeVisual>();
            float deadline=Time.time+2;while(!e.PreparingAttack&&Time.time<deadline)yield return null;
            Check(e.PreparingAttack,"SPORE-RULE-PREPARE","Visible, aware mushroom begins a readable attack preparation");
            e.TakeHit(1,Vector2.right,e.transform.position,false);Place(2);G.Follow.SetPreviewPosition(new Vector3(-3,1.4f,-10));yield return null;yield return null;
            Check(e.PreparingAttack&&v.ActionId=="attack"&&v.Facing==-1,"SPORE-RULE-HIT-WINDUP","Damage cannot conceal preparation or retarget the committed attack");
            yield return CaptureSpore("combat-locked-windup");
            deadline=Time.time+1;while(!e.RecoveringAttack&&Time.time<deadline)yield return null;
            Check(e.AttackId>0&&e.RecoveringAttack&&v.Facing==-1&&Mathf.Abs(e.GetComponent<Rigidbody2D>().linearVelocity.x)<.01f,"SPORE-RULE-RECOVERY","Release enters a stationary recovery facing the original target direction");
            e.TakeHit(1,Vector2.left,e.transform.position,false);yield return null;yield return null;
            Check(v.ActionId=="attack"&&v.FrameIndex>=3,"SPORE-RULE-HIT-RECOVERY","Hit flash does not interrupt release/recovery frames");yield return CaptureSpore("combat-locked-recovery");
            yield return new WaitForSeconds(.4f);Check(!e.RecoveringAttack&&v.Facing==1,"SPORE-RULE-RETARGET","The next action may face the player's new position");
            e.TakeDamage(1000,Vector2.right);yield return null;
            foreach(var projectile in FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None))Destroy(projectile.gameObject);
            Place(-4);G.Player.DebugSetHealth(100);G.Follow.SetPreviewPosition(new Vector3(100,1.4f,-10));
            var hidden=PrototypeEnemy.Create(EnemyKind.SporeShooter,new Vector2(-1,.65f));hidden.Activated=true;
            yield return new WaitForSeconds(1.1f);Check(hidden.AttackId==0&&!hidden.PreparingAttack,"SPORE-RULE-OFFSCREEN","Offscreen enemy starts no new attacks");
            G.Follow.SetPreviewPosition(new Vector3(-3,1.4f,-10));deadline=Time.time+1;while(!hidden.PreparingAttack&&Time.time<deadline)yield return null;
            G.Follow.SetPreviewPosition(new Vector3(100,1.4f,-10));yield return new WaitForSeconds(.6f);
            Check(hidden.AttackId>0,"SPORE-RULE-COMMITTED","Leaving the screen does not cancel an already prepared attack");hidden.TakeDamage(1000,Vector2.left);
            Place(-12);G.Follow.SetPreviewPosition(new Vector3(-3,1.4f,-10));
            var walker=PrototypeEnemy.Create(EnemyKind.SporeShooter,new Vector2(-1,.65f));walker.Activated=true;
            var wall=PrototypeArt.Block("Enemy obstacle test",null,new Vector2(-1.7f,1),new Vector2(.2f,2),Color.gray,1,true);Physics2D.SyncTransforms();yield return new WaitForSeconds(.15f);
            Check(Mathf.Abs(walker.GetComponent<Rigidbody2D>().linearVelocity.x)<.01f,"SPORE-RULE-WALL","Ground enemy stops at an obstacle instead of walking against it");
            Destroy(wall);yield return new WaitForSeconds(.15f);Check(walker.GetComponent<Rigidbody2D>().linearVelocity.x<-.5f,"SPORE-RULE-RESUME","Ground enemy resumes approach when the obstacle clears");walker.TakeDamage(1000,Vector2.right);
            var ledge=PrototypeArt.Block("Enemy ledge test",null,new Vector2(200,4),new Vector2(2,.4f),Color.gray,1,true);
            Place(210,4.8f);var edge=PrototypeEnemy.Create(EnemyKind.SporeShooter,new Vector2(200.5f,4.8f));edge.Activated=true;Physics2D.SyncTransforms();yield return new WaitForSeconds(.3f);
            Check(edge.transform.position.x<200.6f&&Mathf.Abs(edge.GetComponent<Rigidbody2D>().linearVelocity.x)<.01f,"SPORE-RULE-LEDGE","Ground enemy holds at a broken path without jumping or dropping");
            Destroy(edge.gameObject);Destroy(ledge);Place(-4);G.Player.enabled=true;G.Follow.enabled=true;
        }
        IEnumerator MistChecks()
        {
            foreach(var h in FindObjectsByType<PrototypeStageHazard>(FindObjectsSortMode.None))Destroy(h.gameObject);
            foreach(var b in FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None))Destroy(b.gameObject);
            Place(-4);G.Player.DebugSetHealth(100);G.Follow.SetPreviewPosition(new Vector3(-3,1.4f,-10));
            var owner=PrototypeEnemy.Create(EnemyKind.SporeShooter,new Vector2(-1,.65f));owner.Activated=true;
            float deadline=Time.time+9;PrototypeStageHazard emitted=null;
            while(Time.time<deadline&&emitted==null)
            {
                foreach(var h in FindObjectsByType<PrototypeStageHazard>(FindObjectsSortMode.None))if(h.Owner==owner)emitted=h;
                yield return null;
            }
            Check(emitted!=null&&emitted.Kind==StageHazardKind.Mist,"MIST-01","Actual repeated shooting emits the owner-linked pixel mist");
            owner.enabled=false;
            if(emitted!=null)
            {
                var actualZone=emitted.GetComponent<BoxCollider2D>();var body=owner.GetComponent<Collider2D>();
                Check(Mathf.Abs(emitted.transform.position.x-owner.transform.position.x)<.03f&&Mathf.Abs(emitted.transform.position.y-actualZone.size.y*.5f-body.bounds.min.y)<.03f,"MIST-13","Actual attack centers mist under the monster with its lower edge at the feet");
                yield return new WaitForSeconds(.4f);G.Follow.SetPreviewPosition(new Vector3(owner.transform.position.x-2,1.4f,-10));
                yield return CaptureSpore("mist-underfoot");
            }
            foreach(var b in FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None))Destroy(b.gameObject);
            if(emitted!=null)Destroy(emitted.gameObject);
            Place(-6);G.Player.DebugSetHealth(100);
            var hazard=PrototypeStageHazard.Create(new Vector2(-3,.65f),StageHazardKind.Mist,owner);
            var visual=hazard.GetComponentInChildren<PrototypeSporeMistVisual>();var zone=hazard.GetComponent<BoxCollider2D>();
            Check(visual!=null&&!zone.enabled,"MIST-02","Anticipation starts with pixel art and no active damage collider");
            if(visual==null)yield break;
            Check(zone.size==new Vector2(2,1.1f)&&!hazard.GetComponentInChildren<SpriteRenderer>().enabled,"MIST-03","Original damage envelope preserved and placeholder block hidden");
            hazard.enabled=false;G.Follow.SetPreviewPosition(new Vector3(-3,1.4f,-10));yield return CaptureSpore("mist-anticipation");hazard.enabled=true;
            yield return new WaitForSeconds(.42f);
            Check(zone.enabled&&visual.FrameIndex>=3&&visual.FrameIndex<=5,"MIST-04","Burst opens damage and enters the three-frame persistent loop");
            yield return CaptureSpore("mist-loop");
            int frame=visual.FrameIndex;G.Pause();yield return new WaitForSecondsRealtime(.2f);
            Check(visual.FrameIndex==frame,"MIST-05","Pause freezes the area effect");G.Resume();
            // Use real collider extents to test the outer boundary independently of artwork.
            float outside=zone.bounds.min.x-G.Player.GetComponent<Collider2D>().bounds.extents.x-.1f;
            Place(outside);float health=G.Player.Health;yield return new WaitForSeconds(.6f);
            Check(G.Player.Health==health,"MIST-06","Player outside the fixed envelope receives no mist damage");
            Place(-3);G.Player.DebugSetHealth(100);yield return new WaitForSeconds(.65f);
            Check(G.Player.Health<100&&G.Mode==GameMode.Playing,"MIST-07","Player inside the visible cloud receives periodic damage");
            var independent=PrototypeStageHazard.Create(new Vector2(5,.65f),StageHazardKind.Mist);
            owner.TakeDamage(1000,Vector2.right);
            Check(!zone.enabled&&!hazard.gameObject.activeSelf&&visual.Dissolving,"MIST-08","Owner death removes damage immediately and begins harmless dissipation");
            health=G.Player.Health;yield return null;
            Check(G.Player.Health==health,"MIST-09","No same-frame damage survives owner death");
            yield return CaptureSpore("mist-dissipation");
            yield return new WaitForSeconds(.3f);
            Check(visual==null&&hazard==null&&independent!=null,"MIST-10","Residual frames clean up while independent mist remains");Destroy(independent.gameObject);
            var area=new GameObject("Mist cleanup test area");
            var nestedOwner=PrototypeEnemy.Create(EnemyKind.SporeShooter,new Vector2(12,.65f));nestedOwner.enabled=false;nestedOwner.transform.SetParent(area.transform,true);
            var nested=PrototypeStageHazard.Create(new Vector2(10,.65f),StageHazardKind.Mist,nestedOwner);
            var residual=nested.GetComponentInChildren<PrototypeSporeMistVisual>();nestedOwner.TakeDamage(1000,Vector2.left);
            Check(residual.transform.parent==area.transform,"MIST-11","Dissipation retains area ownership for unload cleanup");
            Destroy(area);yield return null;
            Check(residual==null&&nested==null,"MIST-12","Area removal leaves no detached pixel mist");
        }
    }
}
