using System.Collections.Generic;

public class EHNetworkContants
{
    public const string JoinKey = "OshiJoin";
    public const string StageKey = "OshiStage";
    public const string VersionKey = "OshiKey";
    
    public static readonly List<string> StageTypes = new List<string>()
    {
        "atlantis",
        "shrine",
        "holotalk",
        "training",
    };
}
