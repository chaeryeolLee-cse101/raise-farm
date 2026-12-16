using UnityEngine;

namespace RaiseFarm.Forest
{
    // Scene anchors are independent of the bark, branches and crown meshes.
    public sealed class ForestTree : MonoBehaviour
    {
        public float diameter=1.15f;
        public Transform bole, crown;
        public Collider standing;
        public GameObject[] cutFaces;
        public Transform notch, arrow;
        public GameObject fertileGround;
        public Transform opening;
        public Vector3 Hinge => transform.position + Vector3.up*.65f;
    }
}