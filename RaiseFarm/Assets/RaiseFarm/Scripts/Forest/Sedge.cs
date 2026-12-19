using UnityEngine;
using UnityEngine.Rendering;

namespace RaiseFarm.Forest
{
    // Each patch is a single instanced draw. Both meshes share the first blades,
    // so distance changes alter the density without moving the roots.
    public sealed class Sedge : MonoBehaviour
    {
        [System.Serializable]
        public struct Patch { public Vector3 center; public Vector4[] roots; }
        public Patch[] patches;
        public Mesh close,far;
        public Material leaves;
        public Walker walker;
        Matrix4x4[][] instances;
        readonly Plane[] frustum=new Plane[6];
        void Start()
        {
            instances=new Matrix4x4[patches.Length][];
            for(int index=0;index<patches.Length;index++)
            {
                var roots=patches[index].roots;
                var batch=instances[index]=new Matrix4x4[roots.Length];
                for(int k=0;k<batch.Length;k++)
                {
                    var root=roots[k];
                    batch[k]=Matrix4x4.TRS(root,Quaternion.Euler(0,k*137.508f,0),new(1,root.w,1));
                }
            }
        }
        void LateUpdate()
        {
            if(!walker || !walker.Eye || !leaves || patches==null)return;
            var eye=walker.Eye;
            GeometryUtility.CalculateFrustumPlanes(eye,frustum);
            var options=new RenderParams(leaves) {
                camera=eye,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true,
                lightProbeUsage=LightProbeUsage.Off
            };
            for(int index=0;index<patches.Length;index++)
            {
                var patch=patches[index];
                var delta=patch.center-eye.transform.position;
                if(delta.sqrMagnitude>310 || Vector3.Dot(delta,eye.transform.forward)<-3.5f)continue;
                var bounds=new Bounds(patch.center+Vector3.up*.58f,new Vector3(5.1f,3.15f,5.1f));
                if(!GeometryUtility.TestPlanesAABB(frustum,bounds))continue;
                Graphics.RenderMeshInstanced(options,delta.sqrMagnitude<63?close:far,0,instances[index]);
            }
        }
    }
}