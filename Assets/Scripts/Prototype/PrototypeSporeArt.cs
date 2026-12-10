using System;
using UnityEngine;

namespace ForestGunPrototype
{
    public sealed class PrototypeSporeArt : ScriptableObject
    {
        [Serializable] public sealed class Clip
        {
            public string id;
            public float fps;
            public Material material;
            public Mesh[] frames;
            public float[] frameDurations;
            public int FrameAt(float time,bool loop=true)
            {
                if(frameDurations==null||frameDurations.Length!=frames.Length)
                    return loop?Mathf.FloorToInt(Mathf.Max(0,time)*fps)%frames.Length:Mathf.Clamp(Mathf.FloorToInt(time*fps),0,frames.Length-1);
                float total=0;foreach(float duration in frameDurations)total+=duration;
                float remaining=loop?Mathf.Repeat(time,total):Mathf.Clamp(time,0,total);
                for(int i=0;i<frameDurations.Length;i++)
                {
                    if(remaining<frameDurations[i])return i;
                    remaining-=frameDurations[i];
                }
                return frames.Length-1;
            }
        }
        public Clip[] clips;
        public float proceduralPixelSize;
        public Clip Find(string id)=>Array.Find(clips,c=>c.id==id);
        static PrototypeSporeArt current;
        public static PrototypeSporeArt Current=>current!=null?current:current=Resources.Load<PrototypeSporeArt>("ForestSporeMushroomPixelcore")??Resources.Load<PrototypeSporeArt>("ForestSporeMushroom");
    }
}
