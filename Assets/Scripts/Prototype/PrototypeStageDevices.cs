using UnityEngine;
namespace ForestGunPrototype
{
    public sealed class PrototypeLift:MonoBehaviour
    {
        public bool Automatic,Moving;public int TargetFloor,CurrentFloor;public Vector2 Bottom,Top;
        float dwell=2;int queued=-1;GameObject[] doors;BoxCollider2D floor;
        public static PrototypeLift Create(Vector2 bottom,Vector2 top,bool automatic)
        {
            var go=new GameObject(automatic?"Automatic Lift":"Manual Lift");go.transform.position=bottom;var lift=go.AddComponent<PrototypeLift>();lift.Bottom=bottom;lift.Top=top;lift.Automatic=automatic;
            var platform=PrototypeArt.Block("Lift Floor",go.transform,Vector2.zero,new Vector2(3.2f,.24f),new Color(.4f,.43f,.3f),8,true);lift.floor=platform.GetComponent<BoxCollider2D>();
            PrototypePlatformVisual.LiftDeck(platform);
            var rb=go.AddComponent<Rigidbody2D>();rb.bodyType=RigidbodyType2D.Kinematic;rb.useFullKinematicContacts=true;
            lift.doors = new GameObject[3];
            for (int i = 0; i < 2; i++)
            {
                var post = PrototypeArt.Block("Bullet-pass cage", go.transform, new Vector2(i == 0 ? -1.6f : 1.6f, 1.35f),
                    new Vector2(.12f, 2.7f), new Color(.7f, .62f, .4f), 12, true);
                post.AddComponent<PrototypeBulletPass>();
                PrototypePlatformVisual.LiftPost(post, i == 1);
                lift.doors[i] = post;
            }
            var roof = PrototypeArt.Block("Cage roof", go.transform, new Vector2(0, 2.75f), new Vector2(3.3f, .12f),
                new Color(.6f, .57f, .39f), 12, true);
            roof.AddComponent<PrototypeBulletPass>();
            PrototypePlatformVisual.LiftRoof(roof);
            lift.doors[2] = roof;
            foreach(var d in lift.doors)d.SetActive(false);
            PrototypeLiftButton.Create(go.transform,new Vector2(0,.8f),lift,-1);
            PrototypeLiftButton.Create(null,bottom+new Vector2(-2.4f,.8f),lift,0);PrototypeLiftButton.Create(null,top+new Vector2(2.4f,.8f),lift,1);
            foreach (float offset in new[] { -1.5f, 1.5f })
                PrototypePlatformVisual.LiftRail(new Vector2(bottom.x + offset, (bottom.y + top.y) * .5f + 1.3f),
                    top.y - bottom.y + 3);
            return lift;
        }
        public void Call(int floorIndex)
        {
            int target=floorIndex<0?1-CurrentFloor:floorIndex;
            if(Moving){queued=target;return;}if(target==CurrentFloor)return;TargetFloor=target;Moving=true;
            // Correct only occupants crossing a door plane, to the nearest side before closing.
            foreach(var c in Physics2D.OverlapBoxAll((Vector2)transform.position+Vector2.up*1.35f,new Vector2(3.9f,2.6f),0))
            {var b=c.attachedRigidbody;if(b==null||b.bodyType!=RigidbodyType2D.Dynamic)continue;float dx=b.position.x-transform.position.x;if(Mathf.Abs(dx)>1.12f&&Mathf.Abs(dx)<1.96f)b.position=new Vector2(transform.position.x+Mathf.Sign(dx)*(Mathf.Abs(dx)<1.6f?1.12f:1.98f),b.position.y);}
            foreach(var d in doors)d.SetActive(true);
        }
        void FixedUpdate()
        {
            var g=PrototypeGame.Instance;if(g.Mode!=GameMode.Playing&&g.Mode!=GameMode.WeaponWheel)return;
            if(!Moving){dwell-=Time.fixedDeltaTime;if(queued>=0){int q=queued;queued=-1;Call(q);}else if(Automatic&&dwell<=0)Call(1-CurrentFloor);return;}
            Vector2 from=transform.position,to=Vector2.MoveTowards(from,TargetFloor==0?Bottom:Top,2.2f*Time.fixedDeltaTime),delta=to-from;
            var seen=new System.Collections.Generic.HashSet<Rigidbody2D>();
            foreach(var c in Physics2D.OverlapBoxAll(from+Vector2.up*1.35f,new Vector2(3.05f,2.65f),0))
            {var b=c.attachedRigidbody;if(b==null||b.bodyType!=RigidbodyType2D.Dynamic||!seen.Add(b))continue;b.position+=delta;}
            // A normal descending floor cannot crush an actor immediately underneath it.
            if(delta.y<0)foreach(var c in Physics2D.OverlapBoxAll(from+Vector2.down*.22f,new Vector2(2.9f,.26f),0))
            {var p=c.GetComponent<PrototypePlayer>();if(p!=null&&c.bounds.max.y>=from.y-.27f&&c.bounds.max.y<=from.y+.15f)p.GetComponent<Rigidbody2D>().position=new Vector2(p.transform.position.x,to.y+.86f);}
            GetComponent<Rigidbody2D>().position=to;
            if(Vector2.Distance(to,TargetFloor==0?Bottom:Top)<.001f){Moving=false;CurrentFloor=TargetFloor;dwell=2;foreach(var d in doors)d.SetActive(false);}
        }
    }
    public sealed class PrototypeLiftButton:PrototypeInteraction
    {
        static readonly Color IdleTint = new Color(.76f, .82f, .83f);
        PrototypeLift lift;int floor;
        SpriteRenderer panel;
        public override int Priority=>1;public override string DisplayName=>lift.Moving?"승강기 호출 예약":floor<0?"승강기 출발":"승강기 호출";
        public static void Create(Transform parent, Vector2 pos, PrototypeLift lift, int floor)
        {
            var go = PrototypeArt.Block("Lift control", parent, pos, new Vector2(.3f, .5f), new Color(.8f, .69f, .34f), 13);
            var button = go.AddComponent<PrototypeLiftButton>();
            button.lift = lift;
            button.floor = floor;
            button.panel = PrototypePlatformVisual.LiftControl(go, floor);
            button.Highlight(false);
        }
        public override void Highlight(bool value)
        {
            if (panel == null) base.Highlight(value);
            else panel.color = value ? Color.white : IdleTint;
        }
        public override void Use(PrototypePlayer p){lift.Call(floor);PrototypeGame.Instance.ShowMessage(lift.Moving?"승강기 이동 / 호출 예약":"현재 층에 도착해 있습니다",1.4f);}
    }
    public enum StageHazardKind{Periodic,Arrow,Log,Mist,Crusher}
    public sealed class PrototypeStageHazard:MonoBehaviour
    {
        public StageHazardKind Kind;public bool Consumed{get;private set;}public PrototypeEnemy Owner;
        float clock,tick,groundY,restY,arrowRange,sawHalfTravel;bool armed=true,triggered;int phase;Vector2 origin;SpriteRenderer sprite,plate,progress;Transform head;BoxCollider2D zone;
        PrototypeSporeMistVisual mist;
        public bool Armed=>armed&&!Consumed;
        public bool Triggered=>triggered;
        public int ShotsFired{get;private set;}
        public Vector2 HeadPosition=>(Vector2)transform.position+zone.offset;
        public Bounds TriggerBounds{get;private set;}
        public bool InstantLethal=>!Consumed&&(Kind==StageHazardKind.Log||Kind==StageHazardKind.Crusher)&&(phase==1||(Kind==StageHazardKind.Crusher&&phase==2&&clock<=.5f));
        public string DefeatId=>"gallery.trap."+(Kind==StageHazardKind.Log?"log":Kind==StageHazardKind.Crusher?"crusher":Kind==StageHazardKind.Periodic?"periodic":Kind==StageHazardKind.Arrow?"arrow":"mist");
        public static PrototypeStageHazard Create(Vector2 p,StageHazardKind kind,PrototypeEnemy owner=null,float arrowRange=8,float sawHalfTravel=1.2f,float mistWidth=2)
        {
            var go=new GameObject("Hazard "+kind);go.transform.position=p;var h=go.AddComponent<PrototypeStageHazard>();h.Kind=kind;h.Owner=owner;h.origin=p;h.arrowRange=arrowRange;h.sawHalfTravel=sawHalfTravel;
            if(owner!=null)go.transform.SetParent(owner.transform.parent,true);
            var size=kind==StageHazardKind.Log?new Vector2(2.1f,.65f):kind==StageHazardKind.Crusher?new Vector2(1.5f,.55f):kind==StageHazardKind.Mist?new Vector2(mistWidth,1.1f):kind==StageHazardKind.Periodic?new Vector2(.7f,.7f):new Vector2(.65f,.5f);
            h.sprite=PrototypeArt.Block("Telegraph",go.transform,Vector2.zero,size,kind==StageHazardKind.Mist?new Color(.6f,.4f,.7f,.42f):new Color(.88f,.49f,.28f,.55f),8).GetComponent<SpriteRenderer>();
            h.head = h.sprite.transform;
            if (kind != StageHazardKind.Mist)
            {
                string asset = kind == StageHazardKind.Periodic ? "Saw" : kind == StageHazardKind.Arrow ? "Launcher" :
                    kind == StageHazardKind.Log ? "FallingLog" : "Crusher";
                h.sprite = PrototypeWorldArt.Fit(h.sprite, asset);
            }
            h.zone=go.AddComponent<BoxCollider2D>();h.zone.isTrigger=true;h.zone.size=size;
            if(kind==StageHazardKind.Mist)
            {
                h.mist=PrototypeSporeMistVisual.Attach(go.transform);
                if(h.mist!=null){h.sprite.enabled=false;h.mist.transform.localScale=new Vector3(mistWidth/PrototypeSporeMistVisual.Footprint.x,1,1);h.zone.size=size;h.zone.enabled=false;}
            }
            h.groundY=p.y-.7f;
            foreach(var hit in Physics2D.RaycastAll(p,Vector2.down,20))if(PrototypeCombat.IsWall(hit.collider)){h.groundY=hit.point.y;break;}
            h.restY=h.groundY-p.y+size.y*.5f+.025f;
            if(kind==StageHazardKind.Periodic)
            {
                PrototypeWorldArt.Place("Track", go.transform, Vector2.zero, 6, new Vector2(sawHalfTravel*2+size.x, .08f));
                foreach (float x in new[] { -sawHalfTravel, sawHalfTravel })
                    PrototypeWorldArt.Place("WarningStake", go.transform, new Vector2(x, 0), 7, new Vector2(.21f, .32f));
                h.SetHead(new Vector2(-sawHalfTravel,0));
            }
            else if(kind!=StageHazardKind.Mist)
            {
                Vector2 platePosition=new Vector2(kind==StageHazardKind.Arrow?-2.4f:0,h.groundY-p.y+.08f);
                h.plate=PrototypeArt.Block("Visible pressure plate",go.transform,platePosition,new Vector2(.95f,.16f),new Color(.95f,.69f,.3f),9).GetComponent<SpriteRenderer>();
                h.plate = PrototypeWorldArt.Fit(h.plate, "Plate");
                h.TriggerBounds=new Bounds(p+platePosition,new Vector3(.95f,.2f,1));
                var link = platePosition;
                var cable = PrototypeWorldArt.Place("Track", go.transform, link * .5f, 6, new Vector2(link.magnitude, .055f));
                if (cable != null) cable.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(link.y, link.x) * Mathf.Rad2Deg);
                h.progress=PrototypeArt.Block("Rearming progress",go.transform,platePosition+Vector2.down*.06f,new Vector2(.8f,.035f),Color.white,10).GetComponent<SpriteRenderer>();
                if (kind == StageHazardKind.Crusher)
                    foreach (float x in new[] { -.82f, .82f })
                        PrototypeWorldArt.Place("Boundary", go.transform, new Vector2(x, h.restY * .5f), 6,
                            new Vector2(.11f, -h.restY + .8f));
            }
            return h;
        }
        void SetHead(Vector2 local){zone.offset=local;head.localPosition=local;}
        bool SweptPlayer(Vector2 from,Vector2 to,PrototypePlayer player)
        {
            if(zone.bounds.Intersects(player.GetComponent<Collider2D>().bounds))return true;
            Vector2 delta=to-from;
            foreach(var hit in Physics2D.BoxCastAll(from,zone.size,0,delta.normalized,delta.magnitude))if(hit.collider.GetComponent<PrototypePlayer>()==player)return true;
            return false;
        }
        public static void CancelOwner(PrototypeEnemy owner){foreach(var h in FindObjectsByType<PrototypeStageHazard>(FindObjectsSortMode.None))if(h.Owner==owner)h.Cancel();}
        void Cancel(){Consumed=true;zone.enabled=false;if(mist!=null)mist.Dissolve();gameObject.SetActive(false);Destroy(gameObject);}
        void Update()
        {
            if(Consumed||Time.deltaTime<=0)return;if(Owner!=null&&!Owner.IsAlive){Cancel();return;}
            var g=PrototypeGame.Instance;if(g.Player==null||(g.Mode!=GameMode.Playing&&g.Mode!=GameMode.WeaponWheel))return;
            clock+=Time.deltaTime;tick-=Time.deltaTime;
            if(Kind==StageHazardKind.Periodic)
            {
                Vector2 before=HeadPosition;SetHead(new Vector2(-sawHalfTravel+Mathf.PingPong(clock*1.5f,sawHalfTravel*2),0));head.localRotation=Quaternion.Euler(0,0,Mathf.Floor(clock*20)*12);
                if(tick<=0&&SweptPlayer(before,HeadPosition,g.Player)){tick=.5f;g.QueueDamage(g.Player,24,Vector2.right*Mathf.Sign(g.Player.transform.position.x-HeadPosition.x),null,DefeatId);}
                return;
            }
            if(Kind==StageHazardKind.Mist)
            {
                if(mist!=null){mist.Tick(clock);zone.enabled=clock>=PrototypeSporeMistVisual.BurstTime;if(!zone.enabled)return;}
                if(zone.bounds.Intersects(g.Player.GetComponent<Collider2D>().bounds)&&tick<=0){tick=.5f;g.QueueDamage(g.Player,16,Vector2.left,Owner,DefeatId);}
                return;
            }
            float warning=Kind==StageHazardKind.Arrow?.65f:Kind==StageHazardKind.Log?.75f:.9f;
            if(armed&&!triggered&&TriggerBounds.Intersects(g.Player.GetComponent<Collider2D>().bounds)){triggered=true;clock=0;g.Audio.Play("warn",.45f);}
            if(armed)
            {
                plate.color=triggered?Color.Lerp(new Color(1,.38f,.29f),Color.white,Mathf.PingPong(clock*6,1)):Color.white;
                progress.transform.localScale=new Vector3(.8f*(triggered?Mathf.Clamp01(clock/warning):1),.035f,1);
                if(!triggered||clock<warning)return;
                armed=false;phase=1;clock=0;
                if(Kind==StageHazardKind.Arrow){PrototypeProjectile.Create(origin,Vector2.left,13,28,false,new Color(.95f,.7f,.3f),0,null,arrowRange);ShotsFired++;}
            }
            if(Kind==StageHazardKind.Arrow)
            {
                plate.color=new Color(.35f,.38f,.4f);progress.transform.localScale=new Vector3(.8f*Mathf.Clamp01(clock/2.5f),.035f,1);
                if(clock>=2.5f){armed=true;triggered=false;phase=0;clock=0;}return;
            }
            if(phase==1)
            {
                Vector2 before=HeadPosition;SetHead(new Vector2(0,Mathf.MoveTowards(zone.offset.y,restY,9*Time.deltaTime)));
                if(SweptPlayer(before,HeadPosition,g.Player))g.BeginDefeat(DefeatId);
                if(Mathf.Abs(zone.offset.y-restY)<.001f)
                {
                    if(Kind==StageHazardKind.Log){Consumed=true;zone.enabled=false;progress.color=plate.color=sprite.color=new Color(.4f,.3f,.22f,.3f);}
                    else{phase=2;clock=0;}
                }
            }
            else if(phase==2&&clock<=.5f){if(SweptPlayer(HeadPosition,HeadPosition,g.Player))g.BeginDefeat(DefeatId);}
            else if(phase==2&&clock>.5f)
            {
                SetHead(new Vector2(0,Mathf.MoveTowards(zone.offset.y,0,2.2f*Time.deltaTime)));
                if(zone.offset.y>=0){phase=3;clock=0;}
            }
            else if(phase==3&&clock>.8f){armed=true;triggered=false;phase=0;clock=0;}
            if(!Consumed){plate.color=new Color(.45f,.29f,.25f);progress.transform.localScale=new Vector3(.8f*(1-Mathf.Clamp01(zone.offset.y/restY)),.035f,1);}
        }
    }
}
