using System.Collections.Generic;
using UnityEngine;
namespace ForestGunPrototype
{
    public sealed partial class PrototypeGame
    {
        void BuildStage()
        {
            stageRoot=new GameObject("Stage 00 · "+AreaId);var before=new HashSet<GameObject>();foreach(var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))before.Add(t.gameObject);spawns.Clear();
            PrototypeScenery.Build();var terrain=new GameObject("Terrain").transform;
            bool safe=AreaId.StartsWith("safe");
            if(safe)
            {
                AreaBounds=new Rect(-10,-3,34,15);AddGround(terrain,-10,24);Wall(terrain,-10);Wall(terrain,24);
                bool second=AreaId=="safe.2";PrototypeCheckpoint.Create(new Vector2(7,1.25f),second?2:1);
                PrototypePortal.Create(new Vector2(-5,.8f),second?"field.east":"field.west",new Vector2(second?91:33,.8f),"필드로 나가기");
                PrototypeStageLabel.Create(new Vector2(7,4.2f),second?"CP 02 / SAFE ROOM":"CP 01 / SAFE ROOM");
            }
            else if(AreaId=="test")
            {AreaBounds=new Rect(-10,-3,34,15);AddGround(terrain,-10,24);Wall(terrain,-10);Wall(terrain,24);PrototypeStageLabel.Create(new Vector2(7,4),"STAGE TRANSFER TEST / RETURN VIA MAP");}
            else if(AreaId=="field.west")
            {
                AreaBounds=new Rect(-10,-3,81,15);AddGround(terrain,-10,71);Wall(terrain,-10);Wall(terrain,71);
                PrototypeStageLabel.Create(new Vector2(2,4.2f),"00 / FIELD KIT");PrototypeStageLabel.Create(new Vector2(23,4.2f),"01 / WEAPON MODELS");PrototypeStageLabel.Create(new Vector2(52,5.5f),"02 / ARENA");
                var ceiling=PrototypeArt.Block("Low Ceiling",terrain,new Vector2(10,1.3f),new Vector2(2.7f,.35f),new Color(.3f,.4f,.3f),2,true);PrototypePlatformVisual.Ledge(ceiling);
                for(int i=0;i<4;i++){PrototypePickup.CreateWeapon(new Vector2(-1+i*2.1f,.85f),i,Color.white);PrototypePickup.CreateAmmo(new Vector2(-.3f+i*2.1f,.65f),i,PrototypeCatalog.Reserves[i]/2);}
                PrototypePickup.CreateWeapon(new Vector2(17,.85f),0,Color.white,3);PrototypePickup.CreateWeapon(new Vector2(20,.85f),0,Color.white,2);PrototypePickup.CreateWeapon(new Vector2(24,.85f),1,Color.white,2);
                PrototypePickup.CreateWeapon(new Vector2(27,.85f),2,Color.white,2);PrototypePickup.CreateWeapon(new Vector2(29,.85f),3,Color.white,2);
                PrototypePortal.Create(new Vector2(34,.8f),"safe.1",new Vector2(-3,.8f),"첫 번째 등불 방");
                PrototypePickup.CreateSupply(new Vector2(39,.65f),true);PrototypePickup.CreateAmmo(new Vector2(41,.65f),1,20);
                AddSpawn(EnemyKind.BrambleRunner,14,.8f);AddSpawn(EnemyKind.SporeShooter,26,.8f);AddSpawn(EnemyKind.LanternMoth,38,4);
                leftGate=Gate(42);rightGate=Gate(65);PrototypeArenaSwitch.Create(new Vector2(67,.8f));
                PrototypePortal.Create(new Vector2(70,.8f),"field.east",new Vector2(74,.8f),"승강기 구역으로");
                Ledge(terrain,new Vector2(51,2.3f),4);Ledge(terrain,new Vector2(59,3.2f),3);
            }
            else
            {
                AreaBounds=new Rect(70,-3,92,17);AddGround(terrain,70,126);AddGround(terrain,130,162);Wall(terrain,70);Wall(terrain,162);
                PrototypePortal.Create(new Vector2(73,.8f),"field.west",new Vector2(66,.8f),"훈련 숲으로");
                PrototypeStageLabel.Create(new Vector2(82,7),"03 / LIFTS");
                PrototypeLift.Create(new Vector2(81,.12f),new Vector2(81,4.3f),false);Ledge(terrain,new Vector2(86,4.3f),5);
                PrototypePortal.Create(new Vector2(92,.8f),"safe.2",new Vector2(-3,.8f),"두 번째 등불 방");
                PrototypeLift.Create(new Vector2(99,.12f),new Vector2(99,5.3f),true);Ledge(terrain,new Vector2(104,5.3f),4);
                PrototypeStageLabel.Create(new Vector2(114,6.2f),"04 / HAZARDS");
                PrototypeStageHazard.Create(new Vector2(107,.8f),StageHazardKind.Periodic);PrototypeStageHazard.Create(new Vector2(112,.8f),StageHazardKind.Arrow);
                PrototypeStageHazard.Create(new Vector2(117,3.5f),StageHazardKind.Log);PrototypeStageHazard.Create(new Vector2(122,.55f),StageHazardKind.Mist);
                PrototypeStageHazard.Create(new Vector2(119.5f,3.5f),StageHazardKind.Crusher);
                PrototypeHazard.CreateSpikes(new Vector2(133,.16f),new Vector2(2.2f,.28f),999);
                PrototypePickup.CreateWeapon(new Vector2(88,5.2f),1,Color.white,4);PrototypePickup.CreateWeapon(new Vector2(105,6.2f),3,Color.white,3);
                foreach(int i in new[]{0,1,2,3})PrototypePickup.CreateAmmo(new Vector2(135+i*.65f,.65f),i,PrototypeCatalog.Reserves[i]/2);
                PrototypePickup.CreateSupply(new Vector2(136,.7f),true);AddSpawn(EnemyKind.BrambleRunner,89,.8f);AddSpawn(EnemyKind.SporeShooter,104,.8f);AddSpawn(EnemyKind.LanternMoth,121,4);
                AddSpawn(EnemyKind.ForestGuardian,154,1.8f);bossGate=Gate(138);Ledge(terrain,new Vector2(148,2.5f),4);
            }
            Player=PrototypePlayer.Create(new Vector2(-5,.8f));if(liveTransfer!=null)Player.Restore(liveTransfer,false);Follow.SetTarget(Player.transform);
            foreach(var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))if(t.parent==null&&!before.Contains(t.gameObject)&&t.gameObject!=stageRoot)t.SetParent(stageRoot.transform,true);
        }
        void AddSpawn(EnemyKind kind,float x,float y,int room=0){spawns.Add(new SpawnPoint{kind=kind,p=new Vector2(x,y),room=room});}
        void SpawnNearby(){foreach(var s in spawns)if(!s.spawned&&Mathf.Abs(Player.transform.position.x-s.p.x)<48){s.spawned=true;var e=PrototypeEnemy.Create(s.kind,s.p,s.room);e.transform.SetParent(stageRoot.transform,true);}}
        public void RestartArena(){if(RoomLocked)return;roomCleared=false;BeginArena();}
        void BeginArena()
        {
            RoomLocked=true;leftGate.SetActive(true);rightGate.SetActive(true);
            if(Player.transform.position.x>64)Player.transform.position=new Vector2(64,.8f);
            foreach(var p in new[]{new Vector2(49,.8f),new Vector2(55,4),new Vector2(59,.8f)}){var e=PrototypeEnemy.Create(p.y>2?EnemyKind.LanternMoth:p.x<50?EnemyKind.SporeShooter:EnemyKind.BrambleRunner,p,1);e.transform.SetParent(stageRoot.transform);}
            ShowMessage("봉쇄 구역 · 적을 처치하면 문이 열립니다",2.5f);
        }
        void UpdateRoom()
        {
            if(AreaId!="field.west")return;
            if(!RoomLocked&&!roomCleared&&Player.transform.position.x>43&&Player.transform.position.x<65)BeginArena();
            if(!RoomLocked)return;foreach(var e in FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None))if(e.Room==1&&e.IsAlive)return;
            RoomLocked=false;roomCleared=true;leftGate.SetActive(false);rightGate.SetActive(false);ShowMessage("길이 열렸습니다 · 출구 장치로 재도전",2);Audio.Play("checkpoint");
        }
        GameObject Gate(float x){var g=PrototypeArt.Block("Root Gate",null,new Vector2(x,4),new Vector2(.55f,8),new Color(.49f,.33f,.26f),9,true);g.SetActive(false);g.transform.SetParent(stageRoot.transform);return g;}
        void Wall(Transform t,float x){PrototypeArt.Block("Area Boundary",t,new Vector2(x,4),new Vector2(.5f,15),new Color(.13f,.24f,.22f),0,true);}
        void Ledge(Transform t,Vector2 p,float width){var l=PrototypeArt.Block("Root Ledge",t,p,new Vector2(width,.4f),new Color(.16f,.25f,.22f),2,true);if(!PrototypePlatformVisual.Ledge(l))PrototypeScenery.DressLedge(l);}
        void AddGround(Transform parent,float a,float b){var e=PrototypeArt.Block("Earth",parent,new Vector2((a+b)/2,-2),new Vector2(b-a,4),new Color(.095f,.145f,.15f),0,true);bool modeled=PrototypePlatformVisual.Ground(parent,a,b);if(modeled)e.GetComponent<SpriteRenderer>().enabled=false;PrototypeScenery.DressGround(parent,a,b,modeled);}
    }
    public sealed class PrototypeArenaSwitch:PrototypeInteraction
    {
        public override int Priority=>1;public override string DisplayName=>"봉쇄 구역 재도전";public override bool Useful(PrototypePlayer p)=>!PrototypeGame.Instance.RoomLocked;
        public override void Use(PrototypePlayer p)=>PrototypeGame.Instance.RestartArena();
        public static void Create(Vector2 pos){var go=PrototypeArt.Block("Arena rematch",null,pos,new Vector2(.45f,.9f),new Color(.74f,.57f,.3f),8);go.AddComponent<PrototypeArenaSwitch>();}
    }
}
