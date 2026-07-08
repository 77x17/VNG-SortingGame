using System.Collections.Generic;
using UnityEngine;

public struct PotSnapshot
{
    public int[] Colors;
    public int PlacementId;
}

public struct GameSnapshot
{
    public PotSnapshot?[,] Grid;
    public PotSnapshot?[] Tray;
    public int PlacementCounter;
}

public struct FlightRecord
{
    public Vector3 From;
    public Vector3 To;
    public int Color;
}

public class PlacePotCommand
{
    public GameSnapshot Before;
    public List<FlightRecord> Flights; // để tua ngược animation
}

public class UndoManager
{
    private Stack<PlacePotCommand> _history = new Stack<PlacePotCommand>();

    public void Push(PlacePotCommand cmd) => _history.Push(cmd);
    public bool CanUndo => _history.Count > 0;
    public PlacePotCommand Pop() => _history.Pop();
}