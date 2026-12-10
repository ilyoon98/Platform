using System.Collections.Generic;
using UnityEngine;
namespace ForestGunPrototype
{
    public sealed class PrototypeBulletPass : MonoBehaviour {}
    public static class PrototypeCombat
    {
        public static bool IsWall(Collider2D c)=>c!=null&&!c.isTrigger&&c.GetComponentInParent<PrototypePlayer>()==null&&c.GetComponentInParent<PrototypeEnemy>()==null&&c.GetComponent<PrototypeBulletPass>()==null;
        public static bool Blocked(Vector2 from,Vector2 to){foreach(var h in Physics2D.RaycastAll(from,(to-from).normalized,Vector2.Distance(from,to)))if(IsWall(h.collider))return true;return false;}

        internal static RaycastHit2D PreferWeakPoint(PrototypeEnemy enemy, RaycastHit2D[] hits, int index)
        {
            var first = hits[index];
            var weak = enemy.BrambleWeakPoint;
            if (weak == null || first.collider == weak) return first;

            // A round aimed at the visible core can enter its owner's body first.
            // Only promote the hit if the same ray reaches the core before another obstruction.
            for (int i = index + 1; i < hits.Length; i++)
            {
                var collider = hits[i].collider;
                if (collider == weak) return hits[i];
                if (IsWall(collider)) break;
                var other = collider.GetComponentInParent<PrototypeEnemy>();
                if (other != null && other != enemy && other.IsAlive) break;
            }
            return first;
        }

        static Vector2 HitEnemy(PrototypeEnemy enemy, RaycastHit2D[] hits, int index, float damage, Vector2 direction)
        {
            var hit = PreferWeakPoint(enemy, hits, index);
            bool critical = enemy.IsWeakPoint(hit);
            enemy.TakeHit(damage * (critical ? 1.5f : 1), direction, hit.point, critical);
            return hit.point;
        }

