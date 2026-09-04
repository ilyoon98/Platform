using System;
using System.Collections.Generic;
using UnityEngine;
namespace ForestGunPrototype
{
    // The first five stable slots retain compatibility with existing progress; additional entries append.
    public static class PrototypeCatalog
    {
        public const int Melee=4;public const string Stage="stage.prototype.00";
        static WeaponDefinition[] entries;
        static WeaponDefinition[] Entries
        {
            get
            {
                if(entries!=null)return entries;var library=Resources.Load<PrototypeWeaponLibrary>("Stage00Weapons");
                if(library!=null&&ValidLibrary(library.weapons)){entries=library.weapons;return entries;}
                entries=Defaults();return entries;
            }
        }
        public static bool ValidLibrary(WeaponDefinition[] list)
        {
            if(list==null||list.Length<5)return false;string[] required={"pistol","shotgun","smg","sniper","melee"};var ids=new HashSet<string>();
            for(int i=0;i<list.Length;i++){var w=list[i];if(w==null||string.IsNullOrEmpty(w.id)||!ids.Add(w.id)||(i<5&&w.id!=required[i])||w.shotInterval<=0||w.range<=0||(i!=Melee&&(w.magazineSize<=0||w.maxAmmo<=0||w.reloadTime<=0)))return false;}
            return true;
        }
        public static int Count=>Entries.Length;
        public static string[] Names {get{var a=new string[Count];for(int i=0;i<Count;i++)a[i]=Entries[i].shortName;return a;}}
        public static int[] Magazines {get{var a=new int[Count];for(int i=0;i<Count;i++)a[i]=Entries[i].magazineSize;return a;}}
        public static int[] Reserves {get{var a=new int[Count];for(int i=0;i<Count;i++)a[i]=Entries[i].maxAmmo;return a;}}
        public static string ModelId(int family,int model)=>"weapon."+Entries[family].id+".mk"+model;
        public static int Capacity(int family,int model)=>family==Melee?0:Entries[family].magazineSize+(family==1?0:Mathf.Max(0,model-1)*(family==2?3:1));
        public static List<WeaponDefinition> CreateDefinitions(){var list=new List<WeaponDefinition>();foreach(var w in Entries)list.Add(JsonUtility.FromJson<WeaponDefinition>(JsonUtility.ToJson(w)));return list;}
        public static int Fallback(int current,bool[] owned,int[] magazines,int[] reserves)
        {
            for(int i=current+1;i<owned.Length;i++)if(i!=Melee&&owned[i]&&magazines[i]+reserves[i]>0)return i;
            for(int i=owned.Length-1;i>=0;i--)if(i!=Melee&&owned[i]&&magazines[i]+reserves[i]>0)return i;
            return Melee;
        }
        public static WeaponDefinition[] Defaults()=>new[]{
            new WeaponDefinition{id="pistol",name="전령의 권총",shortName="권총",color=new Color(.94f,.79f,.39f),damage=20,shotInterval=.25f,pellets=1,spreadDegrees=1.2f,magazineSize=12,maxAmmo=120,reloadTime=1.15f,range=22},
            new WeaponDefinition{id="shotgun",name="나무껍질 산탄총",shortName="산탄총",color=new Color(.89f,.47f,.3f),damage=10,shotInterval=.72f,pellets=8,spreadDegrees=9,magazineSize=6,maxAmmo=48,reloadTime=.45f,range=11},
            new WeaponDefinition{id="smg",name="반딧불 기관단총",shortName="기관단총",color=new Color(.46f,.83f,.7f),damage=8,shotInterval=.09f,pellets=1,spreadDegrees=2.8f,magazineSize=30,maxAmmo=240,reloadTime=1.55f,range=19},
            new WeaponDefinition{id="sniper",name="달가시 저격총",shortName="저격총",color=new Color(.62f,.72f,.96f),damage=60,shotInterval=.85f,pellets=1,spreadDegrees=.3f,magazineSize=5,maxAmmo=35,reloadTime=1.85f,range=32,pierce=2},
            new WeaponDefinition{id="melee",name="전령의 단검",shortName="근접",color=new Color(.78f,.87f,.84f),damage=28,shotInterval=.38f,pellets=1,range=1.8f}
        };
    }
}
