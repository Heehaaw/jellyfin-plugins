namespace Jellyfin.Plugin.HdrPlayback.Playback;

using global::HdrPlayback.Core.Playback;
using MediaBrowser.Model.Dto;
using System.Text.Json;

/// <summary>Names transient conversion choices without adding library items or relabelling source video metadata.</summary>
internal static class HdrMediaSourceVariants
{
    internal const string Prefix = "hdr-conversion:";
    private static readonly Dictionary<HdrProfile, string> Prefixes = new()
    {
        [HdrProfile.Natural] = Prefix,
        [HdrProfile.Cinematic] = "hdr-cinematic:",
        [HdrProfile.Vivid] = "hdr-vivid:"
    };

    public static string Label(HdrProfile profile) => profile switch
    {
        HdrProfile.Natural => "Generated HDR Natural (drama)",
        HdrProfile.Cinematic => "Generated HDR Cinematic (action)",
        HdrProfile.Vivid => "Generated HDR Vivid (animation)",
        _ => throw new ArgumentOutOfRangeException(nameof(profile))
    };

    public static string? OriginalId(string? sourceId) => OriginalId(sourceId, out _);

    public static string? OriginalId(string? sourceId, out HdrProfile? profile)
    {
        profile = null;
        foreach (var (candidate, prefix) in Prefixes)
        {
            if (sourceId?.StartsWith(prefix, StringComparison.Ordinal) != true)
            {
                continue;
            }

            var original = sourceId[prefix.Length..];
            if (original.Length == 0 || Prefixes.Values.Any(value => original.StartsWith(value, StringComparison.Ordinal)))
            {
                return null;
            }

            profile = candidate;
            return original;
        }

        return null;
    }

    public static IReadOnlyList<MediaSourceInfo> AddChoices(IReadOnlyList<MediaSourceInfo> sources, IReadOnlySet<string> eligibleIds)
    {
        var choices = new List<MediaSourceInfo>(sources);
        foreach (var source in sources.Where(source => eligibleIds.Contains(source.Id) && OriginalId(source.Id) is null))
        {
            if (string.IsNullOrEmpty(source.Id))
            {
                continue;
            }

            var serialized = JsonSerializer.Serialize(source);
            foreach (var (profile, prefix) in Prefixes)
            {
                var id = prefix + source.Id;
                if (choices.Any(choice => choice.Id == id))
                {
                    continue;
                }

                // Each choice must renegotiate rather than reuse an SDR URL.
                var converted = JsonSerializer.Deserialize<MediaSourceInfo>(serialized)!;
                converted.Id = id;
                converted.Name = source.Name + " · " + Label(profile);
                converted.SupportsDirectPlay = false;
                converted.SupportsDirectStream = false;
                converted.TranscodingUrl = null;
                choices.Add(converted);
            }
        }

        return choices;
    }
}
