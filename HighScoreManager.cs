namespace TheAdventure;
// AI-generated
public static class HighScoreManager
{
    private const string FileName= "highscore.txt";

    public static async Task<int> LoadHighScoreAsync()
    {
        if (!File.Exists(FileName))
        {
            return 0;
        }

        string text=await File.ReadAllTextAsync(FileName);

        if (int.TryParse(text, out int score))
        {
            return score;
        }

        return 0;
    }

    public static async Task SaveHighScoreAsync(int score)
    {
        await File.WriteAllTextAsync(FileName, score.ToString());
    }
}

// end AI-generated