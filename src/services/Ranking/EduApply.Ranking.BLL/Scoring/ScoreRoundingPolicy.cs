using System.Globalization;
namespace EduApply.Ranking.BLL.Scoring;
public static class ScoreRoundingPolicy
{
    public const string Version="FinalOnly-v1";
    // Phase 09 must persist the already canonical total as decimal(18,4), never recalculate or round per component.
    public const int PersistencePrecision=18;
    public const int PersistenceScale=4;
    public static bool Valid(int places,string mode)=>places is >=0 and <=4&&mode is "ToEven" or "AwayFromZero";
    public static decimal Apply(decimal score,int places,string mode)
    {if(!Valid(places,mode)) throw new ArgumentOutOfRangeException(nameof(mode),"Use the supported final-only rounding policy.");return decimal.Round(score,places,mode=="ToEven"?MidpointRounding.ToEven:MidpointRounding.AwayFromZero); }
    public static string Number(decimal value)=>value.ToString(CultureInfo.InvariantCulture);
}
