namespace TheAdventure;

public class AssetLoadException : Exception
{
    public AssetLoadException(string path)
        : base($"Asset-ul nu a putut fi încărcat: {path}")
    {
    }
}