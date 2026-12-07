using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

/// <summary>Presentation only: native uGUI, grid-driven paper actors, pooled effects and sampled SFX.</summary>
[DefaultExecutionOrder(100)]
public sealed partial class PaperGameView : MonoBehaviour
{
    public PlayerGridMovement player;
    public Snake snake;
    public Food food;
    public Obstacle obstacle;
    public PaperGameSession session;
    public PaperAudio audioPlayer;
    [SerializeField] private RectTransform board, canvasRect, sidebar, playerActor, playerShape, playerFeet, foodActor, rockActor, warningActor, stunRing;
    [SerializeField] private Image staminaFill;
    [SerializeField] private Text staminaLabel, timerLabel, stateLabel, countLabel, modalTitle, modalBody, muteLabel;
    [SerializeField] private GameObject modal;
    [SerializeField] private Button startButton, pauseButton, continueButton, restartButton, muteButton;
    [SerializeField] private Slider volumeSlider;
    private readonly List<RectTransform> snakeActors = new List<RectTransform>();
    private readonly List<RectTransform> bridges = new List<RectTransform>();
    private readonly List<Vector2> oldSnake = new List<Vector2>();
    private readonly List<Vector2Int> targetSnake = new List<Vector2Int>();
    private readonly HashSet<GameObject> hidden = new HashSet<GameObject>();
    private Vector2 playerFrom, playerTarget;
    private Vector2Int facing = Vector2Int.right;
    private float playerStep = 1f, playerDuration = .15f, snakeStep = 1f, headAngle, desiredHeadAngle, motionTime, displayedStamina = 100f, lastSprintAt = -10f;
    private bool wasWarning, hadObstacle;
    private Font font;
    private Sprite circle, beanSprite, starSprite, rockSprite, paperSprite, whiteSprite;
    private readonly List<Fleck> flecks = new List<Fleck>();
    private sealed class Fleck { public RectTransform rect; public Image image; public Vector2 speed; public float age, duration; }
    private static readonly Color Ink = new Color(.325f, .275f, .22f);
    private static readonly Color Blue = new Color(.28f, .49f, .61f);

