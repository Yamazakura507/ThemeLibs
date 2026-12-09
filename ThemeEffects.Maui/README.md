# ThemeEffects.Maui

Reusable animated background surface and bounded image preprocessor for MAUI .NET 10.

## Effects

Particles, dust, stars, bokeh, snow, rain, Matrix rain, aurora, wave lines, scanlines, neon grid, fireflies, noise, light rays, vignette, orbit rings and soft glow. Gradient-only effects include flow, hue cycle, pulse and ripple.

Particle positions wrap using modulo coordinates; waves and pulses are periodic. Timers start only while the view is loaded and stop when it is unloaded. The frame interval is reduced on low-core devices.

Image color grading uses the existing `HardwareCapabilitiesLib.ColorProcessingPipeline`: Windows can use Direct3D 12 compute, Android uses the existing CPU fallback. Pixel work is bounded by the maximum image side and performed once per source change, never per animation frame.