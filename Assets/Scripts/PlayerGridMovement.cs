using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Windows.Speech;

/// <summary>
/// 第一阶段的学习入口：使用 Input System 练习输入
/// 从 Update 里的第一条提示开始，一次只完成一项并验证。
/// </summary>
public class PlayerGridMovement : MonoBehaviour
{
    [Header("Grid coordinates (not world Y)")]
    public Vector2Int gridPosition = new Vector2Int(10, 10);
    private Vector2Int Direction;

    public int gridWidth = 20;
    public int gridHeight = 20;

    [Header("Movement settings")]
    public float cellSize = 1f;

    public float moveInterval = 0.1f;
    private float clock = 0.0f;

    //private Vector2Int ReadDirection();  //普通C#不用提前申明

    [SerializeField] private Obstacle obstacle;
    [SerializeField] private Snake snake;

    //增加一个用来判断游戏是否结束的变量
    [SerializeField]public bool GameOver = false;


    //碰到蛇身就眩晕的功能
    private bool isStunned;
    private float stunDuration = 0.70f;
    private float stunTimer = 0.0f;

    //冲刺功能
    [SerializeField]  private bool isRunning = false;
    [SerializeField] private float speedMultiplier = 2.0f;
    private float currentMoveSpeed ;

    [Header("Stamina — one data source")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaDrainRate = 30f;
    [SerializeField] private float staminaRestore = 30f;
    public float CurrentStamina { get; private set; }
    public float MaxStamina => maxStamina;
    public bool IsStunned => isStunned;
    public bool IsSprinting => isRunning && !isStunned && !GameOver;
    public Vector2Int MoveDirection => Direction;
    public float CurrentMoveInterval => Mathf.Max(.02f, currentMoveSpeed);
    public event System.Action<Vector2Int, Vector2Int, bool> Moved;
    public event System.Action Stunned;
    public event System.Action Bumped;
    private float nextContactTime;
    private void Awake() { CurrentStamina = maxStamina; }
    public void RestoreStamina() { CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + staminaRestore); }
    public void EndRun()
    {
        GameOver = true;
        isRunning = false;
        if (PaperGameSession.Instance != null) PaperGameSession.Instance.Finish(false);
        else { snake.enabled = false; enabled = false; }
    }

    private void Update()
    {
        if (GameOver || !PaperGameSession.CanSimulate) return;//因为每帧都进行检查，所以直接放在最前面
        Move();
        
    }

    private void Move() {
        isRunning = false;
        clock = clock + Time.deltaTime;
        // 在执行输入和移动逻辑之前，优先检查玩家状态
        // 如果仍处于眩晕状态，则累计时间并提前退出本帧
        if (isStunned) stunTimer += Time.deltaTime; 
        if (stunTimer < stunDuration && isStunned) return;
        else
        {
            stunTimer = 0.0f;
            isStunned = false;
        }

        currentMoveSpeed = moveInterval;
        Run();
        //只读取一个方向，先用 Debug.Log 观察，不移动角色。
        //这里使用的是新版的输入，不是旧版的
        Direction = Vector2Int.zero;


        /*wasPressedThisFrame是最新版InputSystem提供的属性，意思是这个案件是否在当前
        这一帧刚刚被按下*/
        ReadDirection();

        //if (Direction != previousDirection) 
        //{
        //    Debug.Log(Direction);
        //}

        // 用方向计算候选格，再判断它是否在地图内。
        Vector2Int candiPosition = gridPosition + Direction;
        bool isInside = candiPosition.x >= 0 && candiPosition.y >= 0 &&
            candiPosition.x < gridWidth && candiPosition.y < gridHeight;

        // 没按方向键时 Direction 为零，不执行移动，也不重置移动计时。在判断之后对位置进行改变
        if (Direction != Vector2Int.zero && isInside
            && clock > currentMoveSpeed)
        {


            if (snake.IsHead(candiPosition))
            {
                gridPosition = candiPosition;
                EndRun();
                return;
            }
            else if (snake.IsBody(candiPosition))
            {
                //玩家眩晕,记得先开始重置
                if (Time.time >= nextContactTime)
                {
                    nextContactTime = Time.time + 1f;
                    isStunned = true;
                    stunTimer = 0.0f;
                    snake.Grow();
                    Stunned?.Invoke();
                }
            }
            else if (!obstacle.IsOccupied(candiPosition))
            {
                Vector2Int previous = gridPosition;
                gridPosition = candiPosition;
                if (isRunning) CurrentStamina = Mathf.Max(0f, CurrentStamina - staminaDrainRate * currentMoveSpeed);
                Moved?.Invoke(previous, gridPosition, isRunning);
                this.transform.position = new Vector3(
                gridPosition.x * cellSize,
                0f,
                gridPosition.y * cellSize
                );


            }
            else if (Time.time >= nextContactTime)
            {
                nextContactTime = Time.time + 1f;
                snake.Grow();
                Bumped?.Invoke();
            }
            clock = 0.0f;
        }

        //if (Direction != previousDirection && Direction != Vector2Int.zero)
        //{
        //    Debug.Log($"候选格：{candiPosition}，是否在范围内：{isInside}");
        //}


    }

    //获取方向
    private void ReadDirection()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if ((keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame))
        {
            Direction = Vector2Int.up;
        }
        else if ((keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame))
        {
            Direction = Vector2Int.down;
        }
        else if ((keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame))
        {
            Direction = Vector2Int.right;
        }
        else if ((keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame))
        {
            Direction = Vector2Int.left;
        }
        else if ((keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed))
        {
            Direction = Vector2Int.up;
        }
        else if ((keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed))
        {
            Direction = Vector2Int.down;
        }
        else if ((keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed))
        {
            Direction = Vector2Int.right;
        }
        else if ((keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed))
        {
            Direction = Vector2Int.left;
        }
    }

    private void Run()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        //首先先要检测shift的输入，按住shift键进入RUN状态，松开则退出
        //增加表示跑步状态的变量
        float sprintInterval = Mathf.Max(.02f, moveInterval / Mathf.Max(1f, speedMultiplier));
        isRunning = (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed)
            && CurrentStamina >= staminaDrainRate * sprintInterval;
        //Debug.Log(isRunning);
        if (isRunning) currentMoveSpeed = sprintInterval;
    }

}