        public static bool Hitscan(Vector2 origin,Vector2 muzzle,Vector2 direction,float range,float damage,int pierce,Color color,Transform muzzleAnchor=null)
        {
            // Trace from the character first. This catches overlapping enemies and walls before the muzzle.
            Vector2 end=muzzle+direction*range;bool any=false;var seen=new HashSet<PrototypeEnemy>();int left=pierce;
            var nearHits=Physics2D.RaycastAll(origin,(muzzle-origin).normalized,Vector2.Distance(origin,muzzle));
            for(int i=0;i<nearHits.Length;i++)
            {
                var h=nearHits[i];
                var e=h.collider.GetComponentInParent<PrototypeEnemy>();
                if(e!=null&&e.IsAlive&&seen.Add(e)){Vector2 point=HitEnemy(e,nearHits,i,damage,direction);any=true;if(e.IsBoss||left--<=0){PrototypeTracer.Create(origin,point,color);return any;}}
                else if(IsWall(h.collider)){PrototypeTracer.Create(origin,h.point,color);return any;}
            }
            var farHits=Physics2D.RaycastAll(muzzle,direction,range);
            for(int i=0;i<farHits.Length;i++)
            {
                var h=farHits[i];
                var e=h.collider.GetComponentInParent<PrototypeEnemy>();
                if(e!=null){if(!e.IsAlive||!seen.Add(e))continue;Vector2 point=HitEnemy(e,farHits,i,damage,direction);any=true;if(e.IsBoss||left--<=0){end=point;break;}continue;}
                if(IsWall(h.collider)){end=h.point;break;}
            }
            PrototypeTracer.Create(muzzle,end,color,muzzleAnchor);return any;
        }
    }
    [DefaultExecutionOrder(100)]
    public sealed class PrototypeTracer:MonoBehaviour
    {
        float life=.065f;
        Transform anchor;Vector2 endpoint;
        public static void Create(Vector2 from,Vector2 to,Color color,Transform muzzleAnchor=null){var d=to-from;var go=PrototypeArt.Block("Hitscan tracer",null,(from+to)*.5f,new Vector2(d.magnitude,.045f),new Color(color.r,color.g,color.b,.7f),29);PrototypeWorldArt.Fit(go,"Tracer",new Color(color.r,color.g,color.b,.7f));go.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);var tracer=go.AddComponent<PrototypeTracer>();tracer.anchor=muzzleAnchor;tracer.endpoint=to;}
        void LateUpdate()
        {
            // The hit endpoint is fixed; only the short-lived visual tail follows the moving barrel.
            if(anchor==null||!anchor.gameObject.activeInHierarchy)return;
            Vector2 start=anchor.position,delta=endpoint-start;
            transform.position=(start+endpoint)*.5f;transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            transform.localScale=new Vector3(delta.magnitude,.045f,1);
        }
        void Update(){life-=Time.deltaTime;if(life<=0)Destroy(gameObject);}
    }
    public abstract class PrototypeInteraction:MonoBehaviour
    {
        public static readonly List<PrototypeInteraction> All=new List<PrototypeInteraction>();
        public abstract string DisplayName{get;} public abstract int Priority{get;}
        public virtual bool Useful(PrototypePlayer p)=>true;
        public abstract void Use(PrototypePlayer p);
        GameObject outline;
        protected virtual Vector2 FocusCenter => Vector2.zero;
        protected virtual Vector2 FocusSize => Vector2.one * 1.3f;
        protected virtual void OnEnable(){All.Add(this);}
        protected virtual void OnDisable(){All.Remove(this);}
        public virtual void Highlight(bool value)
        {
            if (outline == null && value)
                outline = PrototypeWorldArt.Place("FocusCorners", transform, FocusCenter, 35, FocusSize);
            if(outline!=null)outline.SetActive(value);
        }
    }
    public sealed class PrototypePortal:PrototypeInteraction
    {
        public string Destination,Label;public Vector2 Spawn;
        SpriteRenderer opening;
        readonly Sprite[] frames = new Sprite[3];
        int currentFrame;
        protected override Vector2 FocusCenter => new Vector2(0, .53f);
        protected override Vector2 FocusSize => new Vector2(1.98f, 2.77f);
        public override int Priority=>0;public override string DisplayName=>Label;
        public static PrototypePortal Create(Vector2 p,string area,Vector2 spawn,string label)
        {
            var go=new GameObject("Portal "+area);go.transform.position=p;var portal=go.AddComponent<PrototypePortal>();portal.Destination=area;portal.Spawn=spawn;portal.Label=label;
            var art = PrototypeWorldArt.Place("Portal0", go.transform, portal.FocusCenter, 4);
            if (art != null)
            {
                portal.opening = art.GetComponent<SpriteRenderer>();
                for (int i = 0; i < portal.frames.Length; i++) portal.frames[i] = PrototypeWorldArt.Load("Portal" + i);
            }
            return portal;
        }
        void Update()
        {
            if (opening == null) return;
            int frame = Mathf.FloorToInt(Time.time * 5) % frames.Length;
            if (frame == currentFrame || frames[frame] == null) return;
            opening.sprite = frames[frame];
            currentFrame = frame;
        }
        public override void Use(PrototypePlayer p){PrototypeGame.Instance.ChangeArea(Destination,Spawn);}
    }
    public sealed class PrototypeStageLabel:MonoBehaviour
    {
        public string Text;TextMesh mesh;
        public static void Create(Vector2 p,string text){var go=new GameObject("Area marker");go.transform.position=p;var t=go.AddComponent<PrototypeStageLabel>();t.Text=text;t.mesh=go.AddComponent<TextMesh>();t.mesh.text=text;t.mesh.fontSize=32;t.mesh.characterSize=.09f;t.mesh.anchor=TextAnchor.MiddleCenter;t.mesh.color=new Color(.81f,.87f,.74f);t.mesh.GetComponent<MeshRenderer>().sortingOrder=4;}
    }
}
