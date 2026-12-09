using System.Collections.Generic;
using UnityEngine;
namespace ForestGunPrototype
{
    public sealed partial class PrototypeGame
    {
        internal const float FirstBrambleX = 6.4f;
        internal const float LowPassageX = 10f;
        internal const float EastCheckpointEntranceX = 102.4f;
        internal const float EastCheckpointReturnX = 103.55f;
        internal const float GapWestEdge = 126f;
        internal const float GapEastEdge = 129f;
        internal const float EastThornsX = 133f;
        internal int ArenaEnemiesRemaining { get; private set; }

        internal string StageTutorial()
        {
            float x = Player.transform.position.x;
            var seen = PrototypeSave.Data.tutorials;
            if (AreaId == "field.west")
            {
                if (x < FirstBrambleX && !seen.Contains("move")) return "move";
                if (x < LowPassageX - 1.8f && !Player.Melee && !seen.Contains("shoot")) return "shoot";
                if (x < 4 && !seen.Contains("run")) return "run";
                if (x >= LowPassageX - 2.5f && x <= LowPassageX + 1.75f && !seen.Contains("crouch")) return "crouch";
                if (x >= 12 && x < 20 && Player.UnlockedWeapons[1] && !seen.Contains("wheel")) return "wheel";
                if (x >= 17.5f && x < 22.5f && !seen.Contains("jump")) return "jump";
                if (x >= 14 && x < 19 && !seen.Contains("slide")) return "slide";
            }
            if (AreaId == "field.east" && x >= GapWestEdge - 2.7f && x <= GapEastEdge && !seen.Contains("gap")) return "gap";
            if (AreaId == "field.east" && Player.Grounded && x >= GapEastEdge && x < EastThornsX - 1.1f && !seen.Contains("thorns")) return "thorns";
            if ((AreaId == "field.west" || AreaId == "field.east") && !Player.Melee &&
                Player.ActiveAmmo <= 3 && Player.ActiveReserve > 0 && !Player.Reloading && !seen.Contains("reload")) return "reload";
            return null;
        }

