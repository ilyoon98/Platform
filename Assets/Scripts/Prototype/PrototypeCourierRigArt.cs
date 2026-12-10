using System;
using UnityEngine;

namespace ForestGunPrototype
{
    public sealed class PrototypeCourierRigArt : ScriptableObject
    {
        [Serializable] public sealed class Anchor { public string id; public Vector2 point; }
        [Serializable] public sealed class Item
        {
            public string id,file; public Sprite sprite; public Anchor[] anchors;
            public Vector2 At(string name)=>Array.Find(anchors,a=>a.id==name).point;
        }
        public Item[] items;
        [Serializable] public sealed class Clip
        { public string id;public float fps;public bool loop;public Vector2 origin;public string[] frames; }
        public Clip[] clips;
        public Clip FindClip(string id)=>clips==null?null:Array.Find(clips,c=>c.id==id);
        public Material partMaterial,compositeMaterial;
        public Item Find(string id)=>Array.Find(items,i=>i.id==id);
        static PrototypeCourierRigArt sd;
        public static PrototypeCourierRigArt SD=>sd!=null?sd:sd=Resources.Load<PrototypeCourierRigArt>("ForestCourierRigSD");
        public static string WeaponId(int slot)=>slot==0?"pistol":slot==1?"shotgun":slot==2?"smg":"sniper";
        public const float PixelsPerUnit=474f/1.65f;
        public static float BodyScale(string id)=>id.StartsWith("run_")?1.18f:1;
        public static Vector2 BodyAnchor(Item body,string anchor,Vector2 origin)=>origin+(body.At(anchor)-origin)*BodyScale(body.id);
    }
}
