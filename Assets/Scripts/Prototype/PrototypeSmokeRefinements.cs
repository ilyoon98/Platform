using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
namespace ForestGunPrototype
{
    public sealed partial class PrototypeSmoke
    {
        IEnumerator Refinements()
        {
            PrototypeSave.Data=new ProgressData();G.StartGame(true);yield return new WaitForSecondsRealtime(.3f);StillEnemies();
            var p=G.Player;p.enabled=false;p.UnlockWeapon(0,3);p.Equip(4);
            int revision=PrototypeSave.Data.revisions[0],safe=PrototypeSave.Data.safeReserve[0],collected=PrototypeSave.Data.acquiredModels.Count;
            p.Ammunition[0]=p.Definitions[0].maxAmmo-3;
            var lower=PrototypePickup.CreateWeapon(new Vector2(-5,.7f),0,Color.white,2);int offered=lower.Amount;lower.Collect(p);
            Check(lower.gameObject.activeSelf&&!lower.Weapon&&lower.Amount==offered-3&&p.Ammunition[0]==p.Definitions[0].maxAmmo,"INT-05c","Lower model becomes an ammo pickup with exact surplus after partial collection");
            Check(PrototypeSave.Data.models[0]==3&&PrototypeSave.Data.acquiredModels.Count==collected+1&&PrototypeSave.Data.revisions[0]==revision&&PrototypeSave.Data.safeReserve[0]==safe&&p.Melee,"WPN-15b","Lower collection retains equipped weapon, best model and acquisition safety snapshot");
            lower.Collect(p);Check(lower.Amount==offered-3&&lower.gameObject.activeSelf&&PrototypeSave.Data.acquiredModels.Count==collected+1,"INT-05d","Repeated full collection consumes nothing and does not duplicate model registration");
            p.Ammunition[0]=0;lower.Collect(p);Check(!lower.gameObject.activeSelf&&p.Ammunition[0]==offered-3,"INT-05e","Remaining rounds can be collected later exactly once");lower.Collect(p);Check(p.Ammunition[0]==offered-3,"INT-03b","A consumed pickup cannot grant ammo twice in the same frame");
            p.UnlockWeapon(2,3);p.Equip(4);p.Ammunition[2]=p.Definitions[2].maxAmmo;
            var full=PrototypePickup.CreateWeapon(new Vector2(-4,.7f),2,Color.white,2);offered=full.Amount;full.Collect(p);
            Check(!full.Weapon&&full.Amount==offered&&full.gameObject.activeSelf&&PrototypeSave.Data.acquiredModels.Contains(PrototypeCatalog.ModelId(2,2)),"INT-05f","Full reserve still registers new lower model and retains every supply round");
            var revisit=PrototypePickup.CreateWeapon(new Vector2(-3,.7f),2,Color.white,2);Check(!revisit.Weapon&&revisit.Amount==offered,"AREA-03b","Recreated collected model uses the same ordinary supply quantity");
            p.enabled=true;Place(8);Keys(Key.S);yield return new WaitForSecondsRealtime(.15f);Place(10);yield return new WaitForSecondsRealtime(.12f);Keys();
            var attacker=PrototypeEnemy.Create(EnemyKind.BrambleRunner,new Vector2(15,.7f));attacker.enabled=false;Vector2 attackerPosition=attacker.transform.position;
            p.DebugSetHealth(1);p.ApplyDamage(2,Vector2.left,attacker);Check(G.Mode==GameMode.Landing&&G.Gauge.Value==50,"STR-11a","Lethal hit under real low ceiling enters preparation without gauge loss");
            yield return new WaitForSecondsRealtime(.12f);Vector2 preparationPosition=p.transform.position;G.Pause();yield return new WaitForSecondsRealtime(.25f);
            Check((Vector2)p.transform.position==preparationPosition&&G.Gauge.Value==50,"STR-11b","Pause freezes safe-space correction and its unopened gauge");G.Resume();yield return new WaitForSecondsRealtime(.85f);
            Check(G.Mode==GameMode.Struggle&&PrototypeStrugglePlacement.HasRoom(p.transform.position)&&!p.Crouched&&p.transform.Find("Courier Visual").localScale.y>.9f&&Mathf.Abs(p.transform.position.x-10)<=4.5f&&G.Gauge.Value==50,"STR-11c","Correction reaches nearby standing space and restores visible pose before gauge countdown begins");
            Check(G.Captor==attacker&&Vector2.Distance(attacker.transform.position,attackerPosition)<.1f,"STR-16b","Correction preserves attack owner without moving the captor across the field");yield return Capture("14-struggle-clearance");
            for(int i=0;i<5;i++)G.Gauge.Press();yield return null;Destroy(attacker.gameObject);p.DebugSetHealth(100);
            // A closed door blocks the nearer exit; two closed doors must never cause a teleport.
            Place(8);Keys(Key.S);yield return new WaitForSecondsRealtime(.12f);Place(10);yield return new WaitForSecondsRealtime(.12f);Keys();
            var door=PrototypeArt.Block("Test closed door",null,new Vector2(8.35f,1.7f),new Vector2(.2f,3.4f),Color.gray,1,true);Physics2D.SyncTransforms();
            G.BeginStruggle(null);yield return new WaitForSecondsRealtime(.9f);
            Check(G.Mode==GameMode.Struggle&&p.transform.position.x>11.8f&&PrototypeStrugglePlacement.HasRoom(p.transform.position),"STR-11d","Closed near door forces correction toward reachable opposite opening");
            for(int i=0;i<5;i++)G.Gauge.Press();yield return null;p.DebugSetHealth(100);Keys(Key.S);yield return new WaitForSecondsRealtime(.12f);Place(10);yield return new WaitForSecondsRealtime(.12f);Keys();
            var otherDoor=PrototypeArt.Block("Test other closed door",null,new Vector2(11.65f,1.7f),new Vector2(.2f,3.4f),Color.gray,1,true);Physics2D.SyncTransforms();Vector2 sealedPosition=p.transform.position;
            Check(!PrototypeStrugglePlacement.TryFind(p,out _),"STR-11e","Placement rejects open endpoints behind closed doors");G.BeginStruggle(null);yield return null;
            Check(G.Mode==GameMode.Struggle&&Vector2.Distance(p.transform.position,sealedPosition)<.02f&&p.Crouched&&G.Gauge.Value==50,"STR-11f","Sealed malformed space retains crouched pose without wall teleport or deadlock");
            for(int i=0;i<5;i++)G.Gauge.Press();yield return null;door.SetActive(false);otherDoor.SetActive(false);Destroy(door);Destroy(otherDoor);p.DebugSetHealth(100);
            Place(-5,4);yield return new WaitForSecondsRealtime(.05f);G.BeginStruggle(null);Check(G.Mode==GameMode.Landing,"STR-10a","Airborne capture waits for landing");
            yield return new WaitForSecondsRealtime(.6f);Check(G.Mode==GameMode.Struggle&&p.transform.position.y<.85f&&G.Gauge.Value==50,"STR-10b","Airborne capture lands on floor before starting gauge");
            for(int i=0;i<5;i++)G.Gauge.Press();yield return null;p.DebugSetHealth(100);
            var roof=PrototypeArt.Block("Bullet-pass test roof",null,new Vector2(-5,2),new Vector2(3,.12f),Color.gray,1,true);roof.AddComponent<PrototypeBulletPass>();Physics2D.SyncTransforms();Place(-5,4);yield return new WaitForSecondsRealtime(.05f);G.BeginStruggle(null);yield return new WaitForSecondsRealtime(.4f);
            Check(G.Mode==GameMode.Struggle&&p.transform.position.y>2.7f&&p.transform.position.y<2.9f&&G.Gauge.Value==50,"STR-10f/LIFT-06","Airborne capture lands on bullet-pass cage roof instead of passing the body through it");
            for(int i=0;i<5;i++)G.Gauge.Press();yield return null;roof.SetActive(false);Destroy(roof);p.DebugSetHealth(100);
            var mist=PrototypeStageHazard.Create(new Vector2(-5,.55f),StageHazardKind.Mist);Place(-5,4);yield return new WaitForSecondsRealtime(.05f);G.BeginStruggle(null);yield return new WaitForSecondsRealtime(.6f);
            Check(G.Mode==GameMode.Struggle&&G.DefeatId=="gallery.enemy.BrambleRunner","STR-10c","Landing through ordinary mist does not invent an instant thorn death");
            for(int i=0;i<5;i++)G.Gauge.Press();yield return null;mist.gameObject.SetActive(false);Destroy(mist.gameObject);p.DebugSetHealth(100);
            var spikes=PrototypeHazard.CreateSpikes(new Vector2(-5,.16f),new Vector2(2,.28f),999);Place(-5,4);yield return new WaitForSecondsRealtime(.05f);G.BeginStruggle(null);yield return new WaitForSecondsRealtime(.6f);
            Check(G.Mode==GameMode.Defeat&&G.DefeatId=="gallery.trap.thorns","STR-10d","Landing into instant thorns bypasses struggle");spikes.gameObject.SetActive(false);Destroy(spikes.gameObject);G.SetMode(GameMode.Playing);p.DebugSetHealth(100);
            yield return Transfer("field.east",new Vector2(128,3));G.BeginStruggle(null);yield return new WaitForSecondsRealtime(1.6f);
            Check(G.Mode==GameMode.Defeat&&G.DefeatId=="gallery.trap.fall","STR-10e","Capture above authored abyss reaches fall defeat without a gauge");G.SetMode(GameMode.Playing);G.Player.DebugSetHealth(100);
            yield return Transfer("test",new Vector2(-5,.73f));p=G.Player;p.enabled=false;var body=p.GetComponent<Rigidbody2D>();float gravity=body.gravityScale;body.gravityScale=0;
            var smallFloor=PrototypeArt.Block("Gap test floor",null,new Vector2(100,2.2f),new Vector2(1,.4f),Color.gray,1,true);Physics2D.SyncTransforms();
            Check(!PrototypeStrugglePlacement.CanSlide(p,new Vector2(100.2f,3.12f),new Vector2(100.35f,3.12f)),"STR-11g","Correction rejects a step with unsupported feet at a gap");smallFloor.SetActive(false);Destroy(smallFloor);
            var pathSpikes=PrototypeHazard.CreateSpikes(new Vector2(6,.16f),new Vector2(.8f,.28f),999);Physics2D.SyncTransforms();
            Check(!PrototypeStrugglePlacement.CanSlide(p,new Vector2(4,.73f),new Vector2(8,.73f)),"STR-11h","Clear destination beyond thorns is rejected because the swept route is hazardous");pathSpikes.gameObject.SetActive(false);Destroy(pathSpikes.gameObject);
            var pathPlate=PrototypeStageHazard.Create(new Vector2(6,3.5f),StageHazardKind.Log);Physics2D.SyncTransforms();
            Check(!PrototypeStrugglePlacement.CanSlide(p,new Vector2(4,.73f),new Vector2(8,.73f)),"STR-11i","Correction cannot route across a ready pressure plate below a raised hazard");pathPlate.gameObject.SetActive(false);Destroy(pathPlate.gameObject);
            var saw=PrototypeStageHazard.Create(new Vector2(4,.8f),StageHazardKind.Periodic);Physics2D.SyncTransforms();float sx=saw.HeadPosition.x;yield return new WaitForSecondsRealtime(.4f);
            Check(saw.HeadPosition.x>sx+.4f&&Mathf.Abs(saw.GetComponent<Collider2D>().bounds.center.x-saw.HeadPosition.x)<.02f,"TRAP-01a","Saw moves along visible track with matching damage bounds");
            G.Pause();sx=saw.HeadPosition.x;yield return new WaitForSecondsRealtime(.3f);Check(Mathf.Abs(saw.HeadPosition.x-sx)<.001f,"TRAP-01b","Pause freezes physical trap movement");G.Resume();G.SetMode(GameMode.WeaponWheel);sx=saw.HeadPosition.x;yield return new WaitForSecondsRealtime(.4f);
            Check(Mathf.Abs(saw.HeadPosition.x-sx)>.005f&&Mathf.Abs(saw.HeadPosition.x-sx)<.06f,"TRAP-01c","Weapon wheel slows trap motion to game time");G.SetMode(GameMode.Playing);Place(saw.HeadPosition.x);p.DebugSetHealth(100);yield return new WaitForSecondsRealtime(.15f);
            Check(p.Health<100&&G.Mode==GameMode.Playing,"TRAP-01d","Moving saw applies ordinary damage at its visible head");Place(-5);p.DebugSetHealth(100);
            var arrow=PrototypeStageHazard.Create(new Vector2(12,.8f),StageHazardKind.Arrow);var enemy=PrototypeEnemy.Create(EnemyKind.BrambleRunner,new Vector2(arrow.TriggerBounds.center.x,.73f));enemy.enabled=false;
            yield return new WaitForSecondsRealtime(.2f);Check(!arrow.Triggered&&arrow.ShotsFired==0,"TRAP-04b","Enemy on pressure plate does not arm a shot");Destroy(enemy.gameObject);
            Place(arrow.TriggerBounds.center.x,3);yield return new WaitForSecondsRealtime(.2f);Check(!arrow.Triggered,"TRAP-01e","Jumping above visible plate does not trigger it by horizontal proximity");
            Place(arrow.TriggerBounds.center.x);yield return new WaitForSecondsRealtime(.2f);Check(arrow.Triggered&&arrow.Armed&&arrow.ShotsFired==0,"TRAP-01f","Stepping on plate begins visible warning before shot");
            Place(-5);yield return new WaitForSecondsRealtime(.6f);Check(arrow.ShotsFired==1&&!arrow.Armed,"TRAP-02a","Warning produces one arrow and enters rearming state");yield return new WaitForSecondsRealtime(2.6f);Check(arrow.Armed,"TRAP-02b","Arrow returns to ready state after cooldown");
            Place(arrow.TriggerBounds.center.x);yield return new WaitForSecondsRealtime(.15f);Place(-5);yield return new WaitForSecondsRealtime(.6f);Check(arrow.ShotsFired==2,"TRAP-02c","Rearmed pressure plate fires a second distinct shot");
            var log=PrototypeStageHazard.Create(new Vector2(18,3.5f),StageHazardKind.Log);Place(19);yield return new WaitForSecondsRealtime(.2f);Check(!log.Triggered,"TRAP-01g","Standing near log without stepping on plate does not trigger");
            Place(18);yield return new WaitForSecondsRealtime(.15f);Place(16);yield return new WaitForSecondsRealtime(1.2f);
            Check(log.Consumed&&!log.GetComponent<Collider2D>().enabled,"TRAP-08b","Fallen log consumes and disables its entire damage collider");Place(18);yield return new WaitForSecondsRealtime(.2f);Check(G.Mode==GameMode.Playing,"TRAP-08c","Consumed log can be crossed without invisible damage");
            Place(-5);saw.gameObject.SetActive(false);Destroy(saw.gameObject);var crusher=PrototypeStageHazard.Create(new Vector2(4,3.5f),StageHazardKind.Crusher);
            Place(4);yield return new WaitForSecondsRealtime(.2f);Place(1);yield return new WaitForSecondsRealtime(1.2f);
            Check(crusher.HeadPosition.y<1&&!crusher.Consumed,"LIFT-09a","Dedicated crusher falls independently of normal lift safety logic");yield return new WaitForSecondsRealtime(3);Check(crusher.Armed&&crusher.HeadPosition.y>3.4f,"TRAP-02d","Crusher retracts fully and rearms after a complete cycle");yield return Capture("15-trap-devices");
            p.Escape(Vector2.left);Place(4);yield return new WaitForSecondsRealtime(1.4f);
            Check(G.Mode==GameMode.Defeat&&G.DefeatId=="gallery.trap.crusher"&&PrototypeSave.Data.gallery.Contains("gallery.trap.crusher"),"LIFT-09b/TRAP-06b","Crusher bypasses escape invulnerability and unlocks its own defeat entry");
            crusher.gameObject.SetActive(false);Destroy(crusher.gameObject);G.SetMode(GameMode.Playing);p.DebugSetHealth(100);Place(-5);
            var lethalLog=PrototypeStageHazard.Create(new Vector2(18,3.5f),StageHazardKind.Log);p.Escape(Vector2.left);Place(18);yield return new WaitForSecondsRealtime(1.25f);
            Check(G.Mode==GameMode.Defeat&&G.DefeatId=="gallery.trap.log","TRAP-06c","Falling log remains instant lethal during escape invulnerability");
            foreach(var h in new[]{arrow,log,lethalLog}){h.gameObject.SetActive(false);Destroy(h.gameObject);}G.SetMode(GameMode.Playing);p.DebugSetHealth(100);Place(-5);
            var ledge=PrototypeArt.Block("Remains test ledge",null,new Vector2(0,3),new Vector2(4,.4f),Color.gray,1,true);Physics2D.SyncTransforms();G.Effects.Clear();PrototypeSave.Settings.debris=0;
            var raised=G.Effects.Corpse(new Vector2(0,4),Color.red,1);Check(Mathf.Abs(raised.transform.position.y-3.32f)<.03f&&raised.GetComponent<Collider2D>()==null,"FX-REMAINS-01","Remains rest on raised platform without a blocking collider");
            ledge.transform.position+=Vector3.up*.5f;yield return null;Check(Mathf.Abs(raised.transform.position.y-3.82f)<.03f,"FX-REMAINS-02","Remains follow their support instead of falling through a moving platform");
            G.Effects.Clear();Place(-5);var visible=G.Effects.Corpse(new Vector2(-5,1),Color.red,1);Vector3 visiblePosition=visible.transform.position;var offscreen=G.Effects.Corpse(new Vector2(23,1),Color.red,1);
            for(int i=2;i<12;i++)G.Effects.Corpse(new Vector2(-4+i*.1f,1),Color.red,1);
            var recycled=G.Effects.Corpse(new Vector2(2,1),Color.red,1);
            Check((!offscreen.activeSelf||recycled==offscreen)&&visible.transform.position==visiblePosition&&visible.activeSelf,"FX-REMAINS-03","Oldest offscreen remains are recycled before older visible remains");int allocated=G.Effects.CorpsePoolCount;
            for(int i=0;i<35;i++)G.Effects.Corpse(new Vector2(-2+i*.02f,1),Color.red,1);
            Check(G.Effects.CorpsePoolCount==allocated&&G.Effects.ActiveCorpseCount==12,"FX-REMAINS-04","Repeated deaths reuse a bounded pool rather than allocating more objects");
            G.Effects.Clear();Check(G.Effects.ActiveCorpseCount==0&&G.Effects.CorpsePoolCount==allocated,"FX-REMAINS-05","Area clear hides remains while retaining reusable objects");
            G.Effects.Corpse(new Vector2(-5,1),Color.red,1);Check(G.Effects.CorpsePoolCount==allocated&&G.Effects.ActiveCorpseCount==1,"FX-REMAINS-06","Next area reuses existing inactive remains");Destroy(ledge);body.gravityScale=gravity;p.enabled=true;
        }
    }
}
