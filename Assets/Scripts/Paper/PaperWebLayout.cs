using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 网页 1120×1000 桌面排版的原生 uGUI 对应。保留已连接的 Canvas 与控件引用。
public sealed partial class PaperGameView
{
    [SerializeField] private RectTransform webRoot;
    [SerializeField] private Text webBoardState, webStaminaState, webSoundState;
    [SerializeField] private RectTransform webFootLeft, webFootRight, webEyeLeft, webEyeRight;
    [SerializeField] private Button webExitPreview;
    private Sprite webHead, webBodyB, webTail, webFoot;
    private readonly List<RectTransform> webRocks=new List<RectTransform>();
    private int webPreview;
    private bool webPausedByPreview, webReduced;
    private float webPopUntil;
    private Text webPop;
    private Sprite Web(string name)=>Resources.Load<Sprite>("Paper/Web/"+name);

    public bool InWebPreview => webPreview>0;
    private Vector2 WebSnakePoint(float distance)
    {
        Vector2[] route={new Vector2(12,14),new Vector2(15,14),new Vector2(15,11),new Vector2(12,11)};
        float d=(distance%12+12)%12;int corner=(int)(d/3);return Vector2.Lerp(route[corner],route[(corner+1)%4],(d%3)/3);
    }
    private void StyleWebBridge(RectTransform bridge,float cell)
    {
        bridge.GetComponent<Image>().sprite=Web("White");bridge.GetComponent<Image>().color=new Color(1,.992f,.945f);
        bridge.sizeDelta=new Vector2(bridge.sizeDelta.x,cell*1.20f);
        var inner=bridge.Find("Green") as RectTransform;
        if(inner==null){inner=Actor("Green",Web("White"),bridge,cell);inner.GetComponent<Image>().color=new Color(.545f,.651f,.322f);}
        inner.sizeDelta=new Vector2(bridge.sizeDelta.x,cell*1.20f*37/43);
    }
    private void LoadWebAssets()
    {
        if(Web("Bean")==null)return;
        beanSprite=Web("Bean");circle=Web("BodyA");starSprite=Web("Star");rockSprite=Web("Rock");
        paperSprite=Web("Sheet");webHead=Web("Head");webBodyB=Web("BodyB");webTail=Web("Tail");webFoot=Web("Foot");
    }
    private static void WebPlace(RectTransform r,Transform parent,float x,float y,float w,float h)
    {
        r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(.5f,.5f);
        r.anchoredPosition=new Vector2(x+w*.5f,-y-h*.5f);r.sizeDelta=new Vector2(w,h);
    }
    private Image WebBox(string name,Transform parent,float x,float y,float w,float h,string sprite,Color color)
    {
        var image=Box(name,parent,Vector2.zero,Vector2.zero,new Vector2(w,h),color,Web(sprite));
        WebPlace(image.rectTransform,parent,x,y,w,h);
        if(sprite=="Sheet"||sprite=="Note"||sprite=="Label"||sprite=="Blue"||sprite=="Button"||sprite=="Board")image.type=Image.Type.Sliced;
        return image;
    }
    private Text WebText(string name,Transform parent,string value,float x,float y,float w,float h,int size,TextAnchor align=TextAnchor.MiddleLeft)
    {
        var t=TextAt(name,parent,value,Vector2.zero,new Vector2(w,h),size,align);
        WebPlace(t.rectTransform,parent,x,y,w,h);t.fontStyle=FontStyle.Normal;t.color=Ink;t.supportRichText=true;return t;
    }
    private void WebButton(Button b,Transform parent,float x,float y,float w,float h,string label,bool primary=false)
    {
        WebPlace((RectTransform)b.transform,parent,x,y,w,h);
        var im=b.GetComponent<Image>();im.sprite=Web(primary?"Blue":"Button");im.color=Color.white;im.type=Image.Type.Sliced;
        var t=b.GetComponentInChildren<Text>();t.text=label;t.fontSize=primary?15:12;t.fontStyle=primary?FontStyle.Bold:FontStyle.Normal;t.color=primary?new Color(1,.976f,.914f):Ink;
        var r=t.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(2,0);r.offsetMax=new Vector2(-2,0);
        var shadow=b.GetComponent<Shadow>();if(shadow!=null){shadow.effectDistance=new Vector2(1,-2);shadow.effectColor=new Color(.3f,.25f,.15f,.15f);}
    }
    private Button WebNewButton(string name,Transform parent,float x,float y,float w,float h,string label)
    {
        var b=MakeButton(name,parent,label,Vector2.zero,new Vector2(w,h));WebButton(b,parent,x,y,w,h,label);return b;
    }
    public void ApplyWebLayout()
    {
        LoadStyle();
        var scaler=canvasRect.GetComponent<CanvasScaler>();scaler.referenceResolution=new Vector2(1120,1000);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        if(webRoot==null){webRoot=new GameObject("WebDesign1120x1000",typeof(RectTransform)).GetComponent<RectTransform>();webRoot.SetParent(canvasRect,false);Place(webRoot,new Vector2(.5f,.5f),Vector2.zero,new Vector2(1120,1000));}
        var desk=canvasRect.Find("Desk").GetComponent<Image>();desk.sprite=Web("Desk");desk.color=Color.white;desk.type=Image.Type.Tiled;
        var sheet=webRoot.Find("NotebookSheet") as RectTransform;
        if(sheet==null)sheet=WebBox("NotebookSheet",webRoot,34,103,1052,858,"Sheet",Color.white).rectTransform;
        sheet.SetAsFirstSibling();if(sheet.GetComponent<Shadow>()==null)Shadow(sheet.gameObject,new Vector2(0,-4),.16f);
        for(int i=0;i<21;i++)if(webRoot.Find("Hole"+i)==null){var hole=WebBox("Hole"+i,webRoot,76+i*48,96,14,14,"White",new Color(.69f,.60f,.44f));var inset=WebBox("Inset",hole.transform,1,1,12,12,"White",new Color(.77f,.70f,.57f));}
        var title=canvasRect.Find("Title").GetComponent<Text>();WebPlace(title.rectTransform,webRoot,34,43,220,48);title.text="豆子逃生";title.fontSize=39;title.fontStyle=FontStyle.Bold;
        var edition=canvasRect.Find("Edition").GetComponent<Text>();WebPlace(edition.rectTransform,webRoot,34,25,260,16);edition.text="A  L I T T L E  P A P E R  C H A S E";edition.fontSize=11;edition.fontStyle=FontStyle.Normal;
        if(webRoot.Find("EditionStamp")==null){var stamp=WebText("EditionStamp",webRoot,"纸片\n手账",225,31,50,48,12,TextAnchor.MiddleCenter);stamp.rectTransform.localRotation=Quaternion.Euler(0,0,9);WebText("Meta",webRoot,"UI / VFX DESIGN STUDY\n交互设计预览 · 01",820,34,265,43,12,TextAnchor.MiddleRight);}
        var stamina=(RectTransform)staminaLabel.transform.parent;WebPlace(stamina,webRoot,64,133,350,67);var sim=stamina.GetComponent<Image>();sim.sprite=Web("Label");sim.color=Color.white;sim.type=Image.Type.Sliced;
        WebPlace(staminaLabel.rectTransform,stamina,240,7,92,28);staminaLabel.fontSize=14;staminaLabel.fontStyle=FontStyle.Normal;staminaLabel.alignment=TextAnchor.MiddleRight;
        if(stamina.Find("StaminaTitle")==null)WebText("StaminaTitle",stamina,"体力",18,7,48,29,22).fontStyle=FontStyle.Bold;
        webStaminaState=stamina.Find("StaminaState")?.GetComponent<Text>()??WebText("StaminaState",stamina,"补给恢复",74,9,120,25,12);
        var track=(RectTransform)staminaFill.transform.parent;WebPlace(track,stamina,18,44,312,12);track.GetComponent<Image>().color=new Color(.46f,.4f,.29f);
        staminaFill.sprite=Web("Fill");staminaFill.color=Color.white;staminaFill.type=Image.Type.Tiled;staminaFill.rectTransform.anchorMin=staminaFill.rectTransform.anchorMax=new Vector2(0,.5f);staminaFill.rectTransform.pivot=new Vector2(0,.5f);staminaFill.rectTransform.anchoredPosition=new Vector2(3,0);staminaFill.rectTransform.sizeDelta=new Vector2(302,6);
        WebPlace(timerLabel.rectTransform,webRoot,610,134,210,65);timerLabel.fontSize=26;timerLabel.fontStyle=FontStyle.Bold;timerLabel.verticalOverflow=VerticalWrapMode.Overflow;timerLabel.horizontalOverflow=HorizontalWrapMode.Overflow;
        WebButton(pauseButton,webRoot,964,142,49,49,"Ⅱ");pauseButton.GetComponentInChildren<Text>().fontSize=20;
        var outer=(RectTransform)board.parent;WebPlace(outer,webRoot,64,223,680,680);outer.GetComponent<Image>().sprite=Web("Blue");outer.GetComponent<Image>().color=Color.white;outer.GetComponent<Image>().type=Image.Type.Sliced;
        Place(board,new Vector2(.5f,.5f),Vector2.zero,new Vector2(674,674));board.GetComponent<Image>().sprite=Web("Board");board.GetComponent<Image>().color=Color.white;board.GetComponent<Image>().type=Image.Type.Sliced;
        var tape=outer.Find("Tape") as RectTransform;WebPlace(tape,outer,-17,5,79,23);tape.localRotation=Quaternion.Euler(0,0,39);tape.GetComponent<Image>().sprite=Web("Tape");tape.GetComponent<Image>().color=Color.white;
        if(outer.Find("BottomTape")==null){var t=WebBox("BottomTape",outer,618,651,79,23,"Tape",new Color(1,.86f,.48f,.8f));t.rectTransform.localRotation=Quaternion.Euler(0,0,38);}
        WebPlace(sidebar,webRoot,810,237,245,280);sidebar.localRotation=Quaternion.Euler(0,0,-1);sidebar.GetComponent<Image>().sprite=Web("Note");sidebar.GetComponent<Image>().type=Image.Type.Sliced;sidebar.GetComponent<Image>().color=Color.white;
        if(sidebar.Find("NoteTape")==null)WebBox("NoteTape",sidebar,70,-10,72,22,"Tape",new Color(.83f,.74f,.55f,.65f));
        var nt=sidebar.Find("NoteTitle").GetComponent<Text>();WebPlace(nt.rectTransform,sidebar,21,19,220,43);nt.fontSize=25;nt.fontStyle=FontStyle.Bold;
        var ins=sidebar.Find("Instructions").GetComponent<Text>();WebPlace(ins.rectTransform,sidebar,21,68,210,115);ins.fontSize=13;ins.fontStyle=FontStyle.Normal;ins.lineSpacing=1.4f;ins.text="你是<color=#3f8790><b>蓝色豆子</b></color>，不是蛇。\n收集星星，留一点体力逃跑。\n\n每次补给，蛇也会变长。\n碰蛇身会晕，碰蛇头就结束。";
        WebButton(startButton,sidebar,21,191,203,47,"开始逃生 ↗",true);
        WebPlace(countLabel.rectTransform,sidebar,21,244,210,22);countLabel.fontSize=11;countLabel.fontStyle=FontStyle.Normal;countLabel.alignment=TextAnchor.MiddleLeft;
        WebPlace(stateLabel.rectTransform,board,440,635,220,28);stateLabel.fontSize=12;stateLabel.fontStyle=FontStyle.Normal;stateLabel.color=new Color(.44f,.5f,.27f);
        webBoardState=board.Find("BoardState")?.GetComponent<Text>()??WebText("BoardState",board,"准备就绪 · 20 × 20",15,11,200,23,11);
        var keys=canvasRect.Find("Keys").GetComponent<Text>();WebPlace(keys.rectTransform,webRoot,67,918,680,30);keys.fontSize=12;keys.fontStyle=FontStyle.Normal;keys.alignment=TextAnchor.MiddleLeft;keys.text="<b>W A S D</b>  移动     <b>Shift</b> 冲刺     <b>Esc</b> 暂停     <b>R</b> 重开";
        if(webRoot.Find("Legend")==null){WebText("Legend",webRoot,"<color=#68c2cc>●</color>  你 · 按住移动，松开停止\n<color=#e8b64f>●</color>  补给 · 体力 +30，蛇增长\n<color=#a69c8d>●</color>  障碍 · 预警后出现，再消失",822,542,238,97,12).lineSpacing=1.5f;WebText("FxHeading",webRoot,"特效试映 / 暂停玩法",820,656,240,24,11);WebText("FooterStamp",webRoot,"轻一点，也逃得掉",920,919,142,26,12);}
        string[] names={"角色动作","拾取","冲刺","眩晕","预警"};
        for(int i=0;i<5;i++)if(webRoot.Find("Sample"+i)==null)WebNewButton("Sample"+i,webRoot,820+(i%4)*55,690+(i/4)*35,50,29,names[i]);
        webExitPreview=webRoot.Find("ExitPreview")?.GetComponent<Button>()??WebNewButton("ExitPreview",webRoot,876,725,105,29,"返回游玩");webExitPreview.gameObject.SetActive(false);
        WebButton(muteButton,webRoot,820,777,75,28,"音效：开");WebPlace(volumeSlider.GetComponent<RectTransform>(),webRoot,901,778,85,24);
        var bg=volumeSlider.transform.Find("Background") as RectTransform;bg.sizeDelta=new Vector2(85,5);var ha=volumeSlider.transform.Find("HandleArea") as RectTransform;ha.sizeDelta=new Vector2(73,24);volumeSlider.handleRect.sizeDelta=new Vector2(12,18);
        if(webRoot.Find("SoundTest")==null)WebNewButton("SoundTest",webRoot,993,777,48,28,"试听");
        webSoundState=webRoot.Find("SoundState")?.GetComponent<Text>()??WebText("SoundState",webRoot,"点击试听",820,809,230,20,10);
        if(webRoot.Find("Reduced")==null)WebNewButton("Reduced",webRoot,820,839,145,25,"□  减弱动态效果");
        if(webRoot.Find("Caption")==null)WebText("Caption",webRoot,"Unity 可玩版本 · 数值用于试玩 · 采样乐器音效 v4",190,973,740,20,11,TextAnchor.MiddleCenter);
        if(webRoot.Find("SoundCues")==null){WebText("SoundCues",webRoot,"8 种声音试听",820,875,200,18,11);string[] cue={"按钮","补给","冲刺","碰撞","眩晕","预警","成功","失败"};for(int i=0;i<8;i++)WebNewButton("Cue"+i,webRoot,820+i%4*55,899+i/4*28,50,24,cue[i]);}
        UseSimpleSidebar();
        WebPlace(modal.GetComponent<RectTransform>(),outer,100,225,480,230);modal.transform.localRotation=Quaternion.Euler(0,0,2);modal.GetComponent<Image>().sprite=Web("Sheet");modal.GetComponent<Image>().type=Image.Type.Sliced;
        modalTitle.fontSize=36;modalBody.fontSize=13;
        playerShape.GetComponent<Image>().sprite=beanSprite;playerShape.Find("Face").gameObject.SetActive(false);
        foodActor.GetComponent<Image>().sprite=starSprite;rockActor.gameObject.SetActive(false);warningActor.gameObject.SetActive(false);
        if(webEyeLeft==null){webEyeLeft=Actor("LeftEye",whiteSprite,playerShape,3);webEyeRight=Actor("RightEye",whiteSprite,playerShape,3);webEyeLeft.GetComponent<Image>().color=webEyeRight.GetComponent<Image>().color=Ink;}
        if(webFootLeft==null){webFootLeft=Actor("LeftFoot",webFoot,playerActor,30);webFootRight=Actor("RightFoot",webFoot,playerActor,30);webFootLeft.SetAsFirstSibling();webFootRight.SetAsFirstSibling();}
        playerFeet.gameObject.SetActive(false);
        int idx=0;foreach(Transform t in stunRing){t.GetComponent<Image>().sprite=Web("TinyStar");idx++;}
        foreach(var t in GetComponentsInChildren<Text>(true))t.raycastTarget=false;
    }
    private void BindWebDetails()
    {
        UseSimpleSidebar();
        obstacle.Changed+=OnWebObstacle;
        var os=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Noto Sans SC","Arial"},16);
        var kai=Font.CreateDynamicFontFromOSFont(new[]{"KaiTi","STKaiti","Microsoft YaHei"},30);
        foreach(var t in GetComponentsInChildren<Text>(true)){t.font=os;if(t.name=="Title"||t.name=="NoteTitle"||t.name=="StaminaTitle"||t==modalTitle)t.font=kai;}
        for(int i=0;i<5;i++){int n=i+1;webRoot.Find("Sample"+i).GetComponent<Button>().onClick.AddListener(()=>SampleWeb(n));}
        webExitPreview.onClick.AddListener(ExitWebPreview);
        webRoot.Find("Reduced").GetComponent<Button>().onClick.AddListener(()=>{webReduced=!webReduced;webRoot.Find("Reduced").GetComponentInChildren<Text>().text=(webReduced?"☑":"□")+"  减弱动态效果";});
        webRoot.Find("SoundTest").GetComponent<Button>().onClick.AddListener(()=>{audioPlayer.Play("pickup");webSoundState.text="已播放 · 补给";});
        string[] cues={"ui","pickup","sprint","bump","stun","warning","win","lose"};for(int i=0;i<8;i++){string c=cues[i];webRoot.Find("Cue"+i).GetComponent<Button>().onClick.AddListener(()=>{audioPlayer.Play(c);webSoundState.text="已播放 · "+c;});}
        webPop=WebText("PickupFloat",board,"＋30",0,0,100,32,23,TextAnchor.MiddleCenter);webPop.color=new Color(.46f,.58f,.27f);webPop.gameObject.SetActive(false);
    }
    public void UseSimpleSidebar()
    {
        // 用户确认：正式游戏右侧只保留玩法介绍与开始按钮。
        countLabel.gameObject.SetActive(false);
        muteButton.gameObject.SetActive(false);volumeSlider.gameObject.SetActive(false);
        if(webRoot==null)return;
        foreach(Transform child in webRoot)
        {
            string n=child.name;
            if(n=="Legend"||n=="FxHeading"||n=="ExitPreview"||n=="Reduced"||
                n=="Meta"||n=="Caption"||n.StartsWith("Sample")||n.StartsWith("Sound")||n.StartsWith("Cue"))child.gameObject.SetActive(false);
        }
    }
    private void OnWebObstacle(bool warning){audioPlayer.Play(warning?"warning":"bump");}
    private void UpdateWebFace(float side)
    {
        if(webEyeLeft==null)return;float unit=side/1000f;bool stun=player.IsStunned||webPreview==4;
        foreach(var eye in new[]{webEyeLeft,webEyeRight})
        {
            eye.sizeDelta=new Vector2(stun?9:4.5f,stun?3:10)*unit;
            eye.GetComponent<Image>().color=new Color(.13f,.16f,.16f);
            eye.localRotation=Quaternion.Euler(0,0,stun?45:0);
            var cross=eye.Find("CrossStroke") as RectTransform;
            if(cross==null){cross=Actor("CrossStroke",whiteSprite,eye,9);cross.GetComponent<Image>().color=new Color(.13f,.16f,.16f);}
            cross.gameObject.SetActive(stun);cross.sizeDelta=new Vector2(9,3)*unit;cross.localRotation=Quaternion.Euler(0,0,90);
        }
        webEyeLeft.anchoredPosition=new Vector2(-6+facing.x*3,1.5f+facing.y*3)*unit;webEyeRight.anchoredPosition=new Vector2(7+facing.x*3,1.5f+facing.y*3)*unit;
    }
    private void UpdateWebFeet(float side,float pulse)
    {
        float unit=side/1000f;if(webFootLeft==null)return;
        webFootLeft.sizeDelta=webFootRight.sizeDelta=Vector2.one*64*unit;
        webFootLeft.anchoredPosition=new Vector2(-11,-12+pulse*3)*unit;webFootRight.anchoredPosition=new Vector2(11,-12-pulse*3)*unit;
    }
    private void UpdateWebObstacles(float side)
    {
        while(webRocks.Count<6)webRocks.Add(Actor("WebObstacle"+webRocks.Count,rockSprite,board,side*.064f));
        for(int i=0;i<6;i++)
        {
            bool preview=webPreview==5&&i==5;bool active=i<obstacle.Entries.Count||preview;webRocks[i].gameObject.SetActive(active);if(!active)continue;
            var e=preview?null:obstacle.Entries[i];bool warn=preview||e.Warning;
            webRocks[i].GetComponent<Image>().sprite=warn?Web("Warning"):rockSprite;
            webRocks[i].GetComponent<Image>().color=new Color(1,1,1,warn?(webReduced?.8f:.6f+Mathf.Sin(motionTime*8)*.2f):1);
            webRocks[i].anchoredPosition=Grid(preview?new Vector2Int(8,8):e.Position);webRocks[i].sizeDelta=Vector2.one*side*.064f;
            if(e!=null)HideOriginal(e.Instance);webRocks[i].SetAsFirstSibling();
        }
    }
    private void UpdateWebHUD()
    {
        pauseButton.interactable=webPreview==0&&(session.State==PaperGameSession.RunState.Playing||session.State==PaperGameSession.RunState.Paused);
        if(webPreview==0)stateLabel.text=player.IsStunned?"眩晕中 · 蛇仍在移动":player.CurrentStamina<2.25f?"体力耗尽 · 寻找星星":"收集星星，补充体力";
        webStaminaState.text=player.IsStunned?"暂时眩晕":player.CurrentStamina<2.25f?"体力耗尽":player.CurrentStamina<=25?"体力偏低":"补给恢复";
        webBoardState.text=webPreview>0?"设计预览 · 暂停玩法":session.State==PaperGameSession.RunState.Ready?"准备就绪 · 20 × 20":session.State==PaperGameSession.RunState.Playing?"追逐中 · 20 × 20":session.State==PaperGameSession.RunState.Paused?"已暂停":session.State==PaperGameSession.RunState.Won?"逃生成功":"被蛇头抓住了";
        if(webPreview>0)modal.SetActive(false);
        pauseButton.GetComponentInChildren<Text>().text=session.State==PaperGameSession.RunState.Paused?"▶":"Ⅱ";
        if(webPop!=null){bool show=Time.unscaledTime<webPopUntil;webPop.gameObject.SetActive(show);if(show){webPop.rectTransform.anchorMin=webPop.rectTransform.anchorMax=new Vector2(.5f,.5f);webPop.rectTransform.anchoredPosition=Grid(player.gridPosition)+Vector2.up*(21+(1-(webPopUntil-Time.unscaledTime)/.75f)*16);webPop.rectTransform.SetAsLastSibling();}}
        if(webPreview==1){float c=motionTime*.65f;Vector2[] route={new Vector2(5,7),new Vector2(9,7),new Vector2(9,3),new Vector2(5,3)};int a=(int)c%4;playerActor.anchoredPosition=Grid(Vector2.Lerp(route[a],route[(a+1)%4],c%1));}
    }
    private void SampleWeb(int sample)
    {
        if(webPreview==0){webPausedByPreview=session.State==PaperGameSession.RunState.Playing;if(webPausedByPreview)session.TogglePause();}
        webPreview=sample;webExitPreview.gameObject.SetActive(true);modal.SetActive(false);audioPlayer.Play(sample==2?"pickup":sample==3?"sprint":sample==4?"stun":sample==5?"warning":"ui");
        if(sample==2){Emit(player.gridPosition,9,new Color(.93f,.76f,.35f),.65f);webPopUntil=Time.unscaledTime+.75f;}
    }
    public void ExitWebPreview(){webPreview=0;webExitPreview.gameObject.SetActive(false);if(webPausedByPreview&&session.State==PaperGameSession.RunState.Paused)session.TogglePause();webPausedByPreview=false;UpdateState();}
}
