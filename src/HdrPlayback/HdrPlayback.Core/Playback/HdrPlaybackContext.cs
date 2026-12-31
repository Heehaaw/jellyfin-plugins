namespace HdrPlayback.Core.Playback;

/// <summary>Generated HDR looks available for an SDR source.</summary>
public enum HdrProfile
{
    Natural,
    Cinematic,
    Vivid
}

/// <summary>Host-neutral conversion facts. A null client capability means preplay discovery, before a device profile is available.</summary>
public sealed record HdrPlaybackContext(HdrProfile? Requested, bool SourceIsSdr, bool? ClientSupportsHdr, bool CanTranscode, bool PipelineSupported);

/// <summary>Selected look and maximum fractional RGB gain above the highlight threshold.</summary>
public sealed record HdrConversion(HdrProfile Profile, decimal HighlightBoost);

/// <summary>Describes whether conversion is available and selected, with a user-facing unavailable reason.</summary>
public sealed record HdrPlaybackDecision(bool Available, HdrConversion? Conversion, string? Reason)
{
    /// <summary>Only an eligible, explicitly selected profile enables conversion.</summary>
    public bool Enabled => Conversion is not null;
}
