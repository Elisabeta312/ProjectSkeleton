namespace TheAdventure;

public class Treasure : IGameEntity
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Size { get; }

    public Treasure(float x, float y, float size)
    {
        X = x;
        Y = y;
        Size = size;
    }
}