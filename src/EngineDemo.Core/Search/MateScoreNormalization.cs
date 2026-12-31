namespace EngineDemo.Core.Search;

public static class MateScoreNormalization
{
    public const int MateScore = 30000;

    public static int FromRoot(int score, int ply)
    {
        if (score >= MateScore - 1024)
        {
            return score - ply;
        }

        if (score <= -MateScore + 1024)
        {
            return score + ply;
        }

        return score;
    }

    public static int PieceValue(Board.PieceType type) => MaterialEvaluation.GetPieceValue(type);
}
