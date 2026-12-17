using UnityEngine;

namespace RaiseFarm.Forest
{
    [CreateAssetMenu(menuName="Raise Farm/Field recipes")]
    public sealed class RecipeCatalog : ScriptableObject
    {
        public string[] eraNames, supplyNames;
        public RecipeEntry[] entries;
        public string NameOf(Supply kind)=>supplyNames[(int)kind];
    }

    [System.Serializable]
    public sealed class MaterialSite
    {
        public Transform prop;
        public Supply kind;
        public float height;
        public Vector3 Center=>prop.position+Vector3.up*height;
    }
}