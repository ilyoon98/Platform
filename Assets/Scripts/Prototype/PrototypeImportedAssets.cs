using System;
using UnityEngine;

namespace ForestGunPrototype
{
    public sealed class PrototypeImportedAssets : ScriptableObject
    {
        [Serializable] public sealed class Model { public string id; public Mesh mesh; public Material[] materials; }
        [Serializable] public sealed class Effect { public string id; public GameObject prefab; }
        public Model[] models=Array.Empty<Model>();
        public Effect[] effects=Array.Empty<Effect>();
        static PrototypeImportedAssets current;
        public static PrototypeImportedAssets Current=>current!=null?current:current=Resources.Load<PrototypeImportedAssets>("ForestCourierImportedArt");
        public Model GetModel(string id)=>Array.Find(models,m=>m.id==id);
        public GameObject GetEffect(string id)=>Array.Find(effects,e=>e.id==id)?.prefab;
    }
}
