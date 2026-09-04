using System.Collections.Generic;
using UnityEngine;

namespace ForestGunPrototype
{
    public sealed class PrototypeImportedEffects : MonoBehaviour
    {
        sealed class Instance {public string id;public GameObject go;public ParticleSystem[] particles;public float remaining;public bool unscaled;}
        readonly List<Instance> pool=new List<Instance>();
        float nextDust,nextHit;bool paused;
        public int ActiveCount=>pool.FindAll(x=>x.go!=null&&x.go.activeSelf).Count;
        public void Play(string id,Vector2 position,float scale=1,float duration=1.5f,Color? tint=null,bool unscaled=false,Quaternion? rotation=null)
        {
            var prefab=PrototypeImportedAssets.Current?.GetEffect(id);if(prefab==null)return;
            scale*=id=="critical"?3:id=="celebrate"?3.5f:id=="boss"||id=="muzzle"?2:id=="heal"?1.6f:id=="hit"||id=="reward"?1.5f:1;
            if(id=="dust"){if(Time.time<nextDust)return;nextDust=Time.time+.13f;}
            if(id=="hit"||id=="critical"){if(Time.time<nextHit)return;nextHit=Time.time+.035f;}
            Instance item=pool.Find(x=>x.id==id&&x.go!=null&&!x.go.activeSelf);
            if(item==null)
            {
                int limit=PrototypeSave.Settings.debris==0?24:48;
                if(pool.Count>=limit){item=pool.Find(x=>x.go==null||!x.go.activeSelf);if(item==null)return;if(item.go!=null)Destroy(item.go);pool.Remove(item);}
                var go=Instantiate(prefab,transform);go.SetActive(false);
                item=new Instance{id=id,go=go,particles=go.GetComponentsInChildren<ParticleSystem>(true)};pool.Add(item);
            }
            item.go.transform.SetPositionAndRotation(new Vector3(position.x,position.y,-.1f),(rotation??Quaternion.identity)*prefab.transform.localRotation);
            item.go.transform.localScale=Vector3.one*scale;item.remaining=duration;item.unscaled=unscaled;
            Configure(item.particles,unscaled,tint);item.go.SetActive(true);
            foreach(var ps in item.particles)ps.Play(false);
        }
        public static GameObject Attach(string id,Transform parent,Vector3 localPosition,float scale,Color? tint=null,Quaternion? rotation=null,int order=27)
        {
            var prefab=PrototypeImportedAssets.Current?.GetEffect(id);if(prefab==null)return null;
            var anchor=new GameObject("Attached "+id);anchor.transform.SetParent(parent,false);anchor.transform.localPosition=localPosition;
            var inherited=parent.lossyScale;
            anchor.transform.localScale=new Vector3(1/Mathf.Max(.001f,Mathf.Abs(inherited.x)),1/Mathf.Max(.001f,Mathf.Abs(inherited.y)),1/Mathf.Max(.001f,Mathf.Abs(inherited.z)));
            var root=Instantiate(prefab,anchor.transform);root.transform.localPosition=Vector3.zero;root.transform.localRotation=(rotation??Quaternion.identity)*prefab.transform.localRotation;root.transform.localScale=Vector3.one*scale;
            var particles=root.GetComponentsInChildren<ParticleSystem>(true);Configure(particles,false,tint);
            foreach(var r in root.GetComponentsInChildren<Renderer>())r.sortingOrder=order;
            foreach(var ps in particles)ps.Play(false);return anchor;
        }
        static void Configure(ParticleSystem[] particles,bool unscaled,Color? tint)
        {
            foreach(var ps in particles)
            {
                ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.useUnscaledTime=unscaled;
                // Explicit colors replace the pack's theme gradient only for recolored semantic effects.
                if(tint.HasValue)main.startColor=tint.Value;
            }
        }
        void Update()
        {
            bool next=PrototypeGame.Instance.Mode==GameMode.Paused||PrototypeGame.Instance.Mode==GameMode.Settings;
            if(next!=paused){paused=next;foreach(var item in pool)if(item.go!=null&&item.go.activeSelf)foreach(var ps in item.particles){if(paused)ps.Pause(false);else ps.Play(false);}}
            if(paused)return;
            foreach(var item in pool)
            {
                if(item.go==null||!item.go.activeSelf)continue;
                item.remaining-=item.unscaled?Time.unscaledDeltaTime:Time.deltaTime;
                if(item.remaining>0)continue;
                foreach(var ps in item.particles)ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                item.go.SetActive(false);
            }
        }
        public void Clear(){foreach(var item in pool)if(item.go!=null){foreach(var ps in item.particles)ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);item.go.SetActive(false);}nextHit=nextDust=0;}
    }
}
