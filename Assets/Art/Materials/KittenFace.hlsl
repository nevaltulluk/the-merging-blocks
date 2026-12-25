// Distances in cell units, so eyes stay round on both wide and tall pieces.
float KittenLine(float2 p, float2 a, float2 b)
{
    float2 v = b - a;
    return length(p - a - v * saturate(dot(p - a, v) / dot(v, v)));
}

// Bottom half of a circle with round stroke caps. Flip y for smiling eyes.
float KittenCurve(float2 p, float radius)
{
    return p.y < 0 ? abs(length(p) - radius) : length(float2(abs(p.x) - radius, p.y));
}

// Soft triangle pointing right. Swapping axes turns the ear into a tiny nose.
float KittenTriangle(float2 p, float radius)
{
    // Fold all three sides onto the vertical edge, then round the tips.
    float2 q = float2(p.x, abs(p.y));
    if (q.x * 1.732 + q.y > 0)
        q = float2(-0.5 * q.x - 0.866 * q.y, 0.866 * q.x - 0.5 * q.y);
    float2 d = float2(-q.x - radius * 0.5, abs(q.y) - radius * 0.866);
    return length(max(d, 0)) + min(d.x, 0) - radius * 0.34;
}

half3 KittenFace(half3 paint, float2 uv, float2 extent, float3 gaze)
{
    float2 p = (uv - 0.5) * extent;
    float aa = max(fwidth(p.y) * 0.63, 0.001);
    float2 s = float2(abs(p.x), p.y);
    // Continuous growth also works when a quarter expands straight to a full cell.
    float2 grown = smoothstep(0.51, 0.97, extent);
    float adult = min(grown.x, grown.y);
    float ears = max(grown.x, grown.y);
    float vertical = grown.y - adult;
    float horizontal = grown.x - adult;

    float2 earCenter = float2(0.155 + 0.112 * grown.x + 0.064 * adult,
                              0.146 + 0.095 * grown.y + 0.102 * adult);
    float ear = KittenTriangle(earCenter - s, 0.042 + 0.016 * adult);
    paint *= 1.0 - 0.56 * ears * (1.0 - smoothstep(-aa, aa, ear));

    float2 eyeCenter = float2(0.132 - 0.027 * vertical + 0.026 * adult, 0.04 + 0.012 * ears + 0.074 * adult);
    float2 eye = s - eyeCenter;
    float dotEye = length(eye) - 0.034;
    float lidY = 0.012 - 0.055 * horizontal - 0.017 * vertical;
    float lid = KittenCurve(float2(eye.x, lidY - eye.y), 0.053 - 0.006 * vertical) - 0.013;
    half3 black = half3(0.001, 0.0006, 0.002);
    half eyes = lerp(smoothstep(-aa, aa, dotEye), smoothstep(-aa, aa, lid), ears);
    half3 result = lerp(black, paint, eyes);
    if (gaze.z > 0)
    {
        // Mirror the eye sockets, never the pupil direction.
        float radius = 0.073 - 0.010 * vertical + 0.005 * adult;
        float2 pupil = float2(eye.x * sign(p.x), eye.y) - gaze.xy * radius * 0.37;
        half sclera = 1.0 - smoothstep(-aa, aa, length(eye) - radius);
        half pupilMask = 1.0 - smoothstep(-aa, aa, length(pupil) - radius * 0.61);
        half3 openEye = lerp(lerp(paint, half3(1, 1, 1), sclera), black, pupilMask);
        result = lerp(result, openEye, gaze.z);
    }

    // A single small connected nose and mouth, scaled up gently on the longer faces.
    float scale = 1.05 + 0.61 * ears - 0.18 * vertical + 0.48 * adult;
    float2 m = (s - float2(0, -0.024 - 0.017 * ears - 0.015 * horizontal + 0.014 * adult)) / scale;
    float nose = KittenTriangle(float2(-m.y, m.x), 0.019 - 0.004 * ears);
    float smile = KittenCurve(m - float2(0.022, -0.013), 0.022) - (0.009 - 0.002 * ears);
    float ink = min(nose, smile) * scale;

    if (adult > 0)
    {
        float2 w = s - float2(0.33, -0.067);
        float straight = KittenLine(w, float2(-0.034, 0), float2(0.034, 0));
        float slant = KittenLine(float2(w.x, abs(w.y)), float2(-0.04, 0.04), float2(0.045, 0.059));
        ink = min(ink, min(straight, slant) - 0.014 + 0.10 * (1.0 - adult));
    }

    return lerp(black, result, smoothstep(-aa, aa, ink));
}