    private void LoadStyle()
    {
        circle = Resources.Load<Sprite>("Paper/Art/Snake");
        beanSprite = Resources.Load<Sprite>("Paper/Art/Bean");
        starSprite = Resources.Load<Sprite>("Paper/Art/Star");
        rockSprite = Resources.Load<Sprite>("Paper/Art/Rock");
        paperSprite = Resources.Load<Sprite>("Paper/Art/Paper");
        whiteSprite = Resources.Load<Sprite>("Paper/Art/Dot");
        LoadWebAssets();
        font = Resources.Load<Font>("Paper/PaperNotoSansSC");
        if(font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "Arial" }, 24);
    }
    public void BuildCanvas(Camera camera)
    {
        LoadStyle();
        var go = new GameObject("PaperCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = camera; canvas.planeDistance = 1f; canvas.sortingOrder = 100;
        var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600f, 1000f); scaler.matchWidthOrHeight = .5f;
        canvasRect = go.GetComponent<RectTransform>();
        var backdrop = Box("Desk", canvasRect, new Vector2(.5f,.5f), Vector2.zero, new Vector2(4000,4000), new Color(.90f,.85f,.75f), paperSprite);
        backdrop.raycastTarget = false;
        TextAt("Title",canvasRect,"豆 子 逃 生",new Vector2(.08f,.94f),new Vector2(290,60),38,TextAnchor.MiddleLeft);
        TextAt("Edition",canvasRect,"纸片手账  /  A LITTLE PAPER CHASE",new Vector2(.08f,.895f),new Vector2(480,30),13,TextAnchor.MiddleLeft);
        var stamina = Box("StaminaPaper",canvasRect,new Vector2(.23f,.81f),Vector2.zero,new Vector2(410,90),Color.white,paperSprite);
        Shadow(stamina.gameObject,new Vector2(3,-4),.13f);
        staminaLabel=TextAt("StaminaValue",stamina.rectTransform,"体力   100 / 100",new Vector2(.5f,.67f),new Vector2(360,38),23,TextAnchor.MiddleLeft);
        var track=Box("Track",stamina.rectTransform,new Vector2(.5f,.25f),Vector2.zero,new Vector2(360,14),new Color(.82f,.79f,.66f));
        staminaFill=Box("Fill",track.rectTransform,new Vector2(0,.5f),Vector2.zero,new Vector2(354,9),new Color(.53f,.66f,.31f));
        staminaFill.rectTransform.pivot=new Vector2(0,.5f); staminaFill.rectTransform.anchoredPosition=new Vector2(3,0);
        timerLabel=TextAt("Challenge",canvasRect,"存活挑战\n00 / 90 秒",new Vector2(.59f,.81f),new Vector2(280,90),26,TextAnchor.MiddleCenter);
        pauseButton=MakeButton("Pause",canvasRect,"Ⅱ  暂停",new Vector2(.88f,.81f),new Vector2(150,65));
        var outer=Box("BoardOutline",canvasRect,new Vector2(.37f,.41f),Vector2.zero,new Vector2(730,730),Blue,paperSprite);
        board=Box("Board",outer.rectTransform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(720,720),Color.white,paperSprite).rectTransform;
        board.gameObject.AddComponent<RectMask2D>();
        var tape=Box("Tape",outer.rectTransform,new Vector2(.015f,.99f),Vector2.zero,new Vector2(100,25),new Color(.56f,.75f,.80f,.65f));tape.rectTransform.localRotation=Quaternion.Euler(0,0,35);
        sidebar=Box("Note",canvasRect,new Vector2(.81f,.46f),Vector2.zero,new Vector2(310,450),new Color(1f,.975f,.90f),paperSprite).rectTransform;
        sidebar.localRotation=Quaternion.Euler(0,0,-1); Shadow(sidebar.gameObject,new Vector2(3,-5),.12f);
        TextAt("NoteTitle",sidebar,"今天，别被吃掉。",new Vector2(.5f,.87f),new Vector2(270,60),27,TextAnchor.MiddleCenter);
        TextAt("Instructions",sidebar,"你是蓝色豆子，不是蛇。\n\n星星补充体力，蛇也会变长。\nShift 消耗体力加速。\n\n碰蛇身会晕，碰蛇头就结束。",new Vector2(.5f,.60f),new Vector2(260,190),18,TextAnchor.MiddleLeft);
        startButton=MakeButton("Start",sidebar,"开始逃生  ↗",new Vector2(.5f,.25f),new Vector2(250,54));
        countLabel=TextAt("Count",sidebar,"已收集 0 颗",new Vector2(.5f,.10f),new Vector2(260,35),15,TextAnchor.MiddleCenter);
        stateLabel=TextAt("Status",canvasRect,"准备就绪 · 20 × 20",new Vector2(.37f,.045f),new Vector2(660,32),16,TextAnchor.MiddleCenter);
        TextAt("Keys",canvasRect,"WASD / 方向键 移动     Shift 冲刺     Esc 暂停",new Vector2(.37f,.075f),new Vector2(760,35),16,TextAnchor.MiddleCenter);
        muteButton=MakeButton("Mute",canvasRect,"音效：开",new Vector2(.79f,.13f),new Vector2(150,45));
        muteLabel=muteButton.GetComponentInChildren<Text>();
        var sliderGO=new GameObject("Volume",typeof(RectTransform),typeof(Slider));sliderGO.transform.SetParent(canvasRect,false);
        var vr=sliderGO.GetComponent<RectTransform>();Place(vr,new Vector2(.81f,.075f),Vector2.zero,new Vector2(230,24));
        var bg=Box("Background",vr,new Vector2(.5f,.5f),Vector2.zero,new Vector2(230,7),new Color(.70f,.66f,.54f));
        var handle=Box("Handle",vr,new Vector2(.5f,.5f),Vector2.zero,new Vector2(20,20),Blue,whiteSprite);
        volumeSlider=sliderGO.GetComponent<Slider>();volumeSlider.handleRect=handle.rectTransform;volumeSlider.targetGraphic=handle;volumeSlider.minValue=0;volumeSlider.maxValue=1;
        var handleArea=new GameObject("HandleArea",typeof(RectTransform)).GetComponent<RectTransform>();handleArea.SetParent(vr,false);Place(handleArea,new Vector2(.5f,.5f),Vector2.zero,new Vector2(210,24));handle.rectTransform.SetParent(handleArea,false);
        foodActor=Actor("FoodSticker",starSprite,board,32);
        rockActor=Actor("ObstacleSticker",rockSprite,board,34);rockActor.gameObject.SetActive(false);
        warningActor=Actor("ObstacleWarning",whiteSprite,board,33);warningActor.GetComponent<Image>().color=new Color(.86f,.67f,.30f,.2f);
        var exclamation=TextAt("WarningMark",warningActor,"!",new Vector2(.5f,.5f),new Vector2(32,32),26,TextAnchor.MiddleCenter);exclamation.color=new Color(.65f,.44f,.17f);
        warningActor.gameObject.SetActive(false);
        playerActor=new GameObject("PlayerActor",typeof(RectTransform)).GetComponent<RectTransform>();playerActor.SetParent(board,false);
        playerFeet=Actor("Feet",whiteSprite,playerActor,18);playerFeet.GetComponent<Image>().color=new Color(.28f,.58f,.62f);playerFeet.anchoredPosition=new Vector2(0,-10);playerFeet.sizeDelta=new Vector2(23,6);
        playerShape=Actor("BeanSticker",beanSprite,playerActor,32);
        var eyes=TextAt("Face",playerShape,"••",new Vector2(.54f,.54f),new Vector2(24,20),19,TextAnchor.MiddleCenter);eyes.color=Ink;
        stunRing=new GameObject("StunStars",typeof(RectTransform)).GetComponent<RectTransform>();stunRing.SetParent(playerActor,false);
        for(int i=0;i<3;i++){var star=Actor("Star"+i,starSprite,stunRing,9);star.anchoredPosition=new Vector2(Mathf.Cos(i*2*Mathf.PI/3)*23,20+Mathf.Sin(i*2*Mathf.PI/3)*7);}
        stunRing.gameObject.SetActive(false);
        for(int i=0;i<24;i++){var image=Box("PaperFleck"+i,board,new Vector2(.5f,.5f),Vector2.zero,new Vector2(6,3),Color.white);image.gameObject.SetActive(false);flecks.Add(new Fleck{rect=image.rectTransform,image=image});}
        var cover=Box("Modal",canvasRect,new Vector2(.37f,.41f),Vector2.zero,new Vector2(540,320),Color.white,paperSprite);Shadow(cover.gameObject,new Vector2(5,-8),.2f);
        modal=cover.gameObject;modalTitle=TextAt("Heading",cover.rectTransform,"歇一小会儿",new Vector2(.5f,.76f),new Vector2(500,65),35,TextAnchor.MiddleCenter);
        modalBody=TextAt("Body",cover.rectTransform,"暂停期间，蛇和时间都会等你。",new Vector2(.5f,.53f),new Vector2(470,70),20,TextAnchor.MiddleCenter);
        continueButton=MakeButton("Continue",cover.rectTransform,"继续逃生",new Vector2(.29f,.23f),new Vector2(185,55));
        restartButton=MakeButton("Restart",cover.rectTransform,"重新开始",new Vector2(.72f,.23f),new Vector2(185,55));modal.SetActive(false);
        if(Object.FindAnyObjectByType<EventSystem>()==null){var es=new GameObject("PaperEventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));es.transform.SetParent(transform,false);es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
    }
    private void Start()
    {
        LoadStyle();
        if(player==null || snake==null || session==null) { enabled=false;return; }
        playerFrom=playerTarget=player.gridPosition;
        startButton.onClick.AddListener(()=>{audioPlayer.Play("ui");if(session.State==PaperGameSession.RunState.Ready)session.Begin();else session.Restart();});pauseButton.onClick.AddListener(session.TogglePause);
        continueButton.onClick.AddListener(session.TogglePause);restartButton.onClick.AddListener(session.Restart);
        muteButton.onClick.AddListener(audioPlayer.ToggleMute);volumeSlider.SetValueWithoutNotify(audioPlayer.Level);volumeSlider.onValueChanged.AddListener(audioPlayer.SetLevel);
        player.Moved+=OnPlayerMoved;player.Stunned+=OnStunned;player.Bumped+=OnBumped;food.PickedUp+=OnPickup;session.StateChanged+=OnState;
        // Effect objects are baked in the scene; bind rather than recreate their hierarchy.
        if(flecks.Count==0)foreach(Transform t in board)if(t.name.StartsWith("PaperFleck"))flecks.Add(new Fleck{rect=(RectTransform)t,image=t.GetComponent<Image>()});
        BindWebDetails();ConfigureBrowserMotion(); HideOriginal(player.gameObject);UpdateState();
    }
    private void OnDestroy()
    {
        if(obstacle!=null)obstacle.Changed-=OnWebObstacle;
        if(player!=null){player.Moved-=OnPlayerMoved;player.Stunned-=OnStunned;player.Bumped-=OnBumped;}
        if(food!=null)food.PickedUp-=OnPickup;if(session!=null)session.StateChanged-=OnState;
    }
    private void OnPlayerMoved(Vector2Int from,Vector2Int to,bool sprint)
    {
        float t=Mathf.Clamp01(playerStep);playerFrom=Vector2.Lerp(playerFrom,playerTarget,1-(1-t)*(1-t));playerTarget=to;playerStep=0;playerDuration=sprint?.07f:.13f;lastStepWasSprint=sprint;facing=to-from;
        if(sprint){if(Time.time-lastSprintAt>.25f)audioPlayer.Play("sprint");lastSprintAt=Time.time;Emit(from,2,new Color(.39f,.74f,.79f),.23f);}
    }
    private void OnStunned(){audioPlayer.Play("stun");}
    private void OnBumped(){audioPlayer.Play("bump");}
    private void OnPickup(Vector2Int position){audioPlayer.Play("pickup");Emit(position,9,new Color(.91f,.73f,.35f),.65f);webPopUntil=Time.unscaledTime+.75f;}
    private void OnState(PaperGameSession.RunState state)
    {
        audioPlayer.StopAll();
        if(state==PaperGameSession.RunState.Won){audioPlayer.Play("win");Emit(player.gridPosition,18,new Color(.91f,.73f,.35f),.8f);}
        else if(state==PaperGameSession.RunState.Lost)audioPlayer.Play("lose");else audioPlayer.Play("ui");
        UpdateState();
    }
    private void UpdateState()
    {
        var state=session.State;bool paused=state==PaperGameSession.RunState.Paused;
        modal.SetActive(paused || state==PaperGameSession.RunState.Won || state==PaperGameSession.RunState.Lost);
        continueButton.gameObject.SetActive(paused);startButton.interactable=true;startButton.GetComponentInChildren<Text>().text=state==PaperGameSession.RunState.Ready?"开始逃生 ↗":"重新开始 ↗";
        pauseButton.interactable=state==PaperGameSession.RunState.Playing || paused;
        modalTitle.text=paused?"歇一小会儿":state==PaperGameSession.RunState.Won?"今天，逃掉了！":"哎呀，被发现了。";
        modalBody.text=paused?"暂停期间，蛇和时间都会等你。":"存活 "+session.Elapsed.ToString("0.0")+" 秒 · 收集 "+session.Collected+" 颗星星";
        if(modal.activeSelf && EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(paused?continueButton.gameObject:restartButton.gameObject);
    }
    private void LateUpdate()
    {
        if(board==null || player==null || session==null)return;
        float dt=webPreview>0?Time.unscaledDeltaTime:session.State==PaperGameSession.RunState.Playing?Time.deltaTime:0f;motionTime+=dt;
        var outer=(RectTransform)board.parent;float side=board.rect.width;
        float cell=side*.0475f;
        playerStep=Mathf.Min(1f,playerStep+dt/Mathf.Max(.02f,playerDuration));
        if(session.State==PaperGameSession.RunState.Lost){playerFrom=playerTarget=player.gridPosition;playerStep=1f;}
        float ease=1f-(1f-playerStep)*(1f-playerStep),pulse=webReduced?0f:webPreview==1||webPreview==3?Mathf.Sin((motionTime*(webPreview==3?10:5)%1)*Mathf.PI):Mathf.Sin(playerStep*Mathf.PI);
        playerActor.anchoredPosition=Grid(Vector2.Lerp(playerFrom,playerTarget,ease));
        ApplyBrowserBeanPose(side,pulse);
        UpdateSnake(dt,cell);HideOriginal(food.FoodInstance);HideOriginal(obstacle.CurrentInstance);
        foodActor.gameObject.SetActive(food.FoodInstance!=null);foodActor.anchoredPosition=Grid(food.foodPosition);foodActor.sizeDelta=Vector2.one*side*.064f;
        UpdateWebObstacles(side);
        displayedStamina=Mathf.Lerp(displayedStamina,player.CurrentStamina,1-Mathf.Exp(-Time.unscaledDeltaTime*12));
        staminaFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,302*Mathf.Clamp01(displayedStamina/player.MaxStamina));
        staminaFill.color=player.CurrentStamina<15?new Color(.74f,.39f,.33f):player.CurrentStamina<35?new Color(.79f,.64f,.30f):Color.white;
        staminaLabel.text=Mathf.CeilToInt(player.CurrentStamina)+" / "+player.MaxStamina.ToString("0");
        timerLabel.text="<size=11><color=#927650>存活挑战</color></size>\n<size=33>"+Mathf.FloorToInt(session.Elapsed).ToString("00")+"</size><size=18><color=#a99879> / 90 秒</color></size>";
        countLabel.text="已收集 "+session.Collected+" 颗 · 蛇长 "+snake.Length+" 节";muteLabel.text=audioPlayer.Muted?"音效：静音":"音效：开";
        stateLabel.text=session.State==PaperGameSession.RunState.Ready?"准备就绪 · 20 × 20":session.State==PaperGameSession.RunState.Paused?"已暂停":player.IsStunned?"眩晕中 · 蛇仍在移动":player.CurrentStamina<3?"体力不足 · 寻找星星":"收集星星，补充体力";
        UpdateWebHUD();
        float fdt=session.State==PaperGameSession.RunState.Won?Time.unscaledDeltaTime:dt;
        foreach(var f in flecks)if(f.rect.gameObject.activeSelf){f.age+=fdt;if(f.age>=f.duration){f.rect.gameObject.SetActive(false);continue;}f.speed+=Vector2.down*70*fdt;f.rect.anchoredPosition+=f.speed*fdt;f.rect.Rotate(0,0,80*fdt);var c=f.image.color;c.a=1-f.age/f.duration;f.image.color=c;}
    }
    private void UpdateSnake(float dt,float cell)
    {
        var now=new List<Vector2Int>(snake.Segments);bool changed=now.Count!=targetSnake.Count;
        if(!changed)for(int i=0;i<now.Count;i++)if(now[i]!=targetSnake[i]){changed=true;break;}
        if(changed){oldSnake.Clear();foreach(var p in targetSnake)oldSnake.Add(p);if(oldSnake.Count==0)foreach(var p in now)oldSnake.Add(p);while(oldSnake.Count<now.Count)oldSnake.Add(oldSnake[oldSnake.Count-1]);if(now.Count>0){Vector2 d=(Vector2)now[0]-oldSnake[0];if(d.sqrMagnitude>.01f)desiredHeadAngle=Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg;}targetSnake.Clear();targetSnake.AddRange(now);snakeStep=0;}
        snakeStep=Mathf.Min(1,snakeStep+dt/Mathf.Max(.02f,snake.moveInterval));
        if(session.State==PaperGameSession.RunState.Lost)snakeStep=1f;
        while(snakeActors.Count<now.Count){int i=snakeActors.Count;var actor=Actor(i==0?"SnakeHead":"SnakeBody"+i,circle,board,cell*.94f);snakeActors.Add(actor);if(i>0){var bridge=Actor("SnakeJoin"+i,whiteSprite,board,cell);bridge.SetAsFirstSibling();bridges.Add(bridge);}}
        for(int i=0;i<snakeActors.Count;i++){bool visible=i<now.Count;snakeActors[i].gameObject.SetActive(visible);if(!visible)continue;var p=webPreview==1?WebSnakePoint(motionTime*3-i):Vector2.Lerp(oldSnake[i],now[i],snakeStep);snakeActors[i].anchoredPosition=Grid(p);snakeActors[i].sizeDelta=Vector2.one*board.rect.width*.064f;snakeActors[i].GetComponent<Image>().enabled=i==0;snakeActors[i].GetComponent<Image>().sprite=i==0?webHead:i==now.Count-1?webTail:i%2==0?webBodyB:circle;if(i<snake.SegmentObjects.Count)HideOriginal(snake.SegmentObjects[i]);}
        if(webPreview==1){Vector2 d=WebSnakePoint(motionTime*3+.02f)-WebSnakePoint(motionTime*3);desiredHeadAngle=Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg;}
        headAngle=Mathf.LerpAngle(headAngle,desiredHeadAngle,1-Mathf.Exp(-22*dt));if(snakeActors.Count>0)snakeActors[0].localRotation=Quaternion.Euler(0,0,headAngle);
        /* Legacy connector quads are replaced by a continuous round-joined vector stroke.
        for(int i=0;i<bridges.Count;i++){bool valid=i+1<now.Count;bridges[i].gameObject.SetActive(valid);if(!valid)continue;Vector2 a=snakeActors[i].anchoredPosition,b=snakeActors[i+1].anchoredPosition;bridges[i].anchoredPosition=(a+b)*.5f;bridges[i].sizeDelta=new Vector2(Vector2.Distance(a,b)+cell*.30f,cell*1.04f);bridges[i].localRotation=Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);StyleWebBridge(bridges[i],cell);}
        */
        UpdateBrowserSnakeStroke();
        // The pursuing snake covers the bean at contact; board labels stay readable.
        ApplyBrowserLayers();
    }
    private Vector2 Grid(Vector2 p)=>new Vector2(.04875f+p.x*.0475f-.5f,.04875f+p.y*.0475f-.5f)*board.rect.width;
    private void HideOriginal(GameObject go){if(go==null || !hidden.Add(go))return;foreach(var r in go.GetComponentsInChildren<Renderer>())r.enabled=false;}
    private void Emit(Vector2Int position,int count,Color color,float duration)
    {
        int emitted=0;foreach(var f in flecks){if(f.rect.gameObject.activeSelf)continue;f.age=0;f.duration=duration;f.rect.anchoredPosition=Grid(position);f.rect.sizeDelta=new Vector2(6,3);f.speed=Random.insideUnitCircle*75+Vector2.up*25;f.image.color=color;f.rect.gameObject.SetActive(true);f.rect.SetAsLastSibling();if(++emitted>=count)break;}
    }
    private RectTransform Actor(string name,Sprite sprite,Transform parent,float size)=>Box(name,parent,new Vector2(.5f,.5f),Vector2.zero,Vector2.one*size,Color.white,sprite).rectTransform;
    private static void Place(RectTransform r,Vector2 anchor,Vector2 pos,Vector2 size){r.anchorMin=r.anchorMax=anchor;r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;}
    private Image Box(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size,Color color,Sprite sprite=null)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var image=go.GetComponent<Image>();image.color=color;image.sprite=sprite;image.raycastTarget=false;Place(image.rectTransform,anchor,pos,size);return image;
    }
    private Text TextAt(string name,Transform parent,string value,Vector2 anchor,Vector2 size,int pixels,TextAnchor align)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);var text=go.GetComponent<Text>();text.font=font;text.fontStyle=FontStyle.Bold;text.text=value;text.fontSize=pixels;text.color=Ink;text.alignment=align;text.raycastTarget=false;Place(text.rectTransform,anchor,Vector2.zero,size);return text;
    }
    private Button MakeButton(string name,Transform parent,string value,Vector2 anchor,Vector2 size)
    {
        var image=Box(name,parent,anchor,Vector2.zero,size,Blue,paperSprite);image.raycastTarget=true;var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
        var label=TextAt("Label",image.rectTransform,value,new Vector2(.5f,.5f),size-Vector2.one*6,20,TextAnchor.MiddleCenter);label.color=new Color(1,.98f,.91f);
        Shadow(image.gameObject,new Vector2(2,-3),.15f);return button;
    }
    private static void Shadow(GameObject go,Vector2 distance,float alpha){var shadow=go.AddComponent<Shadow>();shadow.effectColor=new Color(.3f,.24f,.15f,alpha);shadow.effectDistance=distance;}
}



