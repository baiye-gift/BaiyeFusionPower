using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using static Baiye.FusionPower.PlantControls;

namespace Baiye.FusionPower
{
    public sealed class PlantScreen : SideScreenContent
    {
        internal LayoutElement Template;
        private PlantControls unit;
        private LocText state,info;
        private readonly List<LocText> captions=new List<LocText>();
        private readonly List<GameObject> rows=new List<GameObject>();
        private ScrollRect scroll;
        private float refresh;
        private bool confirm;
        public override int GetSideScreenSortOrder()=>92;
        public override string GetTitle()=>L("核子工艺 · 运行控制","Nuclear process");
        public override bool IsValidForTarget(GameObject go)=>go!=null && go.GetComponent<PlantControls>()!=null;
        public override void ClearTarget(){unit=null;confirm=false;}
        public override void SetTarget(GameObject go)
        {
            unit=go==null?null:go.GetComponent<PlantControls>();
            if(unit==null)return;
            if(scroll==null)Build();
            confirm=false;
            Refresh();
            scroll.verticalNormalizedPosition=1f;
        }
        private void Update()
        {
            if(unit!=null&&Time.unscaledTime>=refresh){refresh=Time.unscaledTime+.5f;Refresh();}
        }
        private LocText Label(int height)
        {
            var text=Util.KInstantiateUI(Template.GetComponentInChildren<LocText>(true).gameObject,ContentContainer,true).GetComponent<LocText>();
            text.key="";text.raycastTarget=false;text.textWrappingMode=TMPro.TextWrappingModes.Normal;
            text.fontSize=14;
            var size=text.gameObject.AddOrGet<LayoutElement>();
            size.ignoreLayout=false;size.minHeight=height;size.preferredHeight=-1;size.minWidth=0;size.flexibleWidth=1;
            return text;
        }
        private void Build()
        {
            var size=gameObject.AddOrGet<LayoutElement>();
            size.minWidth=size.preferredWidth=280;size.minHeight=size.preferredHeight=326;
            scroll=gameObject.AddOrGet<ScrollRect>();
            scroll.vertical=true;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            var view=new GameObject("Viewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D));
            view.layer=gameObject.layer;view.transform.SetParent(transform,false);view.GetComponent<Image>().color=Color.clear;
            var rect=view.GetComponent<RectTransform>();
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            ContentContainer=new GameObject("Controls",typeof(RectTransform),typeof(VerticalLayoutGroup),typeof(ContentSizeFitter));
            ContentContainer.layer=gameObject.layer;ContentContainer.transform.SetParent(rect,false);
            var body=ContentContainer.GetComponent<RectTransform>();
            body.anchorMin=new Vector2(0,1);body.anchorMax=Vector2.one;body.pivot=new Vector2(.5f,1);body.sizeDelta=Vector2.zero;
            scroll.viewport=rect;scroll.content=body;
            ContentContainer.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var layout=ContentContainer.GetComponent<VerticalLayoutGroup>();
            layout.padding=new RectOffset(8,8,8,8);layout.spacing=5;layout.childControlHeight=layout.childControlWidth=true;
            layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
            state=Label(32);info=Label(66);
            for(int i=0;i<8;i++){
                int index=i;
                var row=Util.KInstantiateUI(Template.gameObject,ContentContainer,true);
                var button=row.GetComponentInChildren<KButton>(true);
                var l=row.GetComponent<LayoutElement>();l.ignoreLayout=false;l.minHeight=l.preferredHeight=34;l.flexibleWidth=1;
                var label=row.GetComponentInChildren<LocText>(true);label.key="";
                button.ClearOnClick();button.onClick+=()=>Act(index);
                rows.Add(row);captions.Add(label);
            }
        }
        private void Row(int i,string text)
        {
            rows[i].SetActive(text!=null);
            if(text!=null && captions[i].text!=text)captions[i].SetText(text);
        }
        private string ModeLabel()
        {
            string[] modes=unit.Reactor!=null?new[]{L("自动负荷","Auto"),"75%","50%","25%",L("待机","Standby")}:
                unit.Separator!=null?new[]{L("自动识别","Auto"),L("仅普通盐水","Salt water"),L("仅浓盐水","Brine")}:
                new[]{L("自动","Auto"),L("仅启动","Bootstrap"),L("仅增殖","Breed")};
            return unit.Alpha!=null?L("出货批量 ","Batch ")+unit.BatchKg+" kg":L("模式 · ","Mode · ")+modes[unit.Mode];
        }
        private void Refresh()
        {
            if(unit==null||unit.Stores==null)return;
            state.SetText(unit.Summary());
            info.gameObject.SetActive(!unit.Compact);
            if(!unit.Compact)info.SetText(unit.Data());
            Row(0,ModeLabel()+"  ›");
            Row(1,unit.Alpha!=null?(unit.Ground?L("输出 · 落地","Drop locally"):L("输出 · 轨道","Rail")):
                unit.Breeder!=null?unit.PairText:null);
            Row(2,(unit.Breeder!=null&&unit.TargetReactor()==null)||(unit.Reactor!=null&&unit.Reactor.LinkedBreeder==null)?null:unit.Breeder!=null?L("定位反应堆","Locate reactor"):
                unit.Reactor!=null?L("定位增殖器","Locate breeder"):unit.Alpha!=null?L("定位出碳口","Locate rail"):L("定位淡水出口","Locate water outlet"));
            float residual=unit.Alpha!=null?unit.Stores[1].ExactMassStored()+unit.Stores[4].ExactMassStored():
                unit.Separator!=null?unit.Stores[2].ExactMassStored()+unit.Stores[4].ExactMassStored():0f;
            Row(3,residual<=0f?null:(confirm?L("确认落地 · ","Confirm drop "):L("排出固体余料 ","Eject solids "))+BaiyeUnits.Mass(residual));
            var options=new[]{L("需要干预","Alert"),L("生产中","Running"),L("低储备","Low stock"),L("积压","Backlog"),L("冷却异常","Cooling"),L("已出货","Batch sent")};
            Row(4,L("绿信号 · ","Green · ")+options[unit.SignalMode]+"  ›");
            Row(5,unit.Compact?L("显示运行详情","Show details"):L("收起运行详情","Hide details"));
            Row(6,unit.HideMarks?L("显示辅助标记","Show marks"):L("隐藏辅助标记","Hide marks"));
            Row(7,unit.Quiet?L("恢复动画","Resume motion"):L("减少动态效果","Reduce motion"));
        }
        private void Act(int i)
        {
            if(unit==null)return;
            if(i!=3)confirm=false;
            switch(i){
                case 0:unit.Mode=(unit.Mode+1)%(unit.Reactor!=null?5:unit.Alpha!=null?4:3);break;
                case 1:if(unit.Breeder!=null)unit.NextPair();else unit.Ground=!unit.Ground;break;
                case 2:unit.Locate();return;
                case 3:
                    if(!confirm){confirm=true;break;}
                    confirm=false;unit.Stores[unit.Alpha!=null?1:2].DropAll();unit.Stores[4].DropAll();break;
                case 4:unit.SignalMode=(unit.SignalMode+1)%(unit.Alpha!=null?6:5);break;
                case 5:unit.Compact=!unit.Compact;break;
                case 6:unit.HideMarks=!unit.HideMarks;break;
                case 7:unit.Quiet=!unit.Quiet;break;
            }
            Refresh();
        }
    }

