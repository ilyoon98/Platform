using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace ForestGunPrototype
{
    // Test-only entries use a save directory local to the test's working directory.
    public sealed partial class PrototypeSmoke:MonoBehaviour
    {
        static readonly string[] Arguments = Environment.GetCommandLineArgs();
        static readonly bool StageRouteRequested = Array.IndexOf(Arguments, "--stage-route-smoke") >= 0;
        internal static bool Requested => StageRouteRequested || Array.IndexOf(Arguments, "--prototype-smoke") >= 0 ||
            Array.IndexOf(Arguments, "--character-smoke") >= 0;
        readonly List<string> report=new List<string>();int failures;float started;Keyboard keyboard;Mouse mouse;
        readonly List<InputDevice> mutedDevices=new List<InputDevice>();InputSettings.BackgroundBehavior previousBackground;
        PrototypeGame G=>PrototypeGame.Instance;string Output=>Path.GetFullPath(Array.IndexOf(Environment.GetCommandLineArgs(),"--sd-smoke")>=0?"Logs/CourierSD":Array.IndexOf(Environment.GetCommandLineArgs(),"--spore-smoke")>=0?"Logs/SporeMushroom":"Logs/PrototypeValidation");
        void Check(bool ok,string id,string description){report.Add((ok?"PASS":"FAIL")+" | "+id+" | "+description+(!ok?" [mode="+G.Mode+", position="+G.Player.transform.position+", keyboard="+(Keyboard.current==keyboard)+", enabled="+keyboard.enabled+"]":""));if(!ok)failures++;File.WriteAllLines(Path.Combine(Output,"stage00-runtime-tests.txt"),report);}
        void Awake()
        {
            Directory.CreateDirectory(Output);started=Time.realtimeSinceStartup;Application.logMessageReceived+=OnLog;
            // Smoke owns only this process's input devices. Real focus handling is tested via HandleFocus.
            previousBackground=InputSystem.settings.backgroundBehavior;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach(var device in InputSystem.devices)if(device.enabled&&(device is Keyboard||device is Mouse)){mutedDevices.Add(device);InputSystem.DisableDevice(device);}
            keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();keyboard.MakeCurrent();mouse.MakeCurrent();
        }
        void OnDestroy(){Application.logMessageReceived-=OnLog;if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(mouse!=null)InputSystem.RemoveDevice(mouse);foreach(var d in mutedDevices)if(d.added)InputSystem.EnableDevice(d);InputSystem.settings.backgroundBehavior=previousBackground;}
        void Update(){if(Time.realtimeSinceStartup-started>240){Check(false,"WATCHDOG","240 second deadline");Application.Quit(2);}}
        void OnLog(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error){failures++;File.AppendAllText(Path.Combine(Output,"stage00-runtime-errors.txt"),message+"\n"+stack+"\n");}}
        void Keys(params Key[] keys){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
        void Pointer(Vector2 p,bool held=false){InputSystem.QueueStateEvent(mouse,new MouseState{position=p,buttons=(ushort)(held?1:0)});}
        IEnumerator Press(Key key){Keys(key);yield return null;yield return null;Keys();yield return null;yield return null;}
        void StillEnemies(){foreach(var e in FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None))e.enabled=false;}
        void Place(float x,float y=.73f){G.Player.FreezeMotion();G.Player.transform.position=new Vector2(x,y);Physics2D.SyncTransforms();G.Follow.SetTarget(G.Player.transform);if(!G.Follow.enabled)G.Follow.SetPreviewPosition(new Vector3(x,1.6f,-10));}
        IEnumerator Capture(string name)
        {
            yield return null;yield return new WaitForEndOfFrame();var t=ScreenCapture.CaptureScreenshotAsTexture();
            if(t!=null&&t.GetPixel(t.width/2,t.height/2).a>0)File.WriteAllBytes(Path.Combine(Output,"stage00-"+name+".png"),t.EncodeToPNG());
            else Check(false,"CAPTURE",name+" did not return a rendered frame");
            if(t!=null)Destroy(t);
        }
        IEnumerator Transfer(string area,Vector2 p){G.ChangeArea(area,p);yield return new WaitForSecondsRealtime(.85f);StillEnemies();yield return new WaitForSeconds(.2f);}
        float measuredMovement;
        IEnumerator MeasureMovement(params Key[] input)
        {
            var body=G.Player.GetComponent<Rigidbody2D>();
            Keys(input);
            float deadline=Time.realtimeSinceStartup+1;
            while(body.linearVelocity.x<=.01f&&Time.realtimeSinceStartup<deadline)yield return new WaitForFixedUpdate();
            float x=body.position.x;
            for(int step=0;step<25;step++)yield return new WaitForFixedUpdate();
            measuredMovement=body.position.x-x;
            Keys();yield return null;
        }
        IEnumerator Start()
        {
            // A Windows player launched hidden can have an empty back buffer until it changes display mode.
            Screen.SetResolution(1024,768,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.35f);
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.35f);
            if (Array.IndexOf(Arguments,"--bramble-encounter-smoke") >= 0)
            {
                yield return BrambleEncounterChecks();
                Application.Quit(failures == 0 ? 0 : 1);
                yield break;
            }
            if (Array.IndexOf(Arguments,"--moth-art-smoke") >= 0)
            {
                PrototypeSave.StorageDirectory = Path.Combine(Output,"MothSave");
                PrototypeSave.Data = new ProgressData();
                G.StartGame(true);
                yield return new WaitForSeconds(.4f);
                var moth = PrototypeEnemy.Create(EnemyKind.LanternMoth,(Vector2)G.Player.transform.position + new Vector2(4,2));
                foreach (string clip in new[]{"idle","move","attack","hurt","hit","capture","resist","defeat"})
                {
                    var tex = Resources.Load<Texture2D>("ForestMoth/"+clip);
                    bool scene = clip=="capture" || clip=="resist" || clip=="defeat";
                    Check(tex && tex.width==(scene?2304:256) && tex.height==(scene?82:32) && tex.filterMode==FilterMode.Point,"MOTH-ART",clip);
                }
                yield return new WaitForSeconds(.8f);
                Check(moth.GetComponent<LanternMothVisual>() && moth.transform.Find("Visual/Body").GetComponent<SpriteRenderer>().sprite.rect.width==32,"MOTH-FIELD","Animated field sprite");
                moth.TakeDamage(1,Vector2.right);
                G.BeginStruggle(moth);
                yield return new WaitForSecondsRealtime(2);
                Check(G.Mode==GameMode.Struggle && G.Captor==moth,"MOTH-RESIST","Paired struggle");
                G.Gauge.Advance(10);
                yield return null;
                yield return null;
                Check(G.Mode==GameMode.Defeat && G.DefeatId==moth.GalleryId,"MOTH-DEFEAT","Moth defeat");
                G.ReplayGallery(moth.GalleryId);
                yield return new WaitForSecondsRealtime(.2f);
                G.SelectReplay(1);
                yield return new WaitForSecondsRealtime(.2f);
                G.FinishDefeat();
                Check(G.Mode==GameMode.Gallery,"MOTH-GALLERY","Replay returns to gallery");
                Application.Quit(failures==0?0:1);
                yield break;
            }
            if(StageRouteRequested)
            {
                yield return StageRouteChecks();
                report.Add("TOTAL FAILURES: " + failures);
                File.WriteAllLines(Path.Combine(Output,"stage00-runtime-tests.txt"),report);
                Application.Quit(failures == 0 ? 0 : 1);
                yield break;
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--sd-smoke")>=0)
            {yield return SDChecks();report.Add("TOTAL FAILURES: "+failures);File.WriteAllLines(Path.Combine(Output,"runtime-tests.txt"),report);Application.Quit(failures==0?0:1);yield break;}
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--spore-smoke")>=0)
            {yield return SporeChecks();report.Add("TOTAL FAILURES: "+failures);File.WriteAllLines(Path.Combine(Output,"runtime-tests.txt"),report);Application.Quit(failures==0?0:1);yield break;}
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--character-smoke")>=0)
            {yield return CharacterChecks();yield return MotionChecks();if(PrototypeCourierRigVisual.Requested)yield return V08Checks();if(PrototypeCourierRigVisual.V09Requested)yield return V09Checks();report.Add("TOTAL FAILURES: "+failures);File.WriteAllLines(Path.Combine(Output,"character-runtime-tests.txt"),report);Application.Quit(failures==0?0:1);yield break;}
            yield return null;Pointer(new Vector2(Screen.width*.75f,Screen.height*.45f));
            Check(G.Mode==GameMode.MainMenu,"FLOW-01a","Boot reaches main menu");yield return Capture("01-menu");
            PrototypeSave.Data=new ProgressData();PrototypeSave.Settings=new PrototypeSettings();G.StartGame(true);yield return new WaitForSeconds(.4f);StillEnemies();
            Check(G.Player.Melee&&G.Player.ActiveAmmo==0&&G.Player.UnlockedWeapons.Length==5,"WPN-01a","Fresh stage starts with melee only");
            Check(G.Player.Grounded,"MOV-01a","Player settles on imported floor");Check(PrototypeSave.Data.stageStart.valid&&!PrototypeSave.Data.checkpoint.valid,"CP-05a","Fresh stage entry snapshot exists");
            yield return MeasureMovement(Key.D);float walking=measuredMovement;Check(walking>1.5f&&walking<2.5f,"MOV-01b","A/D produces walking motion");
            Place(-5);yield return MeasureMovement(Key.D,Key.LeftShift);Check(measuredMovement>walking+.6f,"MOV-01c","Shift moves faster than walking");
            Place(-5);yield return new WaitForSeconds(.2f);Keys(Key.W);yield return new WaitForSeconds(.2f);Keys();Check(G.Player.Grounded,"MOV-02a","W has no climb/jump action");
            float floorY=G.Player.transform.position.y,maxY=floorY;Keys(Key.Space);yield return null;
            // Sample a complete jump in physics time, regardless of rendering speed.
            float jumpDeadline=Time.fixedTime+1.2f;
            do{yield return new WaitForFixedUpdate();maxY=Mathf.Max(maxY,G.Player.transform.position.y);Keys();}while(Time.fixedTime<jumpDeadline);
            Check(maxY-floorY>2.45f&&maxY-floorY<3.05f,"MOV-02b","Fixed jump reaches expected apex (rise="+(maxY-floorY).ToString("F3")+")");
            Place(10);yield return null;Keys(Key.S);yield return new WaitForSeconds(.2f);Check(G.Player.GetComponent<CapsuleCollider2D>().size.y<1,"MOV-05a","Crouch changes real hit collider");Keys();yield return new WaitForSeconds(.15f);Check(G.Player.Crouched,"MOV-05b","Ceiling prevents standing inside terrain");Place(-5);yield return new WaitForSeconds(.2f);
            int beforeModels=PrototypeSave.Data.models[2];G.Player.AddAmmo(2,33);Check(G.Player.Ammunition[2]==33&&PrototypeSave.Data.models[2]==beforeModels&&G.Player.Melee,"WPN-16a","Unowned ammo stores without unlock/equip");
            for(int i=0;i<4;i++)
            {
                var item=PrototypePickup.All.Find(v=>v!=null&&v.Weapon&&v.WeaponIndex==i&&v.Model==1);Check(item!=null,"WPN-01b","World pickup exists for family "+i);
                Place(item.transform.position.x);yield return new WaitForSeconds(.08f);yield return Press(Key.E);Check(G.Player.UnlockedWeapons[i],"WPN-01c","E unlocks family "+i);
            }
            Check(G.Player.Ammunition[2]==33,"WPN-16b","Gun pickup preserves unowned ammo reserve");Check(G.Player.Ammunition[3]==0,"WPN-13a","New gun grants magazine but no free reserve");
            Place(-5);G.Player.enabled=true;G.Player.DebugAim(Vector2.right);G.Player.Equip(0);int mag=G.Player.ActiveAmmo;G.Player.TryShoot();G.Player.Equip(3);G.Player.Equip(0);G.Player.TryShoot();Check(G.Player.ActiveAmmo==mag-1,"REL-03/04","Switching cannot reset pistol shot deadline");
            yield return new WaitForSeconds(.3f);G.Player.TryShoot();Check(G.Player.ActiveAmmo==mag-2,"REL-03b","Holstered cooldown progresses");
            G.Player.Ammunition[0]=40;G.Player.StartReload();int current=G.Player.ActiveAmmo;G.Player.Equip(1);G.Player.Equip(0);Check(!G.Player.Reloading&&G.Player.ActiveAmmo==current,"REL-08","Weapon swap cancels incomplete reload without ammo transfer");
            G.Player.StartReload();yield return new WaitForSeconds(1.25f);Check(G.Player.ActiveAmmo==12&&G.Player.ActiveReserve==38,"REL-11","Reload transfers exact missing ammunition");
            G.Player.Ammunition[1]=10;G.Player.Equip(1);G.Player.TryShoot();G.Player.StartReload();yield return new WaitForSeconds(.5f);Check(G.Player.ActiveAmmo==6&&G.Player.ActiveReserve==9,"REL-09","Shotgun transfers one shell");
            G.Player.Equip(2);G.Player.Ammunition[2]=210;G.Player.Magazines[2]=30;for(int i=0;i<10;i++){G.Player.TryShoot();yield return new WaitForSeconds(.11f);}Check(G.Player.ActiveAmmo==20&&G.Player.ActiveReserve==210,"REL-11a","SMG 30/210 becomes 20/210 after ten shots");G.Player.StartReload();yield return new WaitForSeconds(1.65f);Check(G.Player.ActiveAmmo==30&&G.Player.ActiveReserve==200,"REL-11b","SMG reload becomes 30/200");
            G.Player.Equip(0);G.Player.Magazines[0]=8;G.Player.Ammunition[0]=40;Pointer(new Vector2(950,330),true);yield return new WaitForSeconds(.3f);Keys(Key.R);yield return null;yield return null;int retained=G.Player.ActiveAmmo;yield return new WaitForSeconds(.2f);Check(G.Player.Reloading&&G.Player.ActiveAmmo==retained,"REL-06","Held LMB does not immediately cancel newly pressed R");
            Keys();Pointer(new Vector2(950,330));yield return null;yield return null;Pointer(new Vector2(950,330),true);yield return null;yield return null;Check(!G.Player.Reloading&&G.Player.ActiveAmmo<retained,"REL-07","New mouse press cancels reload and fires when ready");Pointer(new Vector2(950,330));yield return null;G.Player.StartReload();G.Player.DebugSetHealth(90);G.QueueDamage(G.Player,5,Vector2.left,null);yield return null;Check(G.Player.Reloading,"REL-10","Ordinary damage leaves reload running");G.Player.Equip(4);G.Player.DebugSetHealth(100);yield return new WaitForSeconds(.3f);
            G.Player.Magazines[0]=1;G.Player.Ammunition[0]=0;G.Player.Magazines[1]=0;G.Player.Ammunition[1]=0;G.Player.Equip(0);G.Player.TryShoot();Check(G.Player.ActiveWeapon==2,"WPN-08/09","Empty pistol skips unavailable shotgun to SMG");
            for(int i=0;i<4;i++){G.Player.Magazines[i]=0;G.Player.Ammunition[i]=0;}G.Player.TryShoot();Check(G.Player.Melee,"WPN-10","All empty switches to melee");G.Player.Equip(3);Check(G.Player.Melee,"WPN-07a","Empty gun is not selectable");G.Player.AddAmmo(3,10);Check(G.Player.Melee,"WPN-11","Ammo pickup does not autoequip");G.Player.Equip(3);Check(G.Player.Reloading,"WPN-07b","Reserve-only gun auto reloads when selected");
            G.Player.Equip(4);G.Player.Ammunition[0]=119;var surplus=PrototypePickup.CreateAmmo(new Vector2(-5,.65f),0,10);surplus.Collect(G.Player);Check(surplus.Amount==9&&G.Player.Ammunition[0]==120,"INT-05a","Partial ammo remains in pickup");G.Player.DebugSetHealth(95);var heal=PrototypePickup.CreateSupply(new Vector2(-5,.65f),true);heal.Collect(G.Player);Check(heal.Amount==20&&G.Player.Health==100,"INT-05b","Partial healing remains in pickup");
            G.Player.UnlockWeapon(0,3);int reserve=G.Player.ActiveReserve;Check(!PrototypeSave.Data.acquiredModels.Contains(PrototypeCatalog.ModelId(0,2))&&G.Player.ActiveAmmo==14,"WPN-13/14","Mk3 does not implicitly collect Mk2");int rev=PrototypeSave.Data.revisions[0];G.Player.Equip(4);G.Player.UnlockWeapon(0,2);Check(PrototypeSave.Data.models[0]==3&&PrototypeSave.Data.revisions[0]==rev&&G.Player.Melee,"WPN-15","Lower model registers without downgrade/equip/safety refresh");
            G.Player.enabled=true;Pointer(new Vector2(Screen.width*.5f,Screen.height*.5f));Keys(Key.Q);yield return null;yield return null;Check(G.Mode==GameMode.WeaponWheel&&Mathf.Approximately(Time.timeScale,.05f),"WPN-04","Q slows world to 5 percent");Check(G.Player.WheelHoverIndex==-1,"WPN-06a","Absolute pointer center is a dead zone");Pointer(new Vector2(Screen.width*.5f,Screen.height*.5f+200));yield return null;yield return null;Check(G.Player.WheelHoverIndex==0,"WPN-06b","Absolute upper sector selects pistol");yield return Capture("02-wheel");Keys();yield return null;yield return null;Check(G.Player.ActiveWeapon==0&&G.Mode==GameMode.Playing,"WPN-06c","Q release equips selected usable slot");
            int oldJump=PrototypeSave.Settings.keys[3];Check(!PrototypeInput.Bind(0,Key.D)&&PrototypeSave.Settings.keys[0]==(int)Key.A,"UI-04a","Duplicate active key rejected");Check(PrototypeInput.Bind(5,Key.F)&&PrototypeSave.Settings.keys[3]==oldJump,"STR-13","Struggle rebind does not change jump");PrototypeInput.Bind(5,Key.Space);
            yield return Capture("03-field");
            // Hitscan endpoints, overlap guard, penetration and same-frame owner cancellation.
            G.Player.enabled=false;Place(-5);var testEnemies=new List<PrototypeEnemy>();for(int i=0;i<4;i++){var e=PrototypeEnemy.Create(EnemyKind.BrambleRunner,new Vector2(-1+i*2,.7f));e.enabled=false;testEnemies.Add(e);}Physics2D.SyncTransforms();
            PrototypeCombat.Hitscan(new Vector2(-4,.5f),new Vector2(-3.5f,.5f),Vector2.right,12,10,2,Color.white);Check(testEnemies[0].HealthNormalized<1&&testEnemies[2].HealthNormalized<1&&testEnemies[3].HealthNormalized==1,"HIT-01/09","Instant ray damages exactly first three enemies");
            foreach(var e in testEnemies)Destroy(e.gameObject);yield return null;var wall=PrototypeArt.Block("Test thin wall",null,new Vector2(-4.6f,1),new Vector2(.1f,2),Color.gray,0,true);var behind=PrototypeEnemy.Create(EnemyKind.BrambleRunner,new Vector2(-3,.7f));behind.enabled=false;Physics2D.SyncTransforms();PrototypeCombat.Hitscan(new Vector2(-5,.5f),new Vector2(-4.3f,.5f),Vector2.right,10,10,0,Color.white);Check(behind.HealthNormalized==1,"HIT-04a","Wall before muzzle prevents shooting through it");Destroy(wall);Destroy(behind.gameObject);yield return null;
            var overlap=PrototypeEnemy.Create(EnemyKind.BrambleRunner,new Vector2(-5,.7f));overlap.enabled=false;Physics2D.SyncTransforms();PrototypeCombat.Hitscan(new Vector2(-5,.5f),new Vector2(-4.3f,.5f),Vector2.right,10,10,0,Color.white);Check(overlap.HealthNormalized<1,"HIT-04b","Enemy overlapping shot origin is hit");Check(Physics2D.GetIgnoreCollision(overlap.GetComponent<Collider2D>(),G.Player.GetComponent<Collider2D>()),"MOV-08","Player passes through enemy body");
            var ownerBullet=PrototypeProjectile.Create(new Vector2(-2,1),Vector2.left,4,99,false,Color.red,0,overlap);var dot=PrototypeStageHazard.Create(new Vector2(-2,.5f),StageHazardKind.Mist,overlap);var independent=PrototypeStageHazard.Create(new Vector2(-8,.5f),StageHazardKind.Mist);G.Player.DebugSetHealth(50);G.QueueDamage(G.Player,99,Vector2.left,overlap);overlap.TakeDamage(100,Vector2.right);yield return null;Check(G.Player.Health==50&&G.Mode==GameMode.Playing,"DMG-09","Dead owner loses queued same-frame lethal attack");Check((ownerBullet==null||!ownerBullet.enabled)&&(dot==null||!dot.gameObject.activeSelf)&&independent!=null,"DMG-08/10","Owner bullets/DOT removed; independent trap remains");Destroy(independent.gameObject);
            G.Player.DebugSetHealth(80);G.QueueDamage(G.Player,10,Vector2.right,null);yield return null;float hp=G.Player.Health;G.QueueDamage(G.Player,10,Vector2.right,null);yield return null;Check(hp==70&&G.Player.Health==hp,"DMG-06/07","Common invulnerability ignores following attack");G.Player.enabled=true;
            // Exact snapshots through actual area loads.
            G.Player.DebugSetHealth(63);G.Player.Magazines[0]=10;G.Player.Ammunition[0]=40;yield return Transfer("safe.1",new Vector2(4,.8f));Check(G.Player.Health==63&&G.Player.Magazines[0]==10&&!PrototypeSave.Data.checkpoint.valid,"AREA-04/CP-01","Safe room entry preserves HP/ammo and does not save");
            Place(7);yield return new WaitForSeconds(.1f);yield return Press(Key.E);Check(G.Player.Health==100&&PrototypeSave.Data.checkpoint.ordinal==1&&PrototypeSave.Data.checkpoint.reserves[0]==40,"CP-02","E creates forward checkpoint with exact ammo");
            G.Player.Magazines[0]=7;G.Player.DebugSetHealth(55);yield return Press(Key.E);Check(G.Player.Health==100&&PrototypeSave.Data.checkpoint.magazines[0]==10,"CP-03","Same checkpoint heals without overwriting ammo");
            yield return Transfer("safe.2",new Vector2(7,.8f));G.Player.Magazines[0]=10;G.Player.Ammunition[0]=40;yield return Press(Key.E);Check(PrototypeSave.Data.checkpoint.ordinal==2,"CP-04a","Forward second checkpoint advances ordinal");G.Player.Magazines[0]=7;G.Player.DebugSetHealth(35);
            yield return Transfer("safe.1",new Vector2(7,.8f));yield return Press(Key.E);G.RestartStage();yield return new WaitForSeconds(.3f);Check(G.AreaId=="safe.2"&&G.Player.Magazines[0]==10&&G.Player.Ammunition[0]==40,"CP-04b","Earlier checkpoint cannot steal restore point or ammo");
            G.Player.UnlockWeapon(1,3);int safeMag=G.Player.Magazines[1],safeReserve=G.Player.Ammunition[1];G.Player.Magazines[1]=1;G.Player.Magazines[0]=2;G.RestartStage();yield return new WaitForSeconds(.3f);Check(G.Player.Magazines[1]==safeMag&&G.Player.Ammunition[1]==safeReserve&&G.Player.Magazines[0]==10,"SAVE-03","Only newer weapon uses acquisition safety data");
            G.Player.Magazines[1]=2;G.Player.ActivateCheckpoint(new Vector2(7,.8f),"checkpoint.test.3",3);G.Player.Magazines[1]=0;G.RestartStage();yield return new WaitForSeconds(.3f);Check(G.Player.Magazines[1]==2,"SAVE-04","New forward checkpoint supersedes weapon safety refill");
            Check(FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None).Length==0&&FindObjectsByType<PrototypeStageHazard>(FindObjectsSortMode.None).Length==0,"ROOM-05","Safe room has no enemies or hazards");yield return Capture("04-checkpoint");
            // Struggle residual tick, escape and click-separated defeat/gallery.
            G.BeginStruggle(null);yield return null;Check(G.Mode==GameMode.Struggle&&G.Gauge.Value==50,"STR-01/02","Struggle starts on field at fifty");yield return new WaitForSecondsRealtime(.42f);float residue=G.Gauge.TickElapsed;G.Pause();yield return new WaitForSecondsRealtime(.7f);Check(G.Gauge.Value==50&&Mathf.Abs(G.Gauge.TickElapsed-residue)<.05f,"STR-09","Pause preserves gauge and partial tick");G.Resume();yield return new WaitForSecondsRealtime(.7f);Check(G.Gauge.Value==40,"STR-02b","Resumed fractional tick reaches next one-second decay");yield return Capture("05-struggle");for(int i=0;i<6;i++)G.Gauge.Press();yield return null;Check(G.Mode==GameMode.Playing&&G.Player.Health==5,"STR-04/15","100 escapes exactly once to five HP");G.QueueDamage(G.Player,99,Vector2.left,null);yield return null;Check(G.Player.Health==5,"STR-15b","Escape invulnerability rejects ordinary damage");
            Pointer(new Vector2(800,400),true);yield return null;G.BeginDefeat("gallery.trap.thorns");yield return new WaitForSecondsRealtime(4.3f);Check(G.Mode==GameMode.Defeat&&G.DefeatPage==-1,"DEF-03/06","Held fire and elapsed time do not advance defeat");yield return Capture("06-defeat");Pointer(new Vector2(800,400));yield return null;yield return null;Pointer(new Vector2(800,400),true);yield return null;yield return null;Check(G.DefeatPage==0,"DEF-04","Fresh click advances one illustration");Pointer(new Vector2(800,400));yield return null;yield return Press(Key.Escape);Check(G.Mode==GameMode.Playing&&G.AreaId=="safe.2","DEF-05","Actual defeat Escape restores checkpoint");
            var state=JsonUtility.ToJson(PrototypeSave.Data);float galleryHp=G.Player.Health;G.ReplayGallery("gallery.trap.thorns");G.SelectIllustration(1);yield return new WaitForSecondsRealtime(.2f);Check(G.DefeatPage==1&&G.Player.Health==galleryHp&&JsonUtility.ToJson(PrototypeSave.Data)==state,"GAL-03/04/05","Gallery illustration selection is read-only");yield return Capture("07-gallery");yield return Press(Key.Escape);Check(G.Mode==GameMode.Gallery,"GAL-07","Gallery Escape returns to list without restart");
            G.RestartStage();yield return new WaitForSeconds(.2f);G.BeginDefeat("gallery.enemy.BrambleRunner");G.HandleFocus(false);float frozen=G.SequenceTime;yield return new WaitForSecondsRealtime(.2f);Check(G.Mode==GameMode.Paused&&G.SequenceTime==frozen,"TIME-03/05","Focus loss pauses defeat sequence");G.Resume();Check(G.Mode==GameMode.Defeat,"TIME-03b","Resume restores actual prior defeat state");G.FinishDefeat();yield return new WaitForSeconds(.3f);
            Place(-5);Keys(Key.E);yield return new WaitForSecondsRealtime(1);Check(G.AreaId=="field.east"&&G.Mode==GameMode.Playing,"AREA-01","E activates real portal fade/load/fade");yield return new WaitForSecondsRealtime(.3f);Check(G.AreaId=="field.east","INT-03","Held E does not bounce back through destination portal");Keys();yield return null;
            yield return Transfer("field.west",new Vector2(41,.8f));Keys(Key.D);yield return new WaitForSeconds(.8f);Keys();yield return null;StillEnemies();Check(G.RoomLocked,"ROOM-01","Walking into arena spawns designated enemies and closes gates");
            foreach(var e in FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None))if(e.Room==1)e.TakeDamage(1000,Vector2.right);yield return null;yield return null;Check(!G.RoomLocked,"ROOM-02","Designated enemy deaths reopen gates despite outside enemies");Place(50);yield return null;Check(!G.RoomLocked,"ROOM-03","Cleared arena does not reseal on revisit");G.RestartArena();yield return null;Check(G.RoomLocked,"ROOM-04","Rematch device logic starts a new arena wave");
            yield return Transfer("field.east",new Vector2(81,1));var lift=Array.Find(FindObjectsByType<PrototypeLift>(FindObjectsSortMode.None),v=>!v.Automatic);Place(81,1);yield return new WaitForSeconds(.2f);lift.Call(1);yield return new WaitForSeconds(.55f);float liftY=lift.transform.position.y;Check(lift.Moving&&liftY>.3f&&G.Player.transform.position.y>1.2f,"LIFT-01/05","Manual lift carries player while moving");Check(G.Player.Grounded,"LIFT-07","Standing passenger remains grounded");
            G.BeginStruggle(null);yield return new WaitForSecondsRealtime(.2f);Check(Mathf.Abs(lift.transform.position.y-liftY)<.1f&&G.Mode==GameMode.Struggle,"LIFT-11","Struggle freezes lift immediately at current height");for(int i=0;i<5;i++)G.Gauge.Press();yield return null;yield return new WaitForSeconds(.25f);Check(lift.transform.position.y>liftY&&Mathf.Abs(G.Player.transform.position.x-lift.transform.position.x)<1.4f,"LIFT-11b/STR-15c","Lift resumes after safe in-cage escape");
            lift.Call(0);lift.Call(1);yield return new WaitForSeconds(2);Check(lift.CurrentFloor==1&&!lift.Moving,"LIFT-10","Last queued call waits until current destination");yield return Capture("08-lift");
            Place(117);yield return new WaitForSeconds(.15f);Place(115);yield return new WaitForSeconds(1.3f);var log=Array.Find(FindObjectsByType<PrototypeStageHazard>(FindObjectsSortMode.None),v=>v.Kind==StageHazardKind.Log);Check(log.Consumed&&!log.GetComponent<Collider2D>().enabled,"TRAP-02/08","Triggered log remains consumed without blocking/damage collider");yield return Capture("09-hazards");
            yield return Transfer("safe.2",new Vector2(4,.8f));yield return Transfer("field.east",new Vector2(115,.8f));log=Array.Find(FindObjectsByType<PrototypeStageHazard>(FindObjectsSortMode.None),v=>v.Kind==StageHazardKind.Log);Check(!log.Consumed,"AREA-03","Area reload resets consumed ordinary hazard");
            // Entire exit/result/map loop, using a real boss damage/kill event.
            Place(143,.8f);yield return new WaitForSecondsRealtime(.2f);Check(G.Mode==GameMode.BossIntro&&G.Boss!=null,"FLOW-02","Crossing boss boundary starts introduction");yield return Press(Key.Escape);StillEnemies();G.Boss.TakeDamage(5000,Vector2.right);Check(G.Mode==GameMode.Exit&&!PrototypeSave.Data.checkpoint.valid,"FLOW-01b","Boss death clears stage progress and starts exit");yield return new WaitForSecondsRealtime(2.7f);Check(G.Mode==GameMode.Result&&PrototypeSave.Data.forestComplete,"FLOW-01c","Exit reaches results and stores clear");yield return Capture("10-result");G.SetMode(GameMode.WorldMap);yield return Capture("11-map");
            G.Open(GameMode.Settings);yield return Capture("12-settings");Screen.SetResolution(1024,768,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);Check(Mathf.Abs(Camera.main.aspect-16f/9)<.01f&&Camera.main.rect.height<.9f,"CAM-04","4:3 window preserves 16:9 field of view with letterbox");yield return Capture("13-letterbox");Screen.SetResolution(1280,720,FullScreenMode.Windowed);
            float carriedHealth=G.Player.Health;int carriedAmmo=G.Player.Magazines[0];G.StartGame();Check(G.Kills==0&&G.StageTime==0&&G.NewWeapons.Count==0,"FLOW-03","A new replay resets per-run result counters");Check(G.Player.Health==carriedHealth&&G.Player.Magazines[0]==carriedAmmo,"SAVE-08b","New stage entry carries current health and ammunition without refill");
            yield return Refinements();
            yield return UIDesignChecks();
            yield return CharacterChecks();
            yield return BrambleChecks();
            report.Add("TOTAL FAILURES: "+failures);File.WriteAllLines(Path.Combine(Output,"stage00-runtime-tests.txt"),report);Application.Quit(failures==0?0:1);
        }
    }
}
