using System;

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
