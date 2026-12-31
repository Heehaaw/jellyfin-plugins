(function () {
    'use strict';
    if (window.JellyfinHdrSourceSelector) return;
    window.JellyfinHdrSourceSelector = true;

    const profiles = [
        ['hdr-conversion:', 'Generated HDR Natural (drama)', 'Low'],
        ['hdr-cinematic:', 'Generated HDR Cinematic (action)', 'Mid'],
        ['hdr-vivid:', 'Generated HDR Vivid (animation)', 'Max']
    ];
    const prefixFor = id => profiles.find(([prefix]) => id.startsWith(prefix))?.[0] || '';
    const original = id => id.slice(prefixFor(id).length);
    const marker = 'hdrConversionChoice';

    function refresh(form) {
        const sources = form.querySelector('.selectSource');
        const video = form.querySelector('.selectVideo');
        if (!sources || !video) return;
        const originalId = original(sources.value);
        const sourceOptions = Array.from(sources.options);
        const originalTracks = Array.from(video.options).filter(option => !option.dataset[marker]);
        if (originalTracks.length !== 1) return;
        const choices = profiles.filter(([prefix]) => sourceOptions.some(option => option.value === prefix + originalId));
        for (const option of Array.from(video.options)) {
            if (option.dataset[marker] && !choices.some(([prefix]) => option.value === prefix + originalId)) option.remove();
        }
        if (!choices.length) return;
        // Native Video fields can be narrower than the movie hints on phones.
        const compact = video.clientWidth < 250;
        for (const [prefix, label, strength] of choices) {
            const id = prefix + originalId;
            let converted = Array.from(video.options).find(option => option.value === id);
            if (!converted) {
                converted = document.createElement('option');
                converted.dataset[marker] = 'true';
                converted.value = id;
                converted.title = label;
                video.add(converted);
            }
            const text = compact ? 'Generated HDR ' + strength : label;
            if (converted.textContent !== text) converted.textContent = text;
        }
        if (video.hasAttribute('disabled')) video.removeAttribute('disabled');
        video.value = prefixFor(sources.value) ? sources.value : originalTracks[0].value;

        // Conversion is chosen under Video. Keep the native source option available for playback routing.
        sourceOptions.filter(option => prefixFor(option.value)).forEach(option => { option.hidden = true; });
        const versionContainer = form.querySelector('.selectSourceContainer');
        if (versionContainer) versionContainer.classList.toggle('hide', sourceOptions.filter(option => !prefixFor(option.value)).length < 2);
    }

    document.addEventListener('change', function (event) {
        const video = event.target;
        if (!video.classList.contains('selectVideo')) return;
        const form = video.closest('.trackSelections');
        const sources = form && form.querySelector('.selectSource');
        if (!sources || !Array.from(video.options).some(option => option.dataset[marker])) return;
        const originalId = original(sources.value);
        const selectedId = prefixFor(video.value) ? video.value : originalId;
        if (sources.value === selectedId) return;
        const audio = form.querySelector('.selectAudio');
        const subtitles = form.querySelector('.selectSubtitles');
        const audioIndex = audio && audio.value;
        const subtitleIndex = subtitles && subtitles.value;
        sources.value = selectedId;
        sources.dispatchEvent(new Event('change', { bubbles: true }));
        // Native source changes rebuild the track lists. All profiles use the same file, so retain explicit track selections.
        if (audio && Array.from(audio.options).some(option => option.value === audioIndex)) audio.value = audioIndex;
        if (subtitles && Array.from(subtitles.options).some(option => option.value === subtitleIndex)) subtitles.value = subtitleIndex;
        refresh(form);
    });

    let scheduled = false;
    function scheduleRefresh() {
        if (scheduled) return;
        scheduled = true;
        queueMicrotask(function () {
            scheduled = false;
            document.querySelectorAll('.trackSelections').forEach(refresh);
        });
    }
    window.addEventListener('resize', scheduleRefresh);
    // Jellyfin replaces detail views and their options during navigation and version changes.
    new MutationObserver(scheduleRefresh).observe(document.documentElement, { childList: true, attributes: true, attributeFilter: ['disabled'], subtree: true });
    scheduleRefresh();
})();
