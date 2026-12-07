using System.Collections.Generic;
using UnityEngine;

public class Food : MonoBehaviour
{
    [SerializeField] private GameObject foodPrefab;
    private GameObject foodInstance;
    public Vector2Int foodPosition;
    private Vector3 worldPosition;
    /*与2D的不同，而且我们知道棋盘的范围，
     所以不需要创建一个空物体增加2D碰撞体来限制范围
     */

    [SerializeField] private Snake snake;

    //创建列表来记录当前可以补给的空闲格子
    private List<Vector2Int> available = new List<Vector2Int>();

    //引用玩家的坐标
    [SerializeField] private PlayerGridMovement player;

    public GameObject FoodInstance => foodInstance;
    public event System.Action<Vector2Int> PickedUp;
    private Obstacle obstacle;
    private void Start()
    {
        obstacle = Object.FindAnyObjectByType<Obstacle>();
        // 与网页预览的初始构图一致。
        foodPosition = new Vector2Int(8,5);
        Generate();
    }

    private void Update()
    {
        if (!PaperGameSession.CanSimulate || player.GameOver) return;
        if (foodInstance == null) { GenerateFood(); return; }
        if (foodPosition == player.gridPosition)
        {
            Vector2Int picked = foodPosition;
            Destroy(foodInstance);
            foodInstance = null;
            player.RestoreStamina();
            snake.Grow();
            if (PaperGameSession.Instance != null) PaperGameSession.Instance.RegisterPickup();
            PickedUp?.Invoke(picked);
            GenerateFood();
        }
    }
    //生成总函数
    private void GenerateFood()
    {
        available.Clear();
        GetAvailablePositions();

        //记得处理没有空格的情况，多考虑
        if (available.Count!=0)
        {
            RandomizePosition();
            Generate();
        }

    }

    //找出空闲格子
    private void GetAvailablePositions()
    {
        // 对齐网页：先从玩家所在格遍历可达区域，再从空格里随机选择。
        var reachable = new bool[20,20];
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(player.gridPosition);
        reachable[player.gridPosition.x,player.gridPosition.y]=true;
        var directions=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
        while(queue.Count>0)
        {
            var current=queue.Dequeue();
            foreach(var direction in directions)
            {
                var next=current+direction;
                if(next.x<0||next.x>=20||next.y<0||next.y>=20||reachable[next.x,next.y])continue;
                if(snake.IsOccupied(next)||(obstacle!=null&&obstacle.IsOccupied(next)))continue;
                reachable[next.x,next.y]=true;queue.Enqueue(next);
            }
        }
        for (int i = 0; i < 20; i++)
        {
            for (int j = 0; j < 20; j++)
            {
                if (reachable[i,j] && !snake.IsOccupied(new Vector2Int(i, j))
                    && 
                    player.gridPosition != new Vector2Int(i, j)
                    && (obstacle == null || !obstacle.IsReserved(new Vector2Int(i,j)))
                    )
                {
                    available.Add(new Vector2Int(i, j));
                }
            }
        }
    }

    //随机生成位置
    private void RandomizePosition()
    {
        int randomIndex = Random.Range(0, available.Count);
        foodPosition = available[randomIndex];
        //if (snake.IsOccupied(foodPosition)) occupied = true;
        //else occupied = false;
    }

    //根据位置实例化
    private void Generate()
    {
        worldPosition = new Vector3(
        foodPosition.x,
        0.5f,
        foodPosition.y
        );

        foodInstance = Instantiate(foodPrefab, worldPosition, Quaternion.identity);
    }

}
