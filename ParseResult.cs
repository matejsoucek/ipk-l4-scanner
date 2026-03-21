namespace IpkL4Scan;

internal class ParseResult
{
    private ParseResult(bool isValid, string errorMessage, ScanArguments arguments)
    {
        IsValid = isValid;
        ErrorMessage = errorMessage;
        Arguments = arguments;
    }

    public bool IsValid { get; }
    public string ErrorMessage { get; }
    public ScanArguments Arguments { get; }

    public static ParseResult Ok(ScanArguments arguments)
    {
        return new ParseResult(true, "", arguments);
    }

    public static ParseResult Fail(string errorMessage)
    {
        return new ParseResult(false, errorMessage, new ScanArguments("", "", 0, new List<int>(), new List<int>()));
    }
}
