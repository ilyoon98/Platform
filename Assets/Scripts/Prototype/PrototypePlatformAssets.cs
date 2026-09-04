using UnityEngine;

namespace ForestGunPrototype
{
    public sealed class PrototypePlatformAssets : ScriptableObject
    {
        public Mesh ground, woodFloor, sign;
        public Material material;
        static PrototypePlatformAssets current;
        public static PrototypePlatformAssets Current => current != null ? current : current = Resources.Load<PrototypePlatformAssets>("ForestCourierPlatforms");
        public bool Ready => ground != null && woodFloor != null && sign != null && material != null;
    }
}
