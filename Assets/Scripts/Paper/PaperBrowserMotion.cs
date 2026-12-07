using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class PaperGameView
{
    private RectTransform browserPose, browserShadow;
    private PaperSnakeStroke browserStroke;
    private readonly List<Vector2> browserStrokePoints=new List<Vector2>();
    private bool lastStepWasSprint;
    private void ConfigureBrowserMotion()
    {
        browserPose=new GameObject("BrowserBeanPose",typeof(RectTransform)).GetComponent<RectTransform>();browserPose.SetParent(playerActor,false);Place(browserPose,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
        playerShape.SetParent(browserPose,false);webFootLeft.SetParent(browserPose,false);webFootRight.SetParent(browserPose,false);webFootLeft.SetAsFirstSibling();webFootRight.SetAsFirstSibling();playerShape.SetAsLastSibling();
        browserShadow=Actor("PaperContactShadow",Web("Shadow"),playerActor,40);browserShadow.SetAsFirstSibling();
        var go=new GameObject("ContinuousPaperSnake",typeof(RectTransform),typeof(CanvasRenderer),typeof(PaperSnakeStroke));go.transform.SetParent(board,false);var rect=(RectTransform)go.transform;Place(rect,new Vector2(.5f,.5f),Vector2.zero,board.rect.size);browserStroke=go.GetComponent<PaperSnakeStroke>();
    }
    private void ApplyBrowserBeanPose(float side,float pulse)
    {
        if(browserPose==null)return;float unit=side/1000f;bool stunned=player.IsStunned||webPreview==4;
        bool sprint=lastStepWasSprint||webPreview==3;float hop=stunned?0:pulse*(sprint?7:4),stretch=stunned?0:pulse*(sprint?.16f:.075f);
        float breath=webReduced?0:Mathf.Sin(motionTime*2.6f)*.012f;
        browserPose.anchoredPosition=new Vector2(0,hop*unit);
        browserPose.localScale=new Vector3(1+(facing.y==0?stretch:-stretch*.7f)+breath,1+(facing.y!=0?stretch:-stretch*.7f)+breath,1);
        float lean=stunned?(webReduced?0:Mathf.Sin(motionTime*15)*.07f):facing.x*pulse*.10f;
        browserPose.localRotation=Quaternion.Euler(0,0,-lean*Mathf.Rad2Deg);
        playerShape.anchoredPosition=Vector2.zero;playerShape.localScale=Vector3.one;playerShape.localRotation=Quaternion.identity;playerShape.sizeDelta=Vector2.one*64*unit;
        browserShadow.anchoredPosition=new Vector2(0,-13*unit);browserShadow.sizeDelta=new Vector2(64*(1-hop/36f),64)*unit;
        float phase=webPreview==1||webPreview==3?(motionTime*(sprint?10:5))%1:playerStep;
        webFootLeft.anchoredPosition=new Vector2(-11,-12-Mathf.Sin(phase*Mathf.PI*2-1)*pulse*3)*unit;
        webFootRight.anchoredPosition=new Vector2(11,-12-Mathf.Sin(phase*Mathf.PI*2+1)*pulse*3)*unit;
        webFootLeft.sizeDelta=webFootRight.sizeDelta=Vector2.one*64*unit;
        webFootLeft.localRotation=Quaternion.Euler(0,0,.3f*Mathf.Rad2Deg);webFootRight.localRotation=Quaternion.Euler(0,0,-.3f*Mathf.Rad2Deg);
        UpdateWebFace(side);stunRing.gameObject.SetActive(stunned);int i=0;
        foreach(RectTransform star in stunRing){float a=motionTime*3+i++*Mathf.PI*2/3;star.anchoredPosition=new Vector2(Mathf.Cos(a)*27,32+Mathf.Sin(a)*8)*unit;star.sizeDelta=Vector2.one*64*unit;}
    }
    private void UpdateBrowserSnakeStroke()
    {
        if(browserStroke==null)return;browserStrokePoints.Clear();
        foreach(var actor in snakeActors)if(actor.gameObject.activeSelf)browserStrokePoints.Add(actor.anchoredPosition);
        foreach(var bridge in bridges)bridge.gameObject.SetActive(false);
        browserStroke.SetPath(browserStrokePoints,board.rect.width/1000f);
        browserStroke.transform.SetSiblingIndex(foodActor.GetSiblingIndex()+1);
        if(snakeActors.Count>0)snakeActors[0].SetAsLastSibling();
    }
    private void ApplyBrowserLayers()
    {
        foodActor.SetAsLastSibling();
        playerActor.SetAsLastSibling();
        if(browserStroke!=null)browserStroke.transform.SetAsLastSibling();
        if(snakeActors.Count>0)snakeActors[0].SetAsLastSibling();
        foreach(var fleck in flecks)if(fleck.rect.gameObject.activeSelf)fleck.rect.SetAsLastSibling();
        if(webPop!=null&&webPop.gameObject.activeSelf)webPop.rectTransform.SetAsLastSibling();
        if(webBoardState!=null)webBoardState.rectTransform.SetAsLastSibling();
        stateLabel.rectTransform.SetAsLastSibling();
        if(modal.activeSelf)modal.transform.SetAsLastSibling();
    }
}
