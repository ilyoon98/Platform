using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
namespace ForestGunPrototype
{
    public sealed partial class PrototypeGame:MonoBehaviour
    {
        public static PrototypeGame Instance{get;private set;}
        public PrototypePlayer Player{get;private set;}public PrototypeEnemy Boss{get;private set;}
        public PrototypeCameraFollow Follow{get;private set;}public PrototypeEffects Effects{get;private set;}public PrototypeImportedEffects ImportedEffects{get;private set;}public PrototypeAudio Audio{get;private set;}
        public GameMode Mode{get;private set;}public GameMode ReturnMode=GameMode.MainMenu;
        public readonly StruggleGauge Gauge=new StruggleGauge();public readonly List<string> NewWeapons=new List<string>(),NewGallery=new List<string>();
        public string Message="",DefeatId="",AreaId="field.west";public float MessageUntil,DamageFlash,DamageDirection,HitMarker,StageTime,ModeTime,Fade;
        public int Kills;public bool BossArena,BossDead,GalleryReplay;public bool RoomLocked{get;private set;}
        public PrototypeInteraction Nearest{get;private set;}
        public Rect AreaBounds=new Rect(-10,-3,80,15);
        public int DefeatPage{get;private set;}=-1;public int ReplaySection{get;private set;}=1;
        public float SequenceTime{get;private set;}
        GameMode pauseReturn;float pausedModeTime,stopUntil;bool clickReady,roomCleared;PrototypeEnemy captor;
        bool settlingStruggle;Vector2 struggleDestination;
        GameObject stageRoot,leftGate,rightGate,bossGate;CheckpointData liveTransfer;
        readonly List<SpawnPoint> spawns=new List<SpawnPoint>();
        sealed class SpawnPoint{public EnemyKind kind;public Vector2 p;public bool spawned;public int room;}
        struct Damage{public PrototypePlayer player;public float amount;public Vector2 direction;public PrototypeEnemy owner;public bool hasOwner;public string trap;public int attackId;}
        readonly List<Damage> pending=new List<Damage>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot()
        {
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="SampleScene")return;
            if(PrototypeSmoke.Requested)PrototypeSave.StorageDirectory=System.IO.Path.GetFullPath("Logs/PrototypeValidation/Stage00RuntimeSave");
            if(FindFirstObjectByType<PrototypeGame>()==null)new GameObject("Forest Courier Stage 00").AddComponent<PrototypeGame>();
        }
        void Awake()
        {
            Instance=this;Application.targetFrameRate=60;PrototypeSave.Load();var c=Camera.main;if(c==null){var go=new GameObject("Main Camera");go.tag="MainCamera";c=go.AddComponent<Camera>();go.AddComponent<AudioListener>();}
            c.orthographic=true;c.orthographicSize=PrototypeCameraFollow.GameplaySize;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.08f,.16f,.2f);c.transform.position=new Vector3(0,1.5f,-10);
            Follow=c.gameObject.AddComponent<PrototypeCameraFollow>();Effects=gameObject.AddComponent<PrototypeEffects>();ImportedEffects=gameObject.AddComponent<PrototypeImportedEffects>();Audio=gameObject.AddComponent<PrototypeAudio>();gameObject.AddComponent<PrototypeUI>();gameObject.AddComponent<PrototypeRadialMenu>();gameObject.AddComponent<PrototypeSequenceArt>();
            BuildStage();SetMode(GameMode.MainMenu);
            if(PrototypeSmoke.Requested)gameObject.AddComponent<PrototypeSmoke>();
        }
        public void SetMode(GameMode m)
        {
            Mode=m;ModeTime=0;ApplyTime();Time.fixedDeltaTime=.02f;
            bool confined=m==GameMode.Playing||m==GameMode.WeaponWheel||m==GameMode.Struggle||m==GameMode.Landing||m==GameMode.BossIntro||m==GameMode.Exit;
            Cursor.lockState=confined?CursorLockMode.Confined:CursorLockMode.None;Cursor.visible=m!=GameMode.Playing;
            if(m!=GameMode.WeaponWheel)PrototypeInput.ConsumeTransition();
        }
        void ApplyTime(){Time.timeScale=(Mode==GameMode.Playing||Mode==GameMode.WeaponWheel)&&Time.unscaledTime>=stopUntil?(Mode==GameMode.WeaponWheel?.05f:1):0;}
        public void HitStop(float duration){if(stopUntil<=Time.unscaledTime)stopUntil=Time.unscaledTime+duration;ApplyTime();}
        void OnDestroy(){Time.timeScale=1;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;if(Instance==this)Instance=null;}
        void OnApplicationFocus(bool focus){if(GetComponent<PrototypeSmoke>()!=null)return;HandleFocus(focus);}
        public void HandleFocus(bool focus){if(!focus&&Mode!=GameMode.Paused)Pause();}
        void Update()
        {
            ApplyTime();if(Mode!=GameMode.Paused&&Mode!=GameMode.Settings){ModeTime+=Time.unscaledDeltaTime;DamageFlash=Mathf.MoveTowards(DamageFlash,0,Time.unscaledDeltaTime);}HitMarker-=Time.deltaTime;
            if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if(GetComponent<PrototypeUI>().HandleEscape())return;
                if(Mode==GameMode.WeaponWheel){Player.CloseWheel(false);return;}if(Mode==GameMode.Paused){Resume();return;}
                if(Mode==GameMode.Defeat){FinishDefeat();return;}if(Mode==GameMode.BossIntro){SetMode(GameMode.Playing);return;}if(Mode==GameMode.Exit){SetMode(GameMode.Result);return;}
                if(Mode==GameMode.Settings||Mode==GameMode.Gallery||Mode==GameMode.Arsenal){SetMode(ReturnMode);return;}
                if(Mode==GameMode.Playing||Mode==GameMode.Struggle||Mode==GameMode.Landing){Pause();return;}
            }
            if(Mode==GameMode.Playing||Mode==GameMode.WeaponWheel)
            {
                StageTime+=Time.deltaTime;UpdateNearest();SpawnNearby();UpdateRoom();
                if(AreaId=="field.east"&&Player.Grounded)
                {
                    float x=Player.transform.position.x;
                    if(x>GapEastEdge+.35f)Learn("gap");
                    if(x>EastThornsX+1.5f)Learn("thorns");
                }
                if(AreaId=="field.east"&&!BossArena&&!BossDead&&Player.transform.position.x>139){BossArena=true;bossGate.SetActive(true);Player.FreezeMotion();SetMode(GameMode.BossIntro);Audio.Play("boss");}
            }
            if(Mode==GameMode.BossIntro&&ModeTime>2.5f)SetMode(GameMode.Playing);
            if(Mode==GameMode.Landing)LandForStruggle();
            if(Mode==GameMode.Struggle)
            {
                if(PrototypeInput.Down(GameAction.Struggle)){Gauge.Press();Audio.Play("tap",.6f);}Gauge.Advance(Time.unscaledDeltaTime);
                if(Gauge.Failed){BeginDefeat(DefeatId);return;}
                if(Gauge.Escaped){Vector2 direction=captor!=null?(Vector2)(Player.transform.position-captor.transform.position):Vector2.left;SetMode(GameMode.Playing);Player.Escape(direction);ShowMessage("탈출 성공 · 잠시 무적",2);}
            }
            if(Mode==GameMode.Defeat)
            {
                SequenceTime+=Time.unscaledDeltaTime;var m=Mouse.current;
                if(m==null||!m.leftButton.isPressed)clickReady=true;
                if(!GalleryReplay&&clickReady&&ModeTime>.05f&&m!=null&&m.leftButton.wasPressedThisFrame){AdvanceDefeat();clickReady=false;}
            }
            if(Mode==GameMode.Exit){Player.WalkExit(Time.unscaledDeltaTime);if(ModeTime>2.5f)SetMode(GameMode.Result);}
        }
        void LateUpdate(){foreach(var d in pending)if(d.player!=null&&(!d.hasOwner||(d.owner!=null&&d.owner.IsAlive)))d.player.ApplyDamage(d.amount,d.direction,d.owner,d.trap,d.attackId);pending.Clear();}
        public void QueueDamage(PrototypePlayer p,float n,Vector2 dir,PrototypeEnemy owner,string trap="",int attackId=0){pending.Add(new Damage{player=p,amount=n,direction=dir,owner=owner,hasOwner=owner!=null,trap=trap,attackId=attackId});}
        void UpdateNearest()
        {
            Nearest=null;float best=1.85f;bool usefulFound=false;
            foreach(var i in PrototypeInteraction.All)
            {
                if(i==null||!i.gameObject.activeInHierarchy)continue;i.Highlight(false);float d=Vector2.Distance(Player.transform.position,i.transform.position);if(d>1.85f)continue;bool useful=i.Useful(Player);
                if(usefulFound&&!useful)continue;if((useful&&!usefulFound)||d<best-.02f||(Mathf.Abs(d-best)<.02f&&(Nearest==null||i.Priority<Nearest.Priority))){Nearest=i;best=d;usefulFound=useful;}
            }
            if(Nearest!=null)Nearest.Highlight(true);
        }
        public void Interact(){if(Mode!=GameMode.Playing)return;UpdateNearest();if(Nearest!=null)Nearest.Use(Player);}
        public void Pause(){if(Mode==GameMode.Paused)return;pauseReturn=Mode;pausedModeTime=ModeTime;SetMode(GameMode.Paused);}
        public void Resume(){SetMode(pauseReturn);ModeTime=pausedModeTime;Player.ClearBufferedInput();if(pauseReturn!=GameMode.WeaponWheel)Player.BlockHeldShot();}
        public void Open(GameMode m){ReturnMode=Mode;SetMode(m);}
        public void StartGame(bool fromBeginning=false)
        {
            var d=PrototypeSave.Data;bool freshRun=fromBeginning||!d.stageStart.valid||!d.started;
            if(fromBeginning)d.checkpoint=new CheckpointData();
            if(!d.stageStart.valid)
            {
                d.checkpoint=new CheckpointData();
                var entry=d.started&&Player!=null?Player.Snapshot("start"):new CheckpointData{valid=true,id="start",models=(int[])d.models.Clone(),revisions=(int[])d.revisions.Clone(),magazines=(int[])d.safeMagazine.Clone(),reserves=(int[])d.safeReserve.Clone()};
                entry.stageId=d.activeStageId;entry.areaId=d.activeStageId==PrototypeCatalog.Stage?"field.west":"test";entry.x=-5;entry.y=1;entry.ordinal=0;d.stageStart=entry;
            }
            if(freshRun){Kills=0;StageTime=0;NewWeapons.Clear();NewGallery.Clear();}d.started=true;PrototypeSave.Save();RestartStage();
        }
        public void ContinueGame(){if(PrototypeSave.Data.started)StartGame();else SetMode(GameMode.WorldMap);}
        void DestroyArea()
        {
            if(stageRoot!=null){stageRoot.SetActive(false);Destroy(stageRoot);}foreach(var p in FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None))Destroy(p.gameObject);foreach(var t in FindObjectsByType<PrototypeTracer>(FindObjectsSortMode.None))Destroy(t.gameObject);
            foreach(var i in new List<PrototypePickup>(PrototypePickup.All))if(i!=null){i.gameObject.SetActive(false);Destroy(i.gameObject);}pending.Clear();Effects.Clear();ImportedEffects.Clear();PrototypeSporeProjectileVisual.ClearImpacts();Boss=null;BossArena=false;RoomLocked=false;ArenaEnemiesRemaining=0;roomCleared=false;Nearest=null;
        }
        public void RestartStage()
        {
            GalleryReplay=false;var c=PrototypeSave.Data.checkpoint.valid?PrototypeSave.Data.checkpoint:PrototypeSave.Data.stageStart;AreaId=c.valid?c.areaId:"field.west";liveTransfer=null;DestroyArea();BossDead=false;BuildStage();SetMode(GameMode.Playing);Player.BlockHeldShot();ShowMessage("0스테이지 · "+AreaName,3);
        }
        public PrototypeEnemy Captor=>captor;public string AreaName=>AreaId=="safe.1"?"첫 번째 등불":AreaId=="safe.2"?"두 번째 등불":AreaId=="field.east"?"승강기와 수호자":AreaId=="test"?"스테이지 이동 검증실":"전령의 훈련 숲";
        public void ChangeArea(string area,Vector2 spawn){if(Mode!=GameMode.Playing)return;StartCoroutine(Transfer(area,spawn));}
        IEnumerator Transfer(string area,Vector2 spawn)
        {
            liveTransfer=Player.Snapshot();liveTransfer.areaId=area;liveTransfer.x=spawn.x;liveTransfer.y=spawn.y;Player.FreezeMotion();Player.BlockHeldShot();SetMode(GameMode.Transition);
            while(Fade<1){if(Mode==GameMode.Transition)Fade=Mathf.Min(1,Fade+Time.unscaledDeltaTime*3);yield return null;}
            AreaId=area;DestroyArea();BuildStage();
            while(Fade>0){if(Mode==GameMode.Transition)Fade=Mathf.Max(0,Fade-Time.unscaledDeltaTime*3);yield return null;}
            liveTransfer=null;SetMode(GameMode.Playing);Player.BlockHeldShot();ShowMessage(AreaName,2);
        }
        public void EnterOtherStage()
        {
            Kills=0;StageTime=0;NewWeapons.Clear();NewGallery.Clear();
            var c=Player.Snapshot("start");PrototypeSave.Data.activeStageId=PrototypeSave.Data.activeStageId==PrototypeCatalog.Stage?"stage.prototype.test":PrototypeCatalog.Stage;c.stageId=PrototypeSave.Data.activeStageId;c.areaId=c.stageId==PrototypeCatalog.Stage?"field.west":"test";c.x=-5;c.y=1;c.ordinal=0;PrototypeSave.Data.stageStart=c;PrototypeSave.Data.checkpoint=new CheckpointData();PrototypeSave.Save();RestartStage();
        }
        public void BeginStruggle(PrototypeEnemy attacker)
        {
            if(BossDead||Mode==GameMode.Struggle||Mode==GameMode.Landing)return;captor=attacker;DefeatId=attacker!=null?attacker.GalleryId:"gallery.enemy.BrambleRunner";UnlockGallery(DefeatId);Player.FreezeMotion();Gauge.Begin();SequenceTime=0;settlingStruggle=!Player.Grounded;
            SetMode(GameMode.Landing);if(!settlingStruggle)FindStruggleSpace();Audio.Play("hurt");
        }
        void FindStruggleSpace()
        {
            settlingStruggle=false;
            // A malformed sealed space stays in the existing safe pose instead of teleporting through a door.
            if(!PrototypeStrugglePlacement.TryFind(Player,out struggleDestination)||Vector2.Distance(Player.transform.position,struggleDestination)<.02f)StartStrugglePose();
        }
        void StartStrugglePose(){Player.PrepareStrugglePose();Gauge.Begin();SequenceTime=0;SetMode(GameMode.Struggle);}
        void LandForStruggle()
        {
            if(!settlingStruggle)
            {
                Vector2 from=Player.transform.position,next=Vector2.MoveTowards(from,struggleDestination,3*Time.unscaledDeltaTime);
                if(!PrototypeStrugglePlacement.CanSlide(Player,from,next)){StartStrugglePose();return;}
                Player.SetStrugglePosition(next);if(Vector2.Distance(next,struggleDestination)<.02f)StartStrugglePose();return;
            }
            // Freeze the rest of the world; settle only the courier down to the first safe solid floor.
            Vector2 pos=Player.transform.position;RaycastHit2D? floor=null;foreach(var h in Physics2D.RaycastAll(pos,Vector2.down,40))if(PrototypeStrugglePlacement.Solid(h.collider)&&h.point.y<=pos.y-.2f){floor=h;break;}
            float y=floor.HasValue?floor.Value.point.y+.72f:pos.y-40;Vector2 nextPosition=new Vector2(pos.x,Mathf.MoveTowards(pos.y,y,7*Time.unscaledDeltaTime));
            var body=Player.GetComponent<CapsuleCollider2D>();
            foreach(var h in Physics2D.BoxCastAll(pos+body.offset,body.size-Vector2.one*.04f,0,Vector2.down,Mathf.Max(0,pos.y-nextPosition.y)))
            {
                if(h.collider.GetComponent<PrototypeHazard>()!=null){BeginDefeat("gallery.trap.thorns");return;}
                var trap=h.collider.GetComponentInParent<PrototypeStageHazard>();if(trap!=null&&trap.InstantLethal){BeginDefeat(trap.DefeatId);return;}
            }
            Player.SetStrugglePosition(nextPosition);
            if(nextPosition.y< -7){BeginDefeat("gallery.trap.fall");return;}
            if(floor.HasValue&&Mathf.Abs(nextPosition.y-y)<.02f)FindStruggleSpace();
        }
        public void BeginDefeat(string id)
        {
            if(BossDead||Mode==GameMode.Defeat||Mode==GameMode.MainMenu||Mode==GameMode.WorldMap)return;DefeatId=id;UnlockGallery(id);Player.FreezeMotion();GalleryReplay=false;DefeatPage=-1;SequenceTime=0;clickReady=false;SetMode(GameMode.Defeat);Audio.Play("defeat");
        }
        void UnlockGallery(string id){if(PrototypeSave.UnlockGallery(id))NewGallery.Add(id);}
        public void ReplayGallery(string id){DefeatId=id;GalleryReplay=true;DefeatPage=-1;SequenceTime=0;ReplaySection=id.Contains("trap")?1:0;SetMode(GameMode.Defeat);}
        public void SelectIllustration(int index){ReplaySection=2;DefeatPage=Mathf.Clamp(index,0,1);SequenceTime=0;} public void SelectReplay(int section){ReplaySection=section;DefeatPage=section==2?0:-1;SequenceTime=0;}
        public void AdvanceDefeat(){if(GalleryReplay)return;if(DefeatPage<1){DefeatPage++;SequenceTime=0;}else FinishDefeat();}
        public void FinishDefeat(){if(GalleryReplay){GalleryReplay=false;SetMode(GameMode.Gallery);}else RestartStage();}
        public void RegisterBoss(PrototypeEnemy b){Boss=b;}
        public void BossDefeated(){BossDead=true;PrototypeSave.Data.forestComplete=true;PrototypeSave.Data.checkpoint=new CheckpointData();PrototypeSave.Data.stageStart=new CheckpointData();PrototypeSave.Save();SetMode(GameMode.Exit);Audio.Play("clear");ImportedEffects.Play("celebrate",(Vector2)Player.transform.position+Vector2.up*2,.6f,3,null,true);}
        public void ShowMessage(string s,float seconds){Message=s;MessageUntil=Time.unscaledTime+seconds;}
        public void Learn(string id){if(!PrototypeSave.Data.tutorials.Contains(id))PrototypeSave.Data.tutorials.Add(id);}
        public void Critical(Vector2 p){Effects.Critical(p);}
    }
}
