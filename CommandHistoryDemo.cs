using System;
using System.Collections.Generic;
using System.Diagnostics;

public interface ICommand
{
    void Execute();
    void Undo();
}

public sealed class CommandHistory
{
    private readonly ICommand[] buffer;
    private readonly int capacity;
    private int head;
    private int undoCount;
    private int redoCount;

    public int UndoCount => undoCount;
    public int RedoCount => redoCount;

    public CommandHistory(int capacity = 64)
    {
        this.capacity = Math.Max(1, capacity);
        buffer = new ICommand[this.capacity];
    }

    public void Execute(ICommand command)
    {
        if (command == null) return;

        command.Execute();
        ClearRedoBranch();

        buffer[head] = command;
        head = (head + 1) % capacity;

        if (undoCount < capacity)
            undoCount++;
    }

    public bool Undo()
    {
        if (undoCount == 0) return false;

        head = (head - 1 + capacity) % capacity;
        buffer[head].Undo();
        undoCount--;
        redoCount++;
        return true;
    }

    public bool Redo()
    {
        if (redoCount == 0) return false;

        buffer[head].Execute();
        head = (head + 1) % capacity;
        undoCount++;
        redoCount--;
        return true;
    }

    public void Clear()
    {
        Array.Clear(buffer, 0, capacity);
        head = 0;
        undoCount = 0;
        redoCount = 0;
    }

    private void ClearRedoBranch()
    {
        for (int i = 0; i < redoCount; i++)
        {
            int slot = (head + i) % capacity;
            buffer[slot] = null;
        }
        redoCount = 0;
    }
}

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

class Program
{
    static void Main()
    {
        const int cap = 64;
        const int ops = 100_000;
        var grid = new int[1024];

        // 1. Functional correctness: wrap-around + undo + redo + branch clear
        var check = new CommandHistory(cap);
        for (int i = 1; i <= 100; i++)
            check.Execute(new PlaceTileCommand(grid, 0, i));
        if (check.UndoCount != cap || grid[0] != 100)
            throw new Exception("Wrap-around failed");

        for (int i = 0; i < 5; i++) check.Undo();
        if (grid[0] != 95 || check.UndoCount != 59 || check.RedoCount != 5)
            throw new Exception("Undo failed");

        check.Redo();
        if (grid[0] != 96 || check.UndoCount != 60 || check.RedoCount != 4)
            throw new Exception("Redo failed");

        check.Execute(new PlaceTileCommand(grid, 0, 999));
        if (grid[0] != 999 || check.RedoCount != 0 || check.UndoCount != 61)
            throw new Exception("Redo branch clear failed");

        // 2. Benchmark: Unbounded Stack<ICommand> vs Fixed CommandHistory(64)
        var reusableCmd = new PlaceTileCommand(grid, 1, 7);

        // Warmup
        var warmStack = new Stack<ICommand>();
        var warmRing = new CommandHistory(cap);
        for (int i = 0; i < 200; i++) { warmStack.Push(reusableCmd); warmRing.Execute(reusableCmd); }

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        long b0 = GC.GetAllocatedBytesForCurrentThread();
        var unbounded = new Stack<ICommand>();
        for (int i = 0; i < ops; i++)
        {
            reusableCmd.Execute();
            unbounded.Push(reusableCmd);
        }
        long stackBytes = GC.GetAllocatedBytesForCurrentThread() - b0;

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        var ring = new CommandHistory(cap);
        long b1 = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < ops; i++)
        {
            ring.Execute(reusableCmd);
        }
        long ringBytes = GC.GetAllocatedBytesForCurrentThread() - b1;

        Console.WriteLine($"Verified wrap-around, Undo/Redo, & branch clear: OK");
        Console.WriteLine($"Stack<ICommand> 100k pushes : {unbounded.Count:N0} retained | {stackBytes:N0} B grown");
        Console.WriteLine($"CommandHistory(64) 100k ops : {ring.UndoCount,7} retained | {ringBytes:N0} B grown");
    }
}
