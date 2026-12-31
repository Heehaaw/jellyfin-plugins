namespace HdrPlayback.Infrastructure.Playback;

using Core.Playback;
using System.Collections.Concurrent;

internal sealed class HdrSessionStore(TimeProvider timeProvider) : IHdrSessionStore
{
    private static readonly TimeSpan Retention = TimeSpan.FromHours(6);
    private readonly ConcurrentDictionary<HdrSessionKey, (HdrConversion Conversion, long Timestamp)> sessions = new();

    public void Enable(HdrSessionKey key, HdrConversion conversion)
    {
        foreach (var entry in sessions)
        {
            if (timeProvider.GetElapsedTime(entry.Value.Timestamp) >= Retention)
            {
                sessions.TryRemove(entry);
            }
        }

        sessions[key] = (conversion, timeProvider.GetTimestamp());
    }

    public HdrConversion? GetConversion(HdrSessionKey key)
    {
        if (!sessions.TryGetValue(key, out var session))
        {
            return null;
        }

        if (timeProvider.GetElapsedTime(session.Timestamp) >= Retention)
        {
            sessions.TryRemove(KeyValuePair.Create(key, session));
            return null;
        }

        // Repeated lookups refresh active sessions; retention only bounds abandoned negotiations.
        sessions.TryUpdate(key, (session.Conversion, timeProvider.GetTimestamp()), session);
        return session.Conversion;
    }

    public void Remove(HdrSessionKey key)
    {
        sessions.TryRemove(key, out _);
    }
}
