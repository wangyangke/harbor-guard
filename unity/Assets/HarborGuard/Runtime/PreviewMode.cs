namespace HarborGuard
{
    /// <summary>
    /// HARBOR_FLAT builds the same scene without any XR runtime so the harbour can be
    /// smoke-tested on a desktop emulator or a phone before the headset arrives.
    /// The submitted PICO build never defines HARBOR_FLAT.
    /// </summary>
    public static class PreviewMode
    {
#if HARBOR_FLAT
        public const bool Flat = true;
#else
        public const bool Flat = false;
#endif
    }
}
