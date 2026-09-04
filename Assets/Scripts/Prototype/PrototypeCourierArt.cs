using System;
using UnityEngine;

namespace ForestGunPrototype
{
    public sealed class PrototypeCourierArt : ScriptableObject
    {
        [Serializable] public sealed class Frame { public Mesh mesh, legs; }
        [Serializable] public sealed class Action
        {
            public string id; public float fps; public bool loop; public Material material; public Frame[] frames;
        }
        [Serializable] public sealed class Part { public string id; public Mesh mesh; public Material material; }
        public Action[] actions; public Part[] parts;
        public Action Find(string id)=>Array.Find(actions,a=>a.id==id);
        public Part FindPart(string id)=>Array.Find(parts,p=>p.id==id);
        public int FrameCount { get { int n=0;foreach(var a in actions)n+=a.frames.Length;return n; } }
        static PrototypeCourierArt current;
        public static PrototypeCourierArt Current=>current!=null?current:current=Resources.Load<PrototypeCourierArt>("ForestCourierCharacter");
    }
}
