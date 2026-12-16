using UnityEngine;
namespace RaiseFarm.Forest
{
    public sealed class FieldBed:MonoBehaviour
    {
        public GameObject hollow,seed,cover,wet;
        public Transform millet;
        float target;
        public void Refresh(Field data,double growth)
        {
            var phase=data.Phase;
            hollow.SetActive(phase==Phase.Hollow || phase==Phase.Seeds);
            seed.SetActive(phase==Phase.Seeds);cover.SetActive(phase==Phase.Buried);
            wet.SetActive(phase>=Phase.Wet);
            if(growth==0)millet.localScale=Vector3.zero;
            target=(float)growth*(.76f+.15f*data.Grade);
            millet.gameObject.SetActive(target>0);
        }
        void Update()
        {
            if(millet.localScale.y==target)return;
            millet.localScale=Vector3.one*Mathf.MoveTowards(millet.localScale.y,target,Time.deltaTime*1.2f);
        }
    }
}