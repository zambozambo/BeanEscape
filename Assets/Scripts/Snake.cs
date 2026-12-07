using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Snake : MonoBehaviour   //代码装载了MonoBehaviour之后才能挂载到物体上
{
    private LinkedList<Vector2Int> segments = new LinkedList<Vector2Int>(); //双向列表
    Vector2Int headPosition = new Vector2Int(14, 14);
    Vector2Int newHeadPosition;
    Vector2Int direction = new Vector2Int(1, 0);

    [SerializeField] private GameObject snakeHeadPrefab;
    [SerializeField] private GameObject snakeBodyPrefab;

    private List<GameObject> segmentObjects = new List<GameObject>();

    public float moveInterval = 1.0f;
    private float clock = 0.0f;

    //蛇的长度
    private int pendingGrowth = 0;

    //获取玩家坐标
    [SerializeField] private PlayerGridMovement player;

    //BFS下一个坐标

    [SerializeField] private Obstacle obstacle;
    public IEnumerable<Vector2Int> Segments => segments;
    public IReadOnlyList<GameObject> SegmentObjects => segmentObjects;
    public Vector2Int HeadPosition => headPosition;
    public int Length => segments.Count;
    public int PendingGrowth => pendingGrowth;
    private void Start()
    {
        // 网页预览的七节初始造型，保留原链表移动与 BFS。
        foreach (var p in new[] { new Vector2Int(14,14), new Vector2Int(13,14),
            new Vector2Int(12,14), new Vector2Int(12,13), new Vector2Int(12,12),
            new Vector2Int(13,12), new Vector2Int(14,12) }) segments.AddLast(p);
        //Debug.Log(segments.Count);
        //Debug.Log(segments.First.Value);
        //Debug.Log(segments.Last.Value);

        Build();


        //Debug.Log(segmentObjects.Count);
    }

    private void Update()
    {
        if (!PaperGameSession.CanSimulate || player.GameOver) return;
        clock = clock + Time.deltaTime;
        if (clock >= moveInterval)
        {
            bool judge = UpdateDirection();
            newHeadPosition = headPosition + direction;
            if (Test(newHeadPosition) && !IsBlockedForSnakeStep(newHeadPosition) && judge) //检测下一个位置是否越界
            {
                Move();
                if (newHeadPosition == player.gridPosition)
                {
                    player.EndRun();
                }
            }
            clock = clock - moveInterval;
        }
    }
    private void Build()
    {
        Vector3 worldPosition = Vector3.zero;
        foreach (Vector2Int position in segments)
        {
            worldPosition = new Vector3(position.x, 0.5f, position.y);
            if (position == headPosition)
            {
                segmentObjects.Add(Instantiate(snakeHeadPrefab, worldPosition, Quaternion.identity));
            }
            else
            {
                segmentObjects.Add(Instantiate(snakeBodyPrefab, worldPosition, Quaternion.identity));
            }

        }
    }

    /*蛇的移动，更新完蛇头位置，
    修正链表之后根据segments的现有坐标对segmentObjects的Prefabs的位置进行移动
    */
    private void Move()
    {
        headPosition = headPosition + direction;
        segments.AddFirst(headPosition);
        if (pendingGrowth == 0) segments.RemoveLast(); //Removelast直接删除链表最后一个节点
        else
        {
            //根据蛇尾和蛇尾前一个位置的两者向量之差来确定增加的蛇身的位置
            Vector2Int Tail = segments.Last.Value;

            Vector3 nextPosition = new Vector3(Tail.x, 0.5f, Tail.y);

            pendingGrowth--;
            segmentObjects.Add(Instantiate(snakeBodyPrefab, nextPosition, Quaternion.identity));
        }

        //只适用于蛇只往前走的情况
        //for(int i = 1 ; i < 5 ; i++)
        //{
        //    segmentObjects[i].transform.position = segmentObjects[i-1].transform.position - 
        //        new Vector3(direction.x,0.0f,direction.y);
        //}

        //新思路，segment已经保留了移动后的全部坐标
        int i = 0;
        foreach (Vector2Int position in segments)
        {
            segmentObjects[i].transform.position = new Vector3(
                position.x,
                0.5f,
                position.y
                );
            i++;
        }

        //Debug.Log(segments.Count);
        //Debug.Log(segmentObjects.Count);
    }

    //检测边界
    private bool Test(Vector2Int position)
    {
        if (position.x >= 0 && position.x < 20 &&
            position.y >= 0 && position.y < 20)
        {
            return true;
        }
        else return false;
    }

    //Contains方法可以检查链表里是否存在某个元素
    public bool IsOccupied(Vector2Int position)
    {
        return segments.Contains(position);
    }

    // 网页同样允许在不增长的一步进入即将腾出的尾格。
    private bool IsBlockedForSnakeStep(Vector2Int position)
    {
        return IsOccupied(position) && !(pendingGrowth==0 && segments.Last.Value==position);
    }

    //蛇增长
    public void Grow()
    {
        if (segments.Count + pendingGrowth < 40) pendingGrowth++;
        //Debug.Log($"pendingGrowth={pendingGrowth}");
    }

    //更新方向，根据玩家和蛇头位置差值得到的向量
    private bool UpdateDirection()
    {
        Vector2Int nextPosition = BFS(headPosition, player.gridPosition);
        if (nextPosition == new Vector2Int(-1, -1))
        {
            Debug.Log("没有找到可通行路径");
            return false;
        }
        else if (nextPosition == headPosition) return false;

        direction = nextPosition - headPosition;
        return true;
    }

    //每增加BFS算法前的UpdateDirection
    /*
    private void UpdateDirection()
    {
        Vector2Int diff = player.gridPosition - headPosition;

        if (diff == Vector2Int.zero) return;

        if (Mathf.Abs(diff.x) > Mathf.Abs(diff.y))
        {
            if (diff.x > 0) direction = Vector2Int.right;
            else direction = Vector2Int.left;
        }
        else
        {
            if (diff.y > 0) direction = Vector2Int.up;
            else direction = Vector2Int.down;
        }
    }
    */


    //增加BFS
    //start是蛇头坐标，target是玩家坐标
    private Vector2Int BFS(Vector2Int start, Vector2Int target)
    {
        //起点先标记再入队
        Queue<Vector2Int> queue = new Queue<Vector2Int>(); //局部变量不要写private
        Vector2Int[,] parent = new Vector2Int[20, 20];    //记录前驱节点Parent
        bool[,] visited = new bool[20, 20];               //标记数组
        visited[start.x, start.y] = true;
        queue.Enqueue(start);
        /* Queue常用方法
         * Enqueue 元素入队
         * Dequeue 元素出队
         * Peek 查看队首元素，但是不删除
         * Count获取当前队列元素数量
         */

        //定义下一个位置
        Vector2Int nextPosition;
        //定义四个搜索方向
        Vector2Int[] directions = {
            Vector2Int.right,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.up
        }; //创建方向数组

        Vector2Int currentPosition; //记录当下讨论的位置

        //判断是否有成功找到目标位置
        bool found = false;



        //核心循环,
        while (queue.Count > 0)
        {
            //判断当前位置是不是玩家位置，如果是说明已经找到了，直接退出
            currentPosition = queue.Dequeue();

            if (currentPosition == target)
            {
                found = true;
                break;
            }

            //不是就去寻找该位置周边的邻居为位置

            //使用foreach遍历四个方向
            foreach (Vector2Int direction in directions)
            {
                nextPosition = currentPosition + direction;

                //检查nextPosition的合法性
                if (Test(nextPosition) && !IsBlockedForSnakeStep(nextPosition) && !visited[nextPosition.x, nextPosition.y] && !obstacle.IsOccupied(nextPosition))
                {
                    visited[nextPosition.x, nextPosition.y] = true;
                    parent[nextPosition.x, nextPosition.y] = currentPosition;  //记录前驱节点
                    queue.Enqueue(nextPosition);

                }
            }
        }

        //反向还原路径
        Vector2Int pathPosition = target;
        if (!found) return new Vector2Int(-1, -1);
        else if (start != target)  //注意是在找到的前提下
        {
            while (parent[pathPosition.x, pathPosition.y] != start)
            {
                pathPosition = parent[pathPosition.x, pathPosition.y];
            }
        }

        return pathPosition;



    }

    //public bool IsHead(Vector2Int position)
    //{
    //    if (position == headPosition) return true;
    //    return false;
    //}

    //public bool IsBody(Vector2Int position)
    //{
    //    if (!IsHead(position) && IsOccupied(position)) return true;
    //    return false;
    //}

    public bool IsHead(Vector2Int position)
    {
        //Debug.Log($"传入坐标：{position}，蛇头坐标：{headPosition}");
        return position == headPosition;
    }

    public bool IsBody(Vector2Int position)
    {
        return !IsHead(position) && IsOccupied(position);
    }
}
//foreach从头遍历到尾节点

