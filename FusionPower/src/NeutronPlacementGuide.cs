using UnityEngine;
using System.Collections.Generic;

namespace Baiye.FusionPower
{
    // Preview only. Use the same world and centre-to-centre checks as the live link.
    public sealed class NeutronPlacementGuide : MonoBehaviour
    {
        internal static readonly List<TritiumBreederProcess> Breeders=new List<TritiumBreederProcess>();
        private LineRenderer ring,link;
        private Material material;
        private int previous=-1;
        private float next;
        private LineRenderer NewLine(string id,float thickness)
        {
            var obj=new GameObject(id);
            obj.layer=gameObject.layer;
            obj.transform.SetParent(transform,false);
            var line=obj.AddComponent<LineRenderer>();
            line.sharedMaterial=material;line.useWorldSpace=true;
            line.startWidth=line.endWidth=thickness;
            return line;
        }
        private void Update()
        {
            if(PlantOptions.Current.HideMarks || Game.Instance==null)return;
            int cell=Grid.PosToCell(gameObject);
            if(previous==cell&&Time.unscaledTime<next)return;
            previous=cell;next=Time.unscaledTime+.5f;
            if(!Grid.IsValidCell(cell)){
                if(ring!=null)ring.enabled=link.enabled=false;
                return;
            }
            if(material==null){
                var shader=Shader.Find("Sprites/Default");
                if(shader==null)return;
                material=new Material(shader);
                ring=NewLine("Neutron radius",.026f);
                link=NewLine("Neutron target",.045f);
                ring.positionCount=97; link.positionCount=2;
            }
            var origin=Grid.CellToPosCBC(cell,Grid.SceneLayer.FXFront2);
            Vector3 nearest=origin;
            float distance=8.00001f;
            void Consider(Component other){
                if(other==null)return;
                int c=Grid.PosToCell(other.gameObject);
                if(!Grid.IsValidCell(c)||Grid.WorldIdx[cell]!=Grid.WorldIdx[c])return;
                var q=Grid.CellToPosCBC(c,Grid.SceneLayer.FXFront2);
                float d=Vector3.Distance(origin,q);
                if(d<distance){nearest=q;distance=d;}
            }
            if(GetComponent<Building>()?.Def?.PrefabID==FusionIds.Breeder)
                foreach(var r in FusionReactorProcess.reactors)Consider(r);
            else foreach(var b in Breeders)Consider(b);
            bool found=distance<=8f;
            var color=found?new Color(.45f,1f,.84f,.78f):new Color(1,.72f,.3f,.67f);
            ring.enabled=true;link.enabled=found;
            link.startColor=link.endColor=ring.startColor=ring.endColor=color;
            for(int i=0;i<=96;i++){
                float a=i*Mathf.PI/48;
                ring.SetPosition(i,origin+new Vector3(8*Mathf.Cos(a),8*Mathf.Sin(a),0));
            }
            link.SetPosition(0,origin);link.SetPosition(1,nearest);
        }
        private void OnDestroy(){if(material!=null)Destroy(material);}
    }
}
