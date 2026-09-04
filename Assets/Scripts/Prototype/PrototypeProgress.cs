using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
namespace ForestGunPrototype
{
    public enum GameMode { MainMenu, WorldMap, Playing, WeaponWheel, Paused, Struggle, Defeat, BossIntro, Exit, Result, Gallery, Settings, Arsenal, Transition, Landing }
    [Serializable] public sealed class ProgressData
    {
        public int schemaVersion=2;
        public bool started,forestComplete;
        public string activeStageId=PrototypeCatalog.Stage;
        public int[] models=new int[PrototypeCatalog.Count],safeReserve=new int[PrototypeCatalog.Count],safeMagazine=new int[PrototypeCatalog.Count],revisions=new int[PrototypeCatalog.Count];
        public List<string> acquiredModels=new List<string>(),gallery=new List<string>(),tutorials=new List<string>();
        public CheckpointData checkpoint=new CheckpointData(),stageStart=new CheckpointData();
    }
    [Serializable] public sealed class CheckpointData
    {
        public bool valid;
        public string stageId=PrototypeCatalog.Stage,areaId="field.west",id="";
        public int ordinal,activeWeapon=PrototypeCatalog.Melee;
        public float x=-5,y=1,health=100,facing=1;
        public int[] models=new int[PrototypeCatalog.Count],magazines=new int[PrototypeCatalog.Count],reserves=new int[PrototypeCatalog.Count],revisions=new int[PrototypeCatalog.Count];
    }
    [Serializable] public sealed class PrototypeSettings
    {
        public float master=.7f,music=.45f,effects=.8f,shake=.65f,flash=.5f,uiScale=1,sensitivity=1;
        public bool toggleRun;public int debris=1;
        public int[] keys={(int)Key.A,(int)Key.D,(int)Key.LeftShift,(int)Key.Space,(int)Key.S,(int)Key.Space,(int)Key.E,(int)Key.R,(int)Key.Q};
    }
    public static class PrototypeSave
    {
        public static string StorageDirectory;
        public static ProgressData Data=new ProgressData();public static PrototypeSettings Settings=new PrototypeSettings();
        public static string Notice="";public static float SavedAt=-100;public static bool Pending;
        public static string DirectoryPath=>StorageDirectory??Path.Combine(Application.persistentDataPath,"ForestCourier");
        static bool ArrayValid(int[] a,int limit=int.MaxValue){if(a==null||a.Length!=PrototypeCatalog.Count)return false;foreach(int n in a)if(n<0||n>limit)return false;return true;}
        public static bool SnapshotValid(CheckpointData c)=>c!=null&&(!c.valid||(c.stageId==PrototypeCatalog.Stage||c.stageId=="stage.prototype.test")&&!string.IsNullOrEmpty(c.areaId)&&!string.IsNullOrEmpty(c.id)&&c.ordinal>=0&&c.activeWeapon>=0&&c.activeWeapon<PrototypeCatalog.Count&&float.IsFinite(c.x)&&float.IsFinite(c.y)&&float.IsFinite(c.health)&&c.health>0&&c.health<=100&&ArrayValid(c.models,4)&&ArrayValid(c.magazines)&&ArrayValid(c.reserves)&&ArrayValid(c.revisions));
        public static bool Valid(ProgressData d)=>d!=null&&d.schemaVersion==2&&ArrayValid(d.models,4)&&ArrayValid(d.safeReserve)&&ArrayValid(d.safeMagazine)&&ArrayValid(d.revisions)&&d.acquiredModels!=null&&d.gallery!=null&&d.tutorials!=null&&SnapshotValid(d.checkpoint)&&SnapshotValid(d.stageStart);
        static int[] Expand(int[] a){var b=new int[PrototypeCatalog.Count];if(a!=null)Array.Copy(a,b,Math.Min(a.Length,b.Length));return b;}
        static void ExpandSnapshot(CheckpointData c){if(c==null)return;c.models=Expand(c.models);c.magazines=Expand(c.magazines);c.reserves=Expand(c.reserves);c.revisions=Expand(c.revisions);}
        public static ProgressData Migrate(ProgressData d)
        {
            if(d==null)return null;if(d.schemaVersion==2){if(d.models!=null&&d.models.Length>=5&&d.models.Length<PrototypeCatalog.Count&&d.safeReserve!=null&&d.safeReserve.Length==d.models.Length&&d.safeMagazine!=null&&d.safeMagazine.Length==d.models.Length&&d.revisions!=null&&d.revisions.Length==d.models.Length){d.models=Expand(d.models);d.safeReserve=Expand(d.safeReserve);d.safeMagazine=Expand(d.safeMagazine);d.revisions=Expand(d.revisions);ExpandSnapshot(d.checkpoint);ExpandSnapshot(d.stageStart);}return d;}if(d.schemaVersion!=1)return d;
            if(d.models==null||d.models.Length!=4||d.safeReserve==null||d.safeReserve.Length!=4)return null;
            d.models=Expand(d.models);d.safeReserve=Expand(d.safeReserve);d.safeMagazine=new int[PrototypeCatalog.Count];d.revisions=new int[PrototypeCatalog.Count];d.acquiredModels=new List<string>();
            for(int i=0;i<4;i++)if(d.models[i]>0){d.acquiredModels.Add(PrototypeCatalog.ModelId(i,d.models[i]));d.revisions[i]=1;d.safeMagazine[i]=PrototypeCatalog.Capacity(i,d.models[i]);}
            // The old forest has a different topology. Preserve its exact ammo as the stage-00 entry snapshot.
            var old=d.checkpoint;var start=new CheckpointData{valid=d.started,id="start.migrated"};
            start.models=(int[])d.models.Clone();start.revisions=(int[])d.revisions.Clone();start.magazines=old!=null&&old.valid?Expand(old.magazines):(int[])d.safeMagazine.Clone();start.reserves=old!=null&&old.valid?Expand(old.reserves):(int[])d.safeReserve.Clone();start.activeWeapon=old!=null&&old.valid?Mathf.Clamp(old.activeWeapon,0,3):PrototypeCatalog.Melee;
            d.stageStart=start;d.checkpoint=new CheckpointData();d.schemaVersion=2;d.activeStageId=PrototypeCatalog.Stage;return d;
        }
        static bool TryRead(string path,out ProgressData d)
        {
            d=null;try{if(!File.Exists(path))return false;d=Migrate(JsonUtility.FromJson<ProgressData>(File.ReadAllText(path)));return Valid(d);}catch(Exception e)when(e is IOException||e is ArgumentException||e is UnauthorizedAccessException){return false;}
        }
        public static void Load()
        {
            Notice="";string path=Path.Combine(DirectoryPath,"progress.json");ProgressData d;
            if(TryRead(path,out d))Data=d;
            else if(TryRead(path+".bak",out d)){Data=d;Notice="이전 정상 저장을 복구했습니다.";}
            else{Data=new ProgressData();if(File.Exists(path))Notice="저장 파일을 읽지 못했습니다. 원본을 보존하고 새 진행을 준비했습니다.";}
            try{string p=Path.Combine(DirectoryPath,"settings.json");if(File.Exists(p)){var s=JsonUtility.FromJson<PrototypeSettings>(File.ReadAllText(p));if(s!=null&&s.keys!=null&&s.keys.Length==9){Settings=s;Settings.uiScale=Mathf.Clamp(s.uiScale,.8f,1.4f);if(s.keys[5]==(int)Key.W)s.keys[5]=(int)Key.Space;}}}catch(Exception e)when(e is IOException||e is ArgumentException||e is UnauthorizedAccessException){Settings=new PrototypeSettings();}
        }
        public static bool Save()
        {
            Pending=true;try
            {
                Directory.CreateDirectory(DirectoryPath);string path=Path.Combine(DirectoryPath,"progress.json"),temp=path+".tmp";
                File.WriteAllText(temp,JsonUtility.ToJson(Data,true));ProgressData verified;if(!TryRead(temp,out verified))throw new IOException("Progress validation failed");
                if(File.Exists(path)){if(!TryRead(path,out verified)){File.Copy(path,path+".corrupt-"+DateTime.UtcNow.Ticks,true);File.Replace(temp,path,null);}else File.Replace(temp,path,path+".bak");}else{File.Move(temp,path);File.Copy(path,path+".bak",true);}
                SavedAt=Time.unscaledTime;Notice="";Pending=false;return true;
            }catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){Notice="저장 실패 · 설정에서 저장 재시도";Debug.LogWarning(e.Message);return false;}
        }
        public static void SaveSettings(){try{Directory.CreateDirectory(DirectoryPath);File.WriteAllText(Path.Combine(DirectoryPath,"settings.json"),JsonUtility.ToJson(Settings,true));}catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){Notice="설정을 저장하지 못했습니다.";}}
        public static bool UnlockGallery(string id){if(Data.gallery.Contains(id))return false;Data.gallery.Add(id);Save();return true;}
        public static void ResetProgress(){Data=new ProgressData();if(Save())Save();}
    }
    public enum GameAction { Left, Right, Run, Jump, Crouch, Struggle, Interact, Reload, Wheel }
    public static class PrototypeInput
    {
        static int blockedFrame=-1;
        public static void ConsumeTransition(){blockedFrame=Time.frameCount;}
        public static bool Held(GameAction a){var k=Keyboard.current;return Time.frameCount>blockedFrame&&k!=null&&k[(Key)PrototypeSave.Settings.keys[(int)a]].isPressed;}
        public static bool Down(GameAction a){var k=Keyboard.current;return Time.frameCount>blockedFrame&&k!=null&&k[(Key)PrototypeSave.Settings.keys[(int)a]].wasPressedThisFrame;}
        public static string Label(GameAction a)=>((Key)PrototypeSave.Settings.keys[(int)a]).ToString().Replace("Left","").Replace("RightShift","Shift");
        public static bool Bind(int action,Key key)
        {
            for(int i=0;i<SettingsLength;i++)if(i!=action&&PrototypeSave.Settings.keys[i]==(int)key&&!((action==3&&i==5)||(action==5&&i==3)))return false;
            PrototypeSave.Settings.keys[action]=(int)key;return true;
        }
        static int SettingsLength=>PrototypeSave.Settings.keys.Length;
    }
    public sealed class StruggleGauge
    {
        public int Value{get;private set;}public float TickElapsed{get;private set;}public bool Escaped=>Value>=100;public bool Failed=>Value<=0;
        public void Begin(){Value=50;TickElapsed=0;}
        public void Press(){if(!Escaped&&!Failed)Value=Math.Min(100,Value+10);}
        public void Advance(float seconds){if(Escaped||Failed)return;TickElapsed+=Mathf.Max(0,seconds);while(TickElapsed>=1&&Value>0){TickElapsed-=1;Value=Math.Max(0,Value-10);}}
    }
}
