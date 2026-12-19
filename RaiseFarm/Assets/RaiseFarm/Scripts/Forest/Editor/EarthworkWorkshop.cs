using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static RaiseFarm.Forms;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public static partial class ForestWorkshop
    {
        static Forms Furrow()
        {
            // A seed pocket has a compacted base, a torn face and crumbled
            // earth rolled up at the sides. The seed sits just above its floor.
            var f=new Forms();
            const int sides=44;
            var random=new System.Random(521);
            float Unit()=>(float)random.NextDouble();
            var radius=new[]{.001f,.052f,.086f,.114f,.137f,.17f,.209f,.275f,.304f};
            var heights=new[]{.060f,.061f,.065f,.087f,.117f,.121f,.089f,.049f,.019f};
            var hues=new[]{0x462c1d,0x392012,0x482812,0x543522,0x835637,0x795033,0x704628,0x63422b,0x633d28};
            var ring=new Vector3[radius.Length,sides];
            for(int k=0;k<radius.Length;k++)
            for(int i=0;i<sides;i++)
            {
                float a=2*PI*i/sides;
                float rough=.07f*Cos(3*a)+.046f*Sin(7*a+.6f)+.031f*Cos(13*a);
                float r=radius[k]*(1+rough+.081f*(Unit()-.5f));
                float y=heights[k]+(.006f+.024f*Sin(k*.39f))*(Unit()-.5f)+.008f*Cos(3*a)*Sin(k*.39f);
                ring[k,i]=new Vector3(r*Sin(a),y,r*Cos(a)*1.09f);
            }
            for(int k=1;k<radius.Length;k++)
            for(int i=0;i<sides;i++)
            {
                int j=(i+1)%sides;
                var color=Ink(hues[k])*(.76f+.4f*Unit());
                f.Quad(ring[k-1,i],ring[k,i],ring[k,j],ring[k-1,j],color);
                if(k!=6 && k!=7 && k!=4)continue;
                var point=Vector3.Lerp(ring[k,i],ring[k-1,j],Unit());
                float scale=.008f+.019f*Unit();
                f.Oval(point,new Vector3(scale*1.4f,scale*.85f,scale),
                    color*(.81f+.38f*Unit()),6,3,Quaternion.Euler(18*Unit(),360*Unit(),31*Unit()));
            }
            return f;
        }

        public static string SetFurrows()
        {
            var j=Current();
            var mesh=Detail("Seed pocket",Furrow());
            foreach(var bed in j.beds)
            {
                var m=bed.hollow.GetComponent<MeshFilter>();
                m.sharedMesh=mesh;
                EditorUtility.SetDirty(m);
                if(PrefabUtility.IsPartOfPrefabInstance(m))PrefabUtility.RecordPrefabInstancePropertyModifications(m);
            }
            var scene=j.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            return EditorSceneManager.SaveScene(scene)?"Saved "+j.beds.Length+" pockets":"Save failed";
        }
    }
}
