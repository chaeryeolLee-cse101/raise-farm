using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    // One 60 Hz Blender stroke. Store directions in the palm frame instead of
    // absolute bone rotations so that the same motion works with FBX bind axes.
    [System.Serializable]
    internal sealed class HandRake
    {
        [System.Serializable]
        sealed class Frame
        {
            public float[] pad=null,palm=null,directions=null;
            public Vector3 Position=>new(pad[0],pad[1],pad[2]);
            public Quaternion Rotation=>new(palm[0],palm[1],palm[2],palm[3]);
            public Vector3 Direction(int i)=>new(directions[i],directions[i+1],directions[i+2]);
        }

        [SerializeField] Frame[] samples=null;
        Frame a,b;
        float alpha;
        public Vector3 Pad=>Vector3.Lerp(a.Position,b.Position,alpha);
        public Quaternion Palm=>Quaternion.Slerp(a.Rotation,b.Rotation,alpha);

        public static HandRake Load()
        {
            var data=Resources.Load<TextAsset>("HandRake");
            if(!data)return null;
            var clip=JsonUtility.FromJson<HandRake>(data.text);
            if(clip?.samples==null || clip.samples.Length<2)return null;
            foreach(var frame in clip.samples)
                if(frame?.pad?.Length!=3 || frame.palm?.Length!=4 || frame.directions?.Length!=45)return null;
            clip.Seek(0);
            return clip;
        }

        public void Seek(float t)
        {
            float f=Clamp01(t)*(samples.Length-1);
            int index=Min(samples.Length-2,FloorToInt(f));
            a=samples[index];
            b=samples[index+1];
            alpha=f-index;
        }

        public Vector3 Direction(int digit,int joint)
        {
            int n=9*digit+3*joint;
            return Vector3.Lerp(a.Direction(n),b.Direction(n),alpha).normalized;
        }
    }
}