        void BuildStage()
        {
            stageRoot=new GameObject("Stage 00 · "+AreaId);var before=new HashSet<GameObject>();foreach(var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))before.Add(t.gameObject);spawns.Clear();
            PrototypeScenery.Build();var terrain=new GameObject("Terrain").transform;
            bool safe=AreaId.StartsWith("safe");
            if(safe)
            {
                AreaBounds=new Rect(-10,-3,34,15);AddGround(terrain,-10,24);Wall(terrain,-10);Wall(terrain,24);
                bool second=AreaId=="safe.2";PrototypeCheckpoint.Create(new Vector2(7,1.25f),second?2:1);
                PrototypePortal.Create(new Vector2(-5,.8f),second?"field.east":"field.west",new Vector2(second?EastCheckpointReturnX:33,.8f),"필드로 나가기");
                PrototypeStageLabel.Create(new Vector2(7,4.2f),second?"CP 02 / SAFE ROOM":"CP 01 / SAFE ROOM");
                if(second)
                {
                    PrototypePickup.CreateAmmo(new Vector2(10.2f,.65f),1,12);
                    PrototypePickup.CreateAmmo(new Vector2(12.6f,.65f),2,60);
                }
            }
            else if(AreaId=="test")
            {AreaBounds=new Rect(-10,-3,34,15);AddGround(terrain,-10,24);Wall(terrain,-10);Wall(terrain,24);PrototypeStageLabel.Create(new Vector2(7,4),"STAGE TRANSFER TEST / RETURN VIA MAP");}
            else if(AreaId=="field.west") BuildWestField(terrain);
            else BuildEastField(terrain);
            Player=PrototypePlayer.Create(new Vector2(-5,.8f));if(liveTransfer!=null)Player.Restore(liveTransfer,false);Follow.SetTarget(Player.transform);
            foreach(var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))if(t.parent==null&&!before.Contains(t.gameObject)&&t.gameObject!=stageRoot)t.SetParent(stageRoot.transform,true);
        }

        void BuildWestField(Transform terrain)
        {
            AreaBounds = new Rect(-10, -3, 81, 15);
            AddGround(terrain, -10, 71);
            Wall(terrain, -10);
            Wall(terrain, 71);

            PrototypePickup.CreateWeapon(new Vector2(-1, .85f), 0, Color.white);
            PrototypePickup.CreateAmmo(new Vector2(1.4f, .65f), 0, 24);
            AddSpawn(EnemyKind.BrambleRunner, FirstBrambleX, .8f);
            var ceiling = PrototypeArt.Block("Low Ceiling", terrain, new Vector2(LowPassageX, 1.3f),
                new Vector2(2.7f, .35f), new Color(.3f, .4f, .3f), 2, true);
            PrototypePlatformVisual.Ledge(ceiling);

            PrototypePickup.CreateWeapon(new Vector2(13.7f, .85f), 1, Color.white);
            PrototypePickup.CreateAmmo(new Vector2(16, .65f), 1, 12);
            Ledge(terrain, new Vector2(20, 1.65f), 2.6f);
            PrototypePickup.CreateWeapon(new Vector2(20, 2.7f), 0, Color.white, 2);
            AddSpawn(EnemyKind.SporeShooter, 25.8f, .8f);
            PrototypePickup.CreateWeapon(new Vector2(29.1f, .85f), 2, Color.white);
            PrototypePickup.CreateAmmo(new Vector2(31.5f, .65f), 2, 60);

            PrototypePortal.Create(new Vector2(34, .8f), "safe.1", new Vector2(-3, .8f), "첫 번째 등불 방 · 전투 전 저장");
            Ledge(terrain, new Vector2(37, 1.7f), 2.5f);
            PrototypePickup.CreateWeapon(new Vector2(37, 2.75f), 1, Color.white, 2);
            PrototypePickup.CreateSupply(new Vector2(39, .65f), true);
            PrototypePickup.CreateAmmo(new Vector2(41, .65f), 1, 12);

            leftGate = Gate(42);
            rightGate = Gate(65);
            Ledge(terrain, new Vector2(50.7f, 2.3f), 3.4f);
            Ledge(terrain, new Vector2(54, 1.75f), 1.7f);
            Ledge(terrain, new Vector2(56.5f, 3.2f), 2.5f);
            PrototypePickup.CreateWeapon(new Vector2(50.7f, 3.35f), 2, Color.white, 2);
            PrototypePickup.CreateWeapon(new Vector2(56.5f, 4.25f), 0, Color.white, 3);
            PrototypePickup.CreateWeapon(new Vector2(66.25f, .85f), 3, Color.white);
            PrototypeArenaSwitch.Create(new Vector2(68.25f, .8f));
            PrototypePortal.Create(new Vector2(70, .8f), "field.east", new Vector2(74, .8f), "승강기 구역으로");
        }

        void BuildEastField(Transform terrain)
        {
            AreaBounds = new Rect(70, -3, 92, 17);
            AddGround(terrain, 70, GapWestEdge);
            AddGround(terrain, GapEastEdge, 162, routeSignX: 138.5f);
            Wall(terrain, 70);
            Wall(terrain, 162);
            PrototypePortal.Create(new Vector2(73, .8f), "field.west", new Vector2(66, .8f), "훈련 숲으로");
            PrototypePickup.CreateAmmo(new Vector2(76.5f, .65f), 3, 8);

            // The top of each 0.24-unit lift floor is flush with the ground at its lower stop.
            PrototypeLift.Create(new Vector2(81, -.12f), new Vector2(81, 4.3f), false);
            Ledge(terrain, new Vector2(85.6f, 4.22f), 6);
            PrototypePickup.CreateWeapon(new Vector2(87.6f, 5.35f), 3, Color.white, 2);
            AddSpawn(EnemyKind.BrambleRunner, 90, .8f);
            PrototypeLift.Create(new Vector2(99, -.12f), new Vector2(99, 5.3f), true);
            Ledge(terrain, new Vector2(103.6f, 5.22f), 5);
            PrototypePickup.CreateWeapon(new Vector2(105, 6.35f), 1, Color.white, 4);
            PrototypePortal.Create(new Vector2(EastCheckpointEntranceX, .8f), "safe.2", new Vector2(-3, .8f), "두 번째 등불 방 · 함정 전 저장");

            PrototypeStageHazard.Create(new Vector2(107, .68f), StageHazardKind.Periodic, sawHalfTravel: .85f);
            PrototypeStageHazard.Create(new Vector2(113.65f, .8f), StageHazardKind.Arrow, arrowRange: 4f);
            PrototypeStageHazard.Create(new Vector2(117, 3.5f), StageHazardKind.Log);
            PrototypeStageHazard.Create(new Vector2(120.4f, 3.5f), StageHazardKind.Crusher);
            PrototypeStageHazard.Create(new Vector2(123.45f, .43f), StageHazardKind.Mist, mistWidth: 1.6f);
            PrototypePickup.CreateAmmo(new Vector2(125.3f, .65f), 0, 24);
            PrototypeHazard.CreateSpikes(new Vector2(EastThornsX, .16f), new Vector2(2.2f, .28f), 999);

            PrototypePickup.CreateSupply(new Vector2(135.2f, .7f), true);
            Ledge(terrain, new Vector2(136.4f, 1.8f), 2.4f);
            PrototypePickup.CreateWeapon(new Vector2(136.4f, 2.85f), 3, Color.white, 3);
            PrototypePickup.CreateAmmo(new Vector2(137.6f, .65f), 3, 8);
            AddSpawn(EnemyKind.ForestGuardian, 154, 1.8f);
            bossGate = Gate(138);
            Ledge(terrain, new Vector2(148, 2.5f), 4);
        }
        void AddSpawn(EnemyKind kind,float x,float y,int room=0){spawns.Add(new SpawnPoint{kind=kind,p=new Vector2(x,y),room=room});}
        void SpawnNearby(){foreach(var s in spawns)if(!s.spawned&&Mathf.Abs(Player.transform.position.x-s.p.x)<48){s.spawned=true;var e=PrototypeEnemy.Create(s.kind,s.p,s.room);e.transform.SetParent(stageRoot.transform,true);}}
        public void RestartArena(){if(RoomLocked)return;roomCleared=false;BeginArena();}
        void BeginArena()
        {
            RoomLocked=true;leftGate.SetActive(true);rightGate.SetActive(true);
            if(Player.transform.position.x>64)Player.transform.position=new Vector2(64,.8f);
            ArenaEnemiesRemaining = 0;
            SpawnArenaEnemy(EnemyKind.BrambleRunner, new Vector2(48,.8f));
            SpawnArenaEnemy(EnemyKind.SporeShooter, new Vector2(54,.8f));
            SpawnArenaEnemy(EnemyKind.LanternMoth, new Vector2(60,4));
            ShowMessage("봉쇄 구역 · 적을 처치하면 문이 열립니다",2.5f);
        }
        void SpawnArenaEnemy(EnemyKind kind, Vector2 position)
        {
            var enemy = PrototypeEnemy.Create(kind, position, room: 1);
            enemy.transform.SetParent(stageRoot.transform);
            ArenaEnemiesRemaining++;
        }
        void UpdateRoom()
        {
            if(AreaId!="field.west")return;
            if(!RoomLocked&&!roomCleared&&Player.transform.position.x>43&&Player.transform.position.x<65)BeginArena();
            if(!RoomLocked)return;
            ArenaEnemiesRemaining = 0;
            foreach(var e in FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None))if(e.Room==1&&e.IsAlive)ArenaEnemiesRemaining++;
            if(ArenaEnemiesRemaining>0)return;
            RoomLocked=false;roomCleared=true;leftGate.SetActive(false);rightGate.SetActive(false);ShowMessage("길이 열렸습니다 · 승강기 구역으로",2.4f);Audio.Play("checkpoint");
        }
        GameObject Gate(float x){var g=PrototypeArt.Block("Root Gate",null,new Vector2(x,4),new Vector2(.55f,8),new Color(.49f,.33f,.26f),9,true);g.SetActive(false);g.transform.SetParent(stageRoot.transform);return g;}
        void Wall(Transform t,float x){PrototypeArt.Block("Area Boundary",t,new Vector2(x,4),new Vector2(.5f,15),new Color(.13f,.24f,.22f),0,true);}
        void Ledge(Transform t,Vector2 p,float width){var l=PrototypeArt.Block("Root Ledge",t,p,new Vector2(width,.4f),new Color(.16f,.25f,.22f),2,true);if(!PrototypePlatformVisual.Ledge(l))PrototypeScenery.DressLedge(l);}
        void AddGround(Transform parent,float a,float b,float? routeSignX=null){var e=PrototypeArt.Block("Earth",parent,new Vector2((a+b)/2,-2),new Vector2(b-a,4),new Color(.095f,.145f,.15f),0,true);bool modeled=PrototypePlatformVisual.Ground(parent,a,b,routeSignX);if(modeled)e.GetComponent<SpriteRenderer>().enabled=false;PrototypeScenery.DressGround(parent,a,b,modeled);}
    }
    public sealed class PrototypeArenaSwitch:PrototypeInteraction
    {
        public override int Priority=>1;public override string DisplayName=>"봉쇄 구역 재도전";public override bool Useful(PrototypePlayer p)=>!PrototypeGame.Instance.RoomLocked;
        public override void Use(PrototypePlayer p)=>PrototypeGame.Instance.RestartArena();
        public static void Create(Vector2 pos){var go=PrototypeArt.Block("Arena rematch",null,pos,new Vector2(.45f,.9f),new Color(.74f,.57f,.3f),8);go.AddComponent<PrototypeArenaSwitch>();}
    }
}
