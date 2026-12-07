using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

// Supersample legacy uGUI glyphs while retaining every existing Text reference and layout.
[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Text))]
public sealed class PaperSharpText : MonoBehaviour
{
    private Text source, proxy;
    private RectTransform rect, proxyRect;
    private string lastText;
    private static readonly Regex SizeTag=new Regex(@"<size=(\d+)>",RegexOptions.CultureInvariant);
    private void OnEnable()
    {
        source=GetComponent<Text>();rect=(RectTransform)transform;
        var go=new GameObject("RetinaGlyphs",typeof(RectTransform),typeof(Text));go.transform.SetParent(transform,false);
        proxy=go.GetComponent<Text>();proxy.raycastTarget=false;proxyRect=(RectTransform)go.transform;
        proxyRect.anchorMin=proxyRect.anchorMax=new Vector2(.5f,.5f);proxyRect.pivot=new Vector2(.5f,.5f);proxyRect.localScale=Vector3.one*.5f;
        source.enabled=false;Copy();
    }
    private void LateUpdate(){Copy();}
    private void Copy()
    {
        if(proxy==null||source==null)return;
        proxyRect.sizeDelta=rect.rect.size*2;proxyRect.anchoredPosition=Vector2.zero;
        proxy.font=source.font;proxy.fontSize=source.fontSize*2;proxy.fontStyle=source.fontStyle;proxy.color=source.color;
        proxy.alignment=source.alignment;proxy.lineSpacing=source.lineSpacing;proxy.supportRichText=source.supportRichText;
        proxy.horizontalOverflow=source.horizontalOverflow;proxy.verticalOverflow=source.verticalOverflow;
        if(lastText!=source.text){lastText=source.text;proxy.text=SizeTag.Replace(lastText??"",m=>"<size="+(int.Parse(m.Groups[1].Value)*2)+">");}
    }
    private void OnDisable()
    {
        if(source!=null)source.enabled=true;
        if(proxy!=null)Destroy(proxy.gameObject);
    }
}
