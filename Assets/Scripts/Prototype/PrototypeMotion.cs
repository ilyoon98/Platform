using UnityEngine;

namespace ForestGunPrototype
{
    // Damped spring for secondary motion. Implicit integration stays stable at any frame time.
    public struct PrototypeSpring
    {
        public float value,velocity;
        public float Step(float target,float frequency,float damping,float dt)
        {
            if(dt<=0)return value;float w=frequency*Mathf.PI*2,k=w*w,c=2*damping*w;
            velocity=(velocity-dt*k*(value-target))/(1+dt*c+dt*dt*k);value+=velocity*dt;return value;
        }
        public void Set(float v){value=v;velocity=0;}
    }
    // Presentation-only offsets layered on the delivered frames. default is the neutral gameplay pose.
    public struct PrototypeCourierPose
    {
        public Vector2 stretch; // added to unit scale, pivot at the feet
        public float lean;      // world degrees, counter-clockwise
        public float shift;     // world units along x
        public float recoil;    // world units the grip moves back along the barrel
        public float raise;     // degrees the barrel turns upward; negative lowers it
        public Vector3 Scale(int facing)=>new Vector3(facing*(1+stretch.x),1+stretch.y,1);
        public Quaternion Rotation=>Quaternion.Euler(0,0,lean);
    }
}
