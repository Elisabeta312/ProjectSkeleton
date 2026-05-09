namespace TheAdventure;

public class Player : IGameEntity
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Size { get; }
    public float Speed { get; }

    public Player(float x, float y, float size, float speed)
    {
        X = x;
        Y = y;
        Size = size;
        Speed = speed;
    }

    public void ResetPosition()
    {
        X = 60f;
        Y = 60f;
    }
}