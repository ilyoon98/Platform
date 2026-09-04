using UnityEngine;
namespace ForestGunPrototype
{
    // Placement uses body obstacles, including bullet-pass lift cages. Combat ray filters are different.
    public static class PrototypeStrugglePlacement
    {
        public static bool Solid(Collider2D c)=>c!=null&&!c.isTrigger&&c.GetComponentInParent<PrototypePlayer>()==null&&c.GetComponentInParent<PrototypeEnemy>()==null;
        static bool Hazard(Collider2D c)=>c.GetComponentInParent<PrototypeHazard>()!=null||c.GetComponentInParent<PrototypeStageHazard>()!=null;
        static bool OnPressurePlate(Vector2 center,Vector2 size)
        {
            var bounds=new Bounds(center,new Vector3(size.x,size.y,1));
            foreach(var h in Object.FindObjectsByType<PrototypeStageHazard>(FindObjectsSortMode.None))
                if(!h.Consumed&&h.TriggerBounds.size.sqrMagnitude>0&&bounds.Intersects(h.TriggerBounds))return true;
            return false;
        }
        public static bool HasRoom(Vector2 position)
        {
            foreach(var c in Physics2D.OverlapBoxAll(position+Vector2.up*.34f,new Vector2(.9f,2),0))if(Solid(c)||Hazard(c))return false;
            return !OnPressurePlate(position+Vector2.up*.34f,new Vector2(.9f,2));
        }
        public static bool CanSlide(PrototypePlayer player,Vector2 from,Vector2 to)
        {
            var body=player.GetComponent<CapsuleCollider2D>();Vector2 size=body.size-Vector2.one*.04f;
            Vector2 sweptSize=size+new Vector2(Mathf.Abs(to.x-from.x),Mathf.Abs(to.y-from.y));
            if(OnPressurePlate((from+to)*.5f+body.offset,sweptSize))return false;
            foreach(var c in Physics2D.OverlapBoxAll(to+body.offset,size,0))if(Solid(c)||Hazard(c))return false;
            Vector2 delta=to-from;
            foreach(var h in Physics2D.BoxCastAll(from+body.offset,size,0,delta.normalized,delta.magnitude))if(Solid(h.collider)||Hazard(h.collider))return false;
            // Support is required along the whole correction; never cross a gap to reach an open endpoint.
            foreach(float x in new[]{-.25f,0,.25f})
            {
                bool support=false;
                foreach(var h in Physics2D.RaycastAll(to+Vector2.right*x,Vector2.down,.82f))
                    if(Solid(h.collider)&&h.point.y<=to.y-.65f){support=true;break;}
                if(!support)return false;
            }
            return true;
        }
        public static bool TryFind(PrototypePlayer player,out Vector2 destination)
        {
            Vector2 origin=player.transform.position;destination=origin;
            if(HasRoom(origin))return true;
            bool left=true,right=true;
            for(int step=1;step<=30&&(left||right);step++)
            {
                foreach(int side in new[]{-1,1})
                {
                    if(side<0?!left:!right)continue;
                    Vector2 next=origin+Vector2.right*(side*step*.15f),previous=next-Vector2.right*(side*.15f);
                    if(!CanSlide(player,previous,next)){if(side<0)left=false;else right=false;continue;}
                    if(HasRoom(next)){destination=next;return true;}
                }
            }
            return false;
        }
    }
}
