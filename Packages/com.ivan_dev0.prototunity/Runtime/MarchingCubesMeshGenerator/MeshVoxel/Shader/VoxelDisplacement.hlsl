#pragma once

#include "Packages/com.ivan_dev0.prototunity/Runtime/MarchingCubesMeshGenerator/MeshVoxel/Compute/VoxelUtils.hlsl"

float2 windDirection = float2(1, 1);
float windStrength = 10.0f;
float windFrequency = 1.0f;

void GetVoxelPositionWave_float(float3 positionWS, float time, out float3 movedPosition)
{
    float y = windStrength * sin(2 * 3.14f * time + positionWS.x);
    movedPosition = positionWS + float3(0, y, 0);
}

