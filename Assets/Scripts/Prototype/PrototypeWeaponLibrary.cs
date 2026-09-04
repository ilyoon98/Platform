using UnityEngine;
namespace ForestGunPrototype
{
    [CreateAssetMenu(menuName="Forest Courier/Weapon Library")]
    public sealed class PrototypeWeaponLibrary:ScriptableObject
    {
        public WeaponDefinition[] weapons;
    }
}
