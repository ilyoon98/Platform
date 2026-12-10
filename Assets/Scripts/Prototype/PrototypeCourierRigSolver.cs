using UnityEngine;

namespace ForestGunPrototype
{
    // All calculations use the delivered top-left-origin pixel coordinates.
    public static class PrototypeCourierRigSolver
    {
        public struct Pose { public Vector2 grip,nearWrist,farWrist,nearElbow,farElbow; }
        public static Vector2 Rotate(Vector2 p,float angle)
        {float c=Mathf.Cos(angle),s=Mathf.Sin(angle);return new Vector2(c*p.x-s*p.y,s*p.x+c*p.y);}
        static float Length(PrototypeCourierRigArt.Item i,string a,string b)=>Vector2.Distance(i.At(a),i.At(b));
        static bool Reach(Vector2 delta,float a,float b)=>delta.sqrMagnitude<(a+b-2)*(a+b-2)&&delta.sqrMagnitude>(Mathf.Abs(a-b)+2)*(Mathf.Abs(a-b)+2);
        static Vector2 Elbow(Vector2 s,Vector2 w,float a,float b)
        {
            Vector2 d=w-s;float n=d.magnitude;d/=n;
            float along=(a*a-b*b+n*n)/(2*n),height=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            return s+d*along+new Vector2(-d.y,d.x)*height;
        }
        public static float WeaponScale(string id)=>id=="pistol"?1.6f:id=="smg"?1.5f:1.55f;
        public static bool Solve(PrototypeCourierRigArt art,PrototypeCourierRigArt.Item body,PrototypeCourierRigArt.Item gun,float angle,out Pose pose,float weaponScale=1,Vector2 bodyOrigin=default,float recoil=0,Vector2 supportShift=default)
        {
            pose=default;
            var hand=art.Find("hand_pistol");var support=art.Find(gun.id=="pistol"?"hand_pistol":"hand_support");
            Vector2 ns=PrototypeCourierRigArt.BodyAnchor(body,"shoulderNear",bodyOrigin),fs=PrototypeCourierRigArt.BodyAnchor(body,"shoulderFar",bodyOrigin);
            Vector2 nd=Rotate(hand.At("grip")-hand.At("wrist"),angle);
            Vector2 fd=Rotate((gun.At("supportGrip")-gun.At("grip"))*weaponScale+supportShift-(support.At("grip")-support.At("wrist")),angle);
            float na=Length(art.Find("upper_near"),"shoulder","elbow"),nb=Length(art.Find("fore_near"),"elbow","wrist");
            float fa=Length(art.Find("upper_far"),"shoulder","elbow"),fb=Length(art.Find("fore_far"),"elbow","wrist");
            float up=Mathf.Clamp01(-angle/(Mathf.PI/4));
            // Recoil pulls the requested grip back along the barrel; the arms absorb it through the same IK.
            Vector2 desired=ns+Rotate(new Vector2((gun.id=="pistol"?Mathf.Lerp(100,115,up):Mathf.Lerp(68,88,up))-recoil,Mathf.Lerp(12,32,up)),angle);
            Vector2 grip=desired;
            bool Valid(Vector2 g)=>Reach(g-nd-ns,na,nb)&&Reach(g+fd-fs,fa,fb);
            // Keep the continuous requested grip wherever reachable. Search only at reach limits.
            if(!Valid(grip))
            {
                float best=float.PositiveInfinity;
                for(int x=-128;x<=128;x+=4)for(int y=-128;y<=128;y+=4)
                {
                    Vector2 g=ns+new Vector2(x,y);float score=(g-desired).sqrMagnitude;
                    if(score<best&&Valid(g)){best=score;grip=g;}
                }
                if(float.IsPositiveInfinity(best))return false;
                // Refine toward the requested grip without violating either arm's reach.
                for(float step=2;step>=.125f;step*=.5f)
                    for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)
                    {Vector2 g=grip+new Vector2(x,y)*step;float score=(g-desired).sqrMagnitude;if(score<best&&Valid(g)){best=score;grip=g;}}
            }
            pose.grip=grip;pose.nearWrist=grip-nd;pose.farWrist=grip+fd;
            pose.nearElbow=Elbow(ns,pose.nearWrist,na,nb);pose.farElbow=Elbow(fs,pose.farWrist,fa,fb);
            return true;
        }
    }
}
