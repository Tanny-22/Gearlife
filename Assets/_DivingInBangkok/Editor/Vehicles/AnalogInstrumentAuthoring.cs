using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok.EditorTools
{
    public static class AnalogInstrumentAuthoring
    {
        private const string Path="Assets/_DivingInBangkok/Prefabs/Vehicles/PlayerTaxi.prefab";
        [MenuItem("Diving in Bangkok/Vehicles/Restore analog instruments and fit zoom button")]
        public static void Restore()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play Mode first.");
            var root=PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var cluster=root.GetComponentInChildren<InstrumentCluster>(true);
                var so=new SerializedObject(cluster);
                string[] added={"Large Speed","Speed Unit","Fuel Level","Temperature Level","Engine Speed Level","Temperature Symbol","Engine Speed Symbol","Engine Power Symbol"};
                foreach(var name in added){var t=cluster.transform.Find(name);if(t)Object.DestroyImmediate(t.gameObject);}
                foreach(var t in cluster.GetComponentsInChildren<RectTransform>(true))
                    if(t.parent==cluster.transform&&(t.name.EndsWith(" Dial")||t.name=="Digital Readout"))t.gameObject.SetActive(true);
                var readout=(RectTransform)cluster.transform.Find("Digital Readout");
                RestoreText((Text)so.FindProperty("digitalGear").objectReferenceValue,readout,new Vector2(0,15),new Vector2(401,40),29);
                RestoreText((Text)so.FindProperty("digitalDistance").objectReferenceValue,readout,new Vector2(0,-16),new Vector2(402,26),18);
                string[] fields={"left","right","hazards","highBeam","parkingBrake","fuelWarning","engineWarning"};
                Color[] colors={Color.green,Color.green,new Color(1,.65f,.12f),new Color(.2f,.65f,1),new Color(1,.18f,.16f),new Color(1,.65f,.12f),new Color(1,.65f,.12f)};
                for(int i=0;i<fields.Length;i++)
                {
                    var image=(Image)so.FindProperty(fields[i]).objectReferenceValue;
                    var parent=(RectTransform)image.transform.parent;
                    var dim=parent.Find("Unlit Symbol");if(dim)Object.DestroyImmediate(dim.gameObject);
                    parent.sizeDelta=new Vector2(74,32);
                    image.sprite=null;image.type=Image.Type.Simple;image.color=colors[i];image.preserveAspect=false;
                    image.rectTransform.anchoredPosition=Vector2.zero;image.rectTransform.sizeDelta=parent.sizeDelta;
                    var label=parent.Find("Status Label");if(label)label.gameObject.SetActive(true);
                }
                DeliveryVehicleCleanup.Apply(root);
                PrefabUtility.SaveAsPrefabAsset(root,Path);
                AssetDatabase.SaveAssets();
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        private static void RestoreText(Text text,Transform parent,Vector2 position,Vector2 size,int fontSize)
        {
            text.transform.SetParent(parent,false);text.rectTransform.anchoredPosition=position;text.rectTransform.sizeDelta=size;
            text.transform.localScale=Vector3.one;text.fontSize=fontSize;text.fontStyle=FontStyle.Normal;
            text.color=new Color(.549f,.863f,.941f);text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;
        }
        public static void FitStatusIcons(RectTransform cluster)
        {
            var so=new SerializedObject(cluster.GetComponent<InstrumentCluster>());
            so.FindProperty("instrumentCanvas").objectReferenceValue=cluster.GetComponent<Canvas>();
            var gear=(Text)so.FindProperty("digitalGear").objectReferenceValue;
            var readout=(RectTransform)gear.transform.parent;
            readout.localScale=Vector3.one;readout.anchoredPosition=new Vector2(0,-15);readout.sizeDelta=new Vector2(260,160);
            var background=readout.GetComponent<Image>();if(background)background.enabled=false;
            gear.rectTransform.anchoredPosition=Vector2.zero;gear.rectTransform.sizeDelta=new Vector2(260,160);gear.transform.localScale=Vector3.one;
            gear.fontSize=130;gear.fontStyle=FontStyle.Bold;gear.color=new Color(.85f,.95f,1);gear.alignment=TextAnchor.MiddleCenter;
            gear.horizontalOverflow=HorizontalWrapMode.Overflow;gear.verticalOverflow=VerticalWrapMode.Overflow;gear.text="P";
            var distance=(Text)so.FindProperty("digitalDistance").objectReferenceValue;distance.gameObject.SetActive(false);
            so.ApplyModifiedPropertiesWithoutUndo();
            string[] fields={"left","right","hazards","highBeam","parkingBrake","fuelWarning","engineWarning"};
            string[] icons={"left","right","hazard","highbeam","brake","fuel","engine"};
            float[] positions={-330,330,-220,-110,0,110,220};
            Color[] colors={Color.green,Color.green,new Color(1,.65f,.12f),new Color(.2f,.65f,1),new Color(1,.18f,.16f),new Color(1,.65f,.12f),new Color(1,.65f,.12f)};
            for(int i=0;i<fields.Length;i++)
            {
                var image=(Image)so.FindProperty(fields[i]).objectReferenceValue;
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_DivingInBangkok/UI/Icons/Dashboard/"+icons[i]+".png");
                if(!sprite)throw new System.InvalidOperationException("Dashboard icon missing: "+icons[i]);
                var parent=(RectTransform)image.transform.parent;
                parent.anchoredPosition=new Vector2(positions[i],96);parent.sizeDelta=new Vector2(38,38);parent.localScale=Vector3.one;
                // The original slot Image is the rectangular backing. Only the lamp glyph should draw.
                var backing=parent.GetComponent<Image>();if(backing&&backing!=image)backing.enabled=false;
                var label=parent.Find("Status Label");if(label)label.gameObject.SetActive(false);
                var dim=parent.Find("Unlit Symbol");if(dim)dim.gameObject.SetActive(false);
                image.sprite=sprite;image.type=Image.Type.Simple;image.preserveAspect=true;image.color=colors[i];image.raycastTarget=false;
                image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,.5f);
                image.rectTransform.anchoredPosition=Vector2.zero;image.rectTransform.sizeDelta=parent.sizeDelta;
            }
        }
        public static void EnsureZoom(GameObject root)
        {
            var controller=root.GetComponent<TaxiCameraController>();
            var cluster=root.GetComponentInChildren<InstrumentCluster>(true);
            var so=new SerializedObject(controller);
            so.FindProperty("instrumentTarget").objectReferenceValue=cluster.transform;
            so.FindProperty("instrumentZoomFieldOfView").floatValue=18;
            so.ApplyModifiedPropertiesWithoutUndo();
            var canvas=root.GetComponentsInChildren<Canvas>(true).Single(c=>c.name=="Cockpit Canvas");
            var existing=canvas.transform.Find("Instrument Zoom Button");
            Button button;
            if(existing)button=existing.GetComponent<Button>();
            else
            {
                var go=new GameObject("Instrument Zoom Button",typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(canvas.transform,false);
                button=go.GetComponent<Button>();button.targetGraphic=go.GetComponent<Image>();button.targetGraphic.color=new Color(.12f,.19f,.23f,.95f);
                var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=new Vector2(1,0);rect.pivot=new Vector2(1,0);
                rect.anchoredPosition=new Vector2(-24,120);rect.sizeDelta=new Vector2(210,42);
                var label=new GameObject("Label",typeof(RectTransform),typeof(Text));label.transform.SetParent(go.transform,false);
                var labelRect=(RectTransform)label.transform;labelRect.anchorMin=Vector2.zero;labelRect.anchorMax=Vector2.one;labelRect.offsetMin=labelRect.offsetMax=Vector2.zero;
                var text=label.GetComponent<Text>();text.font=root.GetComponentsInChildren<Text>(true).First(t=>t.font).font;text.fontSize=16;
                text.text="INSTRUMENTS [P]";text.color=Color.white;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
            }
            // Keep the authored button event stable on repeated layout/refit runs.
            var serialized=new SerializedObject(button);serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls").arraySize=0;serialized.ApplyModifiedPropertiesWithoutUndo();
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick,controller.ToggleInstrumentZoom);
        }
    }
}
