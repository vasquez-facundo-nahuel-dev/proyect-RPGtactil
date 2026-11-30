using System.Collections.Generic;
using UnityEngine;
using TacticalRPG.Core;

// Pegar en un GameObject vacío (sacando antes CombatTest). Dibuja la grilla y permite jugar con el mouse.
public class CombatView : MonoBehaviour
{
    const int Width = 8;
    const int Height = 8;

    BattleGrid grid;
    CombatSystem combat;
    Unit hero, goblin;
    Skill selected;                 // null = modo mover
    Camera cam;
    Renderer[,] tiles;
    readonly Dictionary<Unit, GameObject> views = new Dictionary<Unit, GameObject>();
    Vector2 mouseScreen;
    float enemyTimer;
    GUIStyle style;

    static readonly Color TileA = new Color(0.30f, 0.32f, 0.36f);
    static readonly Color TileB = new Color(0.36f, 0.38f, 0.43f);
    static readonly Color ReachColor = new Color(0.40f, 0.70f, 1.00f);
    static readonly Color RangeColor = new Color(1.00f, 0.60f, 0.30f);

    bool IsPlayerTurn => !combat.IsFinished && combat.Current != null && combat.Current.Team == Team.Players;

    void Start()
    {
        cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("No hay una cámara con el tag MainCamera en la escena.");
            enabled = false;
            return;
        }

        grid = new BattleGrid(Width, Height);
        combat = new CombatSystem(grid);
        combat.OnLog += msg => Debug.Log(msg);

        var strike = new Skill { Name = "Golpe", PaCost = 3, MinRange = 1, MaxRange = 1, Damage = 20 };
        var fireball = new Skill { Name = "Bola de fuego", PaCost = 4, ManaCost = 10, MinRange = 2, MaxRange = 5, Damage = 25 };

        hero = new Unit("Héroe", Team.Players, 12);
        hero.Skills.Add(strike);
        hero.Skills.Add(fireball);

        goblin = new Unit("Goblin", Team.Enemies, 8);
        goblin.Skills.Add(strike);

        combat.AddUnit(hero, new GridPos(1, 1));
        combat.AddUnit(goblin, new GridPos(6, 6));

        BuildTiles();
        views[hero] = MakeUnitView(hero, new Color(0.2f, 0.5f, 1f));
        views[goblin] = MakeUnitView(goblin, new Color(0.9f, 0.25f, 0.25f));
        SetupCamera();

