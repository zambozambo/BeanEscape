using System;
using System.Collections.Generic;
using UnityEngine;

// 与网页 core.js 相同的多障碍时间线，原 BFS 继续调用 IsOccupied。
[DefaultExecutionOrder(-30)]
public class Obstacle : MonoBehaviour
{
    [SerializeField] private GameObject ObstaclePrefab;
    [SerializeField] private PlayerGridMovement player;
    [SerializeField] private Snake snake;
    [SerializeField] private Food food;
    [SerializeField] private float spawnDelay = 5f;
    [SerializeField] private float lifetime = 6f;
    public sealed class Entry
    {
        public Vector2Int Position;
        public bool Warning;
        public float Until;
        public GameObject Instance;
    }
    private readonly List<Entry> entries = new List<Entry>();
    private readonly List<Vector2Int> available = new List<Vector2Int>();
    private float nextSpawn = 5f;
    public IReadOnlyList<Entry> Entries => entries;
    public event Action<bool> Changed;
    public bool IsWarning => entries.Exists(e => e.Warning);
    public Vector2Int CurrentPosition => entries.Count > 0 ? entries[0].Position : Vector2Int.zero;
    public GameObject CurrentInstance => entries.Find(e => !e.Warning)?.Instance;
    private void Start()
    {
        // 网页 y 向下为正；Unity y 向上为正，y = 19 - 网页 y。
        AddSolid(new Vector2Int(5,14),13f);
        AddSolid(new Vector2Int(15,6),16f);
        AddSolid(new Vector2Int(6,10),19f);
        nextSpawn = spawnDelay;
    }
    private void AddSolid(Vector2Int position,float until)
    {
        var entry = new Entry { Position=position, Until=until };
        entry.Instance=Instantiate(ObstaclePrefab,new Vector3(position.x,.5f,position.y),Quaternion.identity);
        entries.Add(entry);
    }
    private void LateUpdate()
    {
        if (!PaperGameSession.CanSimulate || player.GameOver) return;
        float now = PaperGameSession.Instance != null ? PaperGameSession.Instance.Elapsed : Time.time;
        for (int i=entries.Count-1;i>=0;i--)
        {
            var e=entries[i];
            if (now<e.Until) continue;
            if (!e.Warning) { Destroy(e.Instance); entries.RemoveAt(i); continue; }
            if (snake.IsOccupied(e.Position) || player.gridPosition==e.Position ||
                (food.FoodInstance!=null && food.foodPosition==e.Position))
            { entries.RemoveAt(i); continue; }
            e.Warning=false;e.Until=now+lifetime;
            e.Instance=Instantiate(ObstaclePrefab,new Vector3(e.Position.x,.5f,e.Position.y),Quaternion.identity);
            Changed?.Invoke(false);
        }
        if (now>=nextSpawn) { nextSpawn+=spawnDelay; GenerateObstacle(now); }
    }
    private void GenerateObstacle(float now)
    {
        if (entries.Count>=6) return;
        available.Clear();
        for(int y=0;y<20;y++) for(int x=0;x<20;x++)
        {
            var p=new Vector2Int(x,y);
            if(snake.IsOccupied(p) || player.gridPosition==p ||
                (food.FoodInstance!=null && food.foodPosition==p) || IsReserved(p)) continue;
            if(Distance(p,player.gridPosition)<=2 || Distance(p,snake.HeadPosition)<=2) continue;
            available.Add(p);
        }
        if(available.Count==0) return;
        entries.Add(new Entry {Position=available[UnityEngine.Random.Range(0,available.Count)],Warning=true,Until=now+1f});
        Changed?.Invoke(true);
    }
    private static int Distance(Vector2Int a,Vector2Int b)=>Mathf.Abs(a.x-b.x)+Mathf.Abs(a.y-b.y);
    public bool IsReserved(Vector2Int position)=>entries.Exists(e=>e.Position==position);
    public bool IsOccupied(Vector2Int position)=>entries.Exists(e=>!e.Warning && e.Position==position);
}
