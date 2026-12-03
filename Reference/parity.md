# Parity with the HTML5 reference v9.1

The HTML5 file `Reference/html5/index.html` (v9.1) is the spec. Every difference between it and the Unity port must be an owner decision or a known bug, and is listed below with its date. A full inventory table (screens, texts, constants, animations, events) will be added later; for now this file holds the known differences.

## Known differences (owner-approved)

| Date | Area | Reference v9.1 | Unity | Why |
|---|---|---|---|---|
| 2026-12-02 | Board zoom | One finger only drags pieces; panning needs two fingers. | When zoomed in (>1x), a one-finger drag that starts on empty board space pans the board after the 6 px threshold. A touch on a piece still drags it. Two fingers still pinch. Double tap still resets to 1x. At 1x nothing changes. | Owner (Tuan) found two-finger panning awkward on a phone. |
| 2026-12-03 | Pause > Give up and replay | Replays at once; the confirm card `#confirmOv` exists but is never opened. | Opens the confirm popup "Give up this level?". Give up and replay restarts the same level (give-up counted). Keep playing returns to the Pause card. | Owner (Tuan) asked for a confirmation popup. |
| 2026-12-03 | Settings | Shows "Progress is saved on this device only. Reinstalling loses it." under Reset progress | The line is not shown | Owner (Tuan) asked to remove it. |

## Known differences (technical, not visible as design changes)

- Layout scale: 1 CSS px = 3 canvas units (the canvas is 360 CSS px wide, a 1080 px phone at DPR 3), so sizes match the reference at 360 px wide.
- Semi-transparent scrims use higher alpha (pause 0.88 instead of 0.72, dim 0.69 instead of 0.5) because Unity blends UI in linear colour space; the result looks the same.
- On 4:3 screens the UI stays a centred phone-width column (template rule); the reference stretches to the window.
- Lexend has no check-mark glyph, so the finished-chip check is an icon.

## Not ported yet

- Level map with the paper crane flight (step 7). After a clear the app returns to Home.
- Sounds.
- Interstitial ads and the simulated ad screen (step 8).
