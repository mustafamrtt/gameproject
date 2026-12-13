public static class ServerConfig
{
    public static string SelectedMode = "test";
    public static string SelectedModel = "untrained";

    public static void SetFromDropdownTexts(string modeText, string modelText)
    {
        SelectedMode = NormalizeMode(modeText);
        SelectedModel = NormalizeModel(modelText);
    }

    private static string NormalizeMode(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "test";

        string normalized = value.Trim().ToLowerInvariant();
        if (normalized.StartsWith("train")) return "train";
        if (normalized.StartsWith("test")) return "test";
        return "test";
    }

    private static string NormalizeModel(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "untrained";

        string normalized = value.Trim().ToLowerInvariant();
        if (normalized == "trained") return "trained";
        if (normalized == "untrained") return "untrained";
        return "untrained";
    }
}
