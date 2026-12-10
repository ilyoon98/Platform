using System.Collections.Generic;
using UnityEngine;

namespace ForestGunPrototype
{
    public sealed class PrototypeEffects : MonoBehaviour
    {
        sealed class Particle {public GameObject go;public SpriteRenderer renderer;public Vector2 velocity;public float life,maxLife;}
        sealed class Remains {public GameObject go;public SpriteRenderer renderer;public Transform support;public Vector3 localRest;public long order;public float age,size;}
        const float RemainsSettle=.22f;
        readonly List<Particle> particles=new List<Particle>();readonly List<Remains> corpses=new List<Remains>();long corpseOrder;
        public int ActiveCorpseCount{get{int count=0;foreach(var r in corpses)if(r.go.activeSelf)count++;return count;}}
        public int CorpsePoolCount=>corpses.Count;
        public int CorpseLimit=>PrototypeSave.Settings.debris==0?12:PrototypeSave.Settings.debris==2?48:24;
        public readonly List<Vector3> CriticalPoints=new List<Vector3>();
        public void Burst(Vector2 p,Color color,int count)
        {
            int limit=PrototypeSave.Settings.debris==0?48:PrototypeSave.Settings.debris==2?160:96;
            for(int i=0;i<count;i++)
            {
                Particle part=particles.Find(x=>x.life<=0);
                if(part==null){if(particles.Count>=limit)return;var go=PrototypeArt.Block("Pooled Particle",null,p,Vector2.one*.07f,color,28);part=new Particle{go=go,renderer=PrototypeWorldArt.Fit(go,"PickupGlint",color)};particles.Add(part);}
                part.go.SetActive(true);part.go.transform.position=p;part.renderer.color=color;part.velocity=Random.insideUnitCircle*3+Vector2.up*1.5f;part.life=part.maxLife=Random.Range(.18f,.5f);
            }
        }
        public void Muzzle(Vector2 p,Vector2 d,Color c){PrototypeGame.Instance.ImportedEffects.Play("muzzle",p,.18f,.13f,c);Burst(p,c,2);}
        public void Dust(Vector2 p){PrototypeGame.Instance.ImportedEffects.Play("dust",p,.22f,.6f,new Color(.5f,.61f,.5f,.6f));}
        public void Critical(Vector2 p){CriticalPoints.Add(new Vector3(p.x,p.y,Time.time+.4f));}
        Remains OldestRemains()
        {
            Remains oldest=null,offscreen=null;
            foreach(var r in corpses)
            {
                if(!r.go.activeSelf)continue;
                if(oldest==null||r.order<oldest.order)oldest=r;
                if(!PrototypeGame.Instance.Follow.Visible(r.go.transform.position,.6f)&&(offscreen==null||r.order<offscreen.order))offscreen=r;
            }
            return offscreen??oldest;
        }
        public GameObject Corpse(Vector2 p,Color c,float size)
        {
            while(ActiveCorpseCount>=CorpseLimit)OldestRemains().go.SetActive(false);
            var remains=corpses.Find(r=>!r.go.activeSelf);
            if(remains==null){var go=PrototypeArt.Dot("Pooled fallen remains",null,p,Vector2.one,c,4);remains=new Remains{go=go,renderer=PrototypeWorldArt.Fit(go,"Debris",c)};corpses.Add(remains);}
            Vector2 rest=p;remains.support=null;
            foreach(var hit in Physics2D.RaycastAll(p,Vector2.down,40))
                if(PrototypeStrugglePlacement.Solid(hit.collider)){rest=hit.point+Vector2.up*(.1f*size+.02f);remains.support=hit.collider.transform;break;}
            remains.go.transform.position=rest;remains.age=0;remains.size=size;SettleRemains(remains);remains.renderer.color=new Color(c.r*.7f,c.g*.7f,c.b*.7f);
            remains.localRest=remains.support!=null?remains.support.InverseTransformPoint(rest):(Vector3)rest;remains.order=++corpseOrder;remains.go.SetActive(true);
            PrototypeGame.Instance.ImportedEffects.Play("death",p,.25f*size,.7f,c);Burst(p,c,6);return remains.go;
        }
        void Update()
        {
            foreach(var p in particles){if(p.life<=0)continue;p.life-=Time.deltaTime;if(p.life<=0){p.go.SetActive(false);continue;}p.velocity+=Vector2.down*9*Time.deltaTime;p.go.transform.position+=(Vector3)p.velocity*Time.deltaTime;Color c=p.renderer.color;c.a=p.life/p.maxLife;p.renderer.color=c;}
            CriticalPoints.RemoveAll(p=>p.z<Time.time);
            while(ActiveCorpseCount>CorpseLimit)OldestRemains().go.SetActive(false);
            foreach(var r in corpses)if(r.go.activeSelf){if(r.age<RemainsSettle){r.age+=Time.deltaTime;SettleRemains(r);}if(r.support!=null)r.go.transform.position=r.support.TransformPoint(r.localRest);}
        }
        // Remains splat wide and thin, then settle to their resting shape. The rest position never moves.
        static void SettleRemains(Remains r)
        {
            float t=Mathf.Clamp01(r.age/RemainsSettle),u=t-1,back=1+2.7f*u*u*u+1.7f*u*u;
            r.go.transform.localScale=new Vector3(r.size*Mathf.Lerp(1.35f,.9f,1+u*u*u),r.size*Mathf.LerpUnclamped(.08f,.2f,back),1);
        }
        public void Clear(){foreach(var p in particles){p.life=0;p.go.SetActive(false);}foreach(var r in corpses){r.go.SetActive(false);r.support=null;}CriticalPoints.Clear();}
        void OnDestroy(){foreach(var p in particles)if(p.go!=null)Destroy(p.go);foreach(var r in corpses)if(r.go!=null)Destroy(r.go);}
    }
    public sealed class PrototypeAudio : MonoBehaviour
    {
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();AudioSource effects,music,ui;bool paused;
        void Awake()
        {
            effects=gameObject.AddComponent<AudioSource>();ui=gameObject.AddComponent<AudioSource>();music=gameObject.AddComponent<AudioSource>();
            music.clip=Ambient();music.loop=true;music.Play();
            // Cache combat clips before the first shot; rapid fire does not allocate audio buffers.
            for(int slot=0;slot<4;slot++)clips["shot"+slot]=Gunshot(slot);
        }
        void Update(){var s=PrototypeSave.Settings;effects.volume=s.master*s.effects;music.volume=s.master*s.music;ui.volume=s.master*s.effects;bool now=PrototypeGame.Instance.Mode==GameMode.Paused||PrototypeGame.Instance.Mode==GameMode.Settings;if(now!=paused){paused=now;if(paused){effects.Pause();music.Pause();}else{effects.UnPause();music.UnPause();}}effects.pitch=PrototypeGame.Instance.Mode==GameMode.WeaponWheel?.45f:1;}
        public void Play(string name,float volume=1)
        {
            if(effects==null)return;
            if(!clips.TryGetValue(name,out var clip)){clip=Tone(name);clips[name]=clip;}(name=="tap"?ui:effects).PlayOneShot(clip,volume);
        }
        AudioClip Tone(string name)
        {
            int rate=22050;float duration=name=="clear"?1:name=="checkpoint"?.7f:name=="warn"?.35f:name.StartsWith("shot")?.17f:.14f;
            var data=new float[(int)(rate*duration)];var random=new System.Random(37);
            float hz=name=="critical"?1100:name=="pickup"?880:name=="checkpoint"?660:name=="warn"?180:name=="hurt"?100:name=="shot1"?72:name=="shot3"?65:name=="shot2"?140:220;
            bool noise=name.StartsWith("shot")||name=="hurt"||name=="kill";
            for(int i=0;i<data.Length;i++){float t=i/(float)rate,env=Mathf.Pow(1-t/duration,2);float freq=hz*(name=="checkpoint"||name=="pickup"?1+t*2:1-t*.7f);data[i]=(Mathf.Sin(t*freq*Mathf.PI*2)*.38f+(noise?(float)(random.NextDouble()*2-1)*.6f:0))*env*.55f;}
            var clip=AudioClip.Create(name,data.Length,1,rate,false);clip.SetData(data,0);return clip;
        }
        internal static AudioClip Gunshot(int slot)
        {
            const int rate=22050;
            // HG: crisp report; SG: broad low blast; SMG: short dry snap; SR: crack with a longer tail.
            float duration=slot==0?.19f:slot==1?.38f:slot==2?.075f:.52f;
            float bodyHz=slot==0?165:slot==1?66:slot==2?230:52;
            float decay=slot==0?30:slot==1?14:slot==2?65:10;
            var samples=new float[Mathf.CeilToInt(rate*duration)];var random=new System.Random(731+slot);float low=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate,noise=(float)(random.NextDouble()*2-1);low=Mathf.Lerp(low,noise,.12f);
                float crack=(noise-low)*Mathf.Exp(-t*(slot==2?100:180));
                float body=Mathf.Sin(2*Mathf.PI*bodyHz*(t-.4f*t*t))*Mathf.Exp(-t*decay);
                float tail=(slot==1?low:noise)*Mathf.Exp(-t*(slot==3?18:decay*1.5f));
                float attack=Mathf.Min(1,t/.0008f),release=Mathf.Clamp01((duration-t)/.012f);
                samples[i]=Mathf.Clamp((crack*.48f+body*.32f+tail*.28f)*attack*release,-.9f,.9f);
            }
            var clip=AudioClip.Create("shot"+slot,samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        AudioClip Ambient()
        {
            const int rate=22050,seconds=16;var data=new float[rate*seconds];float[] notes={130.8128f,155.5635f,195.9977f,261.6256f};
            for(int i=0;i<data.Length;i++){float t=i/(float)rate;float envelope=Mathf.Sin(Mathf.PI*t/seconds);float value=0;for(int n=0;n<4;n++)value+=Mathf.Sin(2*Mathf.PI*notes[n]*t)*.018f*(1+Mathf.Sin(t*.7f+n)*.3f);data[i]=value*envelope;}
            var c=AudioClip.Create("Forest ambient",data.Length,1,rate,false);c.SetData(data,0);return c;
        }
        void OnDestroy(){foreach(var c in clips.Values)Destroy(c);if(music!=null&&music.clip!=null)Destroy(music.clip);}
    }
}
