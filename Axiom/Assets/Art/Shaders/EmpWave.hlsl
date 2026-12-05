#ifndef GEOMETRIC_FLIGHT_EMP_WAVE_INCLUDED
#define GEOMETRIC_FLIGHT_EMP_WAVE_INCLUDED

// Origin in world metres; w is the current radius. Both cameras light the same surfaces.
float4 _EmpWave;
float _EmpWaveStrength;

float EmpGridLine(float metres, float spacing)
{
    float cell = metres / spacing;
    float edge = clamp(fwidth(cell), 0.002, 0.12);
    float distanceToLine = abs(frac(cell + 0.5) - 0.5);
    return 1.0 - smoothstep(0.30 / spacing, 0.52 / spacing + edge, distanceToLine);
}

half3 EmpSurface(float3 world, half conductor)
{
    if (_EmpWaveStrength <= 0.0) return 0;
    float behind = _EmpWave.w - distance(world, _EmpWave.xyz);
    if (behind < -8.0 || behind > 68.0) return 0;
    float front = 1.0 - smoothstep(1.6, 6.5, abs(behind));
    float wake = smoothstep(-5.0, 3.5, behind) * exp2(-max(0.0, behind) / 11.0);
    // A white leading edge joins up across the surface. Its cyan wake follows the conductors.
    half3 leading = half3(1.55, 2.65, 3.0) * front * (0.52 + 3.2 * conductor);
    half3 current = half3(0.09, 1.65, 2.9) * wake * (0.12 + 3.3 * conductor);
    return _EmpWaveStrength * (leading + current);
}

half3 EmpFace(float3 world, float3 normalWS)
{
    if (_EmpWaveStrength <= 0.0) return 0;
    // Choose the face's two drawing axes. Never light an entire face because it sits on a grid plane.
    float3 n = abs(normalWS);
    float2 plane = n.y >= max(n.x, n.z) ? world.xz : (n.x >= n.z ? world.zy : world.xy);
    half lines = max(EmpGridLine(plane.x, 16.0), EmpGridLine(plane.y, 8.0) * 0.75);
    return EmpSurface(world, lines);
}
#endif
