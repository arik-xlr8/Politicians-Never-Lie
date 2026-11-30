public static class RallyBuildInfo
{
    public const string Version = "VoiceFix.1";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public const string Configuration = "Development";
#else
    public const string Configuration = "Release";
#endif
    public const string Label = Version + " / " + Configuration;
}
