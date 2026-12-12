using UnityEngine;

public sealed class PlaceTileCommand : ICommand
{
    private readonly int[] grid;
    private readonly int index;
    private readonly int previousTile;
    private readonly int nextTile;

    public PlaceTileCommand(int[] grid, int index, int nextTile)
    {
        this.grid = grid;
        this.index = index;
        this.previousTile = grid[index];
        this.nextTile = nextTile;
    }

    public void Execute() => grid[index] = nextTile;
    public void Undo() => grid[index] = previousTile;
}

public sealed class LevelEditorHistory : MonoBehaviour
{
    [SerializeField] private int historyCapacity = 64;

    private CommandHistory history;
    private int[] tileMap;

    private void Awake()
    {
        history = new CommandHistory(historyCapacity);
        tileMap = new int[32 * 32];
    }

    public void PaintTile(int cellIndex, int tileId)
    {
        history.Execute(new PlaceTileCommand(tileMap, cellIndex, tileId));
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Z)) history.Undo();
        if (Input.GetKeyDown(KeyCode.Y)) history.Redo();
    }
}