        combat.Start();
    }

    void Update()
    {
        // Turno de los enemigos: esperan un momento para que se vea lo que pasa.
        if (!combat.IsFinished && !IsPlayerTurn)
        {
            enemyTimer += Time.deltaTime;
            if (enemyTimer >= 0.8f)
            {
                SimpleAI.PlayTurn(combat, combat.Current);
                combat.EndTurn();
                enemyTimer = 0f;
            }
        }

        RefreshTiles();
        RefreshUnits();
    }

    // ---------- Entrada (con eventos de OnGUI, funciona con cualquier sistema de input de Unity) ----------

    void OnGUI()
    {
        var e = Event.current;
        mouseScreen = new Vector2(e.mousePosition.x, Screen.height - e.mousePosition.y);

        if (e.type == EventType.MouseDown && e.button == 0) OnLeftClick();
        else if (e.type == EventType.KeyDown) OnKey(e.keyCode);

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            style.normal.textColor = Color.white;
        }
        GUI.Label(new Rect(10, 10, 1200, 220), BuildHud(), style);
    }

    void OnLeftClick()
    {
        if (!IsPlayerTurn || !TryGetHover(out var pos)) return;
        if (selected == null) combat.TryMove(hero, pos);
        else combat.TryUseSkill(hero, selected, pos);
    }

    void OnKey(KeyCode key)
    {
        if (!IsPlayerTurn) return;
        switch (key)
        {
            case KeyCode.Alpha1: selected = hero.Skills[0]; break;
            case KeyCode.Alpha2: selected = hero.Skills[1]; break;
            case KeyCode.Alpha0: selected = null; break;
            case KeyCode.Space: combat.EndTurn(); selected = null; break;
        }
    }

    // ---------- Vista ----------

    bool TryGetHover(out GridPos pos)
    {
        pos = default;
        var ray = cam.ScreenPointToRay(mouseScreen);
        var ground = new Plane(Vector3.up, Vector3.zero);
        if (!ground.Raycast(ray, out float dist)) return false;
        var hit = ray.GetPoint(dist);
        pos = new GridPos(Mathf.RoundToInt(hit.x), Mathf.RoundToInt(hit.z));
        return grid.InBounds(pos);
    }

    void RefreshTiles()
    {
        bool playerTurn = IsPlayerTurn;
        Dictionary<GridPos, int> reach = null;
        if (playerTurn && selected == null)
            reach = Pathfinder.GetReachable(grid, hero.Position, hero.Stats.PM);

        bool hasHover = TryGetHover(out var hover);

        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                var p = new GridPos(x, y);
                Color c = ((x + y) % 2 == 0) ? TileA : TileB;

                if (playerTurn)
                {
                    if (selected == null)
                    {
                        if (reach.ContainsKey(p) && p != hero.Position) c = ReachColor;
                    }
                    else
                    {
                        int d = hero.Position.DistanceTo(p);
                        if (d >= selected.MinRange && d <= selected.MaxRange) c = RangeColor;
                    }
                }

                if (hasHover && p == hover) c = Color.Lerp(c, Color.yellow, 0.6f);
                tiles[x, y].material.color = c;
            }
        }
    }

    void RefreshUnits()
    {
        foreach (var kv in views)
        {
            var u = kv.Key;
            var go = kv.Value;
            go.SetActive(u.IsAlive);
            var target = new Vector3(u.Position.X, 0.6f, u.Position.Y);
            go.transform.position = Vector3.MoveTowards(go.transform.position, target, 8f * Time.deltaTime);
        }
    }

    string BuildHud()
    {
        var h = hero.Stats;
        var g = goblin.Stats;
        string state = combat.IsFinished
            ? (combat.Winner == Team.Players ? "¡GANASTE!" : "PERDISTE")
            : $"Ronda {combat.Round} - Turno de {combat.Current.Name}";
        string mode = selected == null ? "Mover" : selected.Name;

        return $"{state}\n" +
               $"Héroe: PV {h.HP}/{h.MaxHP}   Maná {h.Mana}/{h.MaxMana}   PA {h.PA}/{h.MaxPA}   PM {h.PM}/{h.MaxPM}\n" +
               $"Goblin: PV {g.HP}/{g.MaxHP}\n" +
               $"Modo: {mode}\n" +
               "Clic: mover o lanzar | 1: Golpe | 2: Bola de fuego | 0: Mover | Espacio: terminar turno";
    }

    // ---------- Construcción de la escena ----------

    void BuildTiles()
    {
        var parent = new GameObject("Tiles").transform;
        tiles = new Renderer[Width, Height];
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>());
                go.name = $"Tile {x},{y}";
                go.transform.SetParent(parent);
                go.transform.position = new Vector3(x, -0.05f, y);
                go.transform.localScale = new Vector3(0.95f, 0.1f, 0.95f);
                tiles[x, y] = go.GetComponent<Renderer>();
            }
        }
    }

    GameObject MakeUnitView(Unit u, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Destroy(go.GetComponent<Collider>());
        go.name = u.Name;
        go.transform.localScale = Vector3.one * 0.6f;
        go.transform.position = new Vector3(u.Position.X, 0.6f, u.Position.Y);
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }

    void SetupCamera()
    {
        cam.orthographic = true;
        cam.orthographicSize = 7.5f;
        cam.transform.rotation = Quaternion.Euler(35f, 45f, 0f);
        var center = new Vector3((Width - 1) / 2f, 0f, (Height - 1) / 2f);
        cam.transform.position = center - cam.transform.forward * 20f;
    }
}