    [HarmonyPatch(typeof(DetailsScreen),"OnPrefabInit")]
    internal static class PlantScreenRegistration
    {
        private static void Postfix(DetailsScreen __instance,List<DetailsScreen.SideScreenRef> ___sideScreens)
        {
            if(___sideScreens==null||___sideScreens.Any(s=>s.screenPrefab is PlantScreen))return;
            var template=___sideScreens.Select(s=>s.screenPrefab).OfType<ButtonMenuSideScreen>().FirstOrDefault();
            var tab=__instance.GetTabOfType(DetailsScreen.SidescreenTabTypes.Config);
            if(template==null || template.buttonPrefab==null || tab?.bodyInstance==null)return;
            var go=new GameObject("BaiyePlantControl",typeof(RectTransform),typeof(LayoutElement));
            go.SetActive(false);go.layer=template.gameObject.layer;go.transform.SetParent(tab.bodyInstance.transform,false);
            var screen=go.AddComponent<PlantScreen>();
            screen.ContentContainer=go;screen.Template=template.buttonPrefab;
            ___sideScreens.Add(new DetailsScreen.SideScreenRef{name="BaiyePlantControl",screenPrefab=screen,screenInstance=screen,tab=DetailsScreen.SidescreenTabTypes.Config});
        }
    }
}
