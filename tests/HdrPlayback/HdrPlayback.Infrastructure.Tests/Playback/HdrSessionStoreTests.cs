namespace HdrPlayback.Infrastructure.Tests.Playback;

using AutoFixture;
using AutoFixture.AutoMoq;
using AutoFixture.Xunit2;
using FluentAssertions;
using Xunit;
using HdrPlayback.Core.Playback;
using HdrPlayback.Infrastructure.Playback;
using Microsoft.Extensions.Time.Testing;

public sealed class HdrSessionStoreTests
{
    [Theory, AutoMoqData]
    internal void Should_IsolatePlaybackSessions(HdrSessionKey source, HdrConversion conversion, HdrSessionStore sut)
    {
        // Arrange
        sut.Enable(source, conversion);
        var other = source with
        {
            PlaySessionId = source.PlaySessionId + "-other"
        };

        // Act
        var selected = sut.GetConversion(source);
        var unrelated = sut.GetConversion(other);

        // Assert
        selected.Should().Be(conversion);
        unrelated.Should().BeNull();
    }

    [Theory, AutoMoqData]
    internal void Should_ExpireAbandonedSessions(HdrSessionKey source, HdrConversion conversion, [Frozen] FakeTimeProvider clock, HdrSessionStore sut)
    {
        // Arrange
        sut.Enable(source, conversion);
        clock.Advance(TimeSpan.FromHours(7));

        // Act
        var result = sut.GetConversion(source);

        // Assert
        result.Should().BeNull();
    }

    [Theory, AutoMoqData]
    internal void Should_RetainActiveSessionsAcrossLongPlayback(HdrSessionKey source, HdrConversion conversion, [Frozen] FakeTimeProvider clock, HdrSessionStore sut)
    {
        // Arrange
        sut.Enable(source, conversion);
        clock.Advance(TimeSpan.FromHours(5));
        _ = sut.GetConversion(source);
        clock.Advance(TimeSpan.FromHours(5));

        // Act
        var result = sut.GetConversion(source);

        // Assert
        result.Should().Be(conversion);
    }

    private sealed class AutoMoqDataAttribute() : AutoDataAttribute(() =>
    {
        var fixture = new Fixture
        {
            RepeatCount = 1
        };
        fixture.Customize(new AutoMoqCustomization
        {
            ConfigureMembers = true,
            GenerateDelegates = true
        });
        var clock = fixture.Freeze<FakeTimeProvider>();
        fixture.Register<TimeProvider>(() => clock);
        return fixture;
    }
    );
}
