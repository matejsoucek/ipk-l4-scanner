namespace IpkL4Scan;

internal class TargetBuildResult
{
    private TargetBuildResult(bool isValid, string errorMessage, List<ScanTarget> targets)
    {
        IsValid = isValid;
        ErrorMessage = errorMessage;
        Targets = targets;
    }

    public bool IsValid { get; }
    public string ErrorMessage { get; }
    public List<ScanTarget> Targets { get; }

    public static TargetBuildResult Ok(List<ScanTarget> targets)
    {
        return new TargetBuildResult(true, "", targets);
    }

    public static TargetBuildResult Fail(string errorMessage)
    {
        return new TargetBuildResult(false, errorMessage, new List<ScanTarget>());
    }
}
